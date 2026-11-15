// The fixed-step simulation: vision, plane steering and behaviour modes, guns, missiles, bombs, rearm/repair,
// air defence, and the win/loss check. No drawing; it only reads and writes the state.
import { tune } from '../config';
import { tone } from '../audio';
import { rng, clamp, dist, angDiff, hitChance } from './rules';
import { losBlocked } from './terrain';
import { WW, WH, TNAME, tp, heightFn, flyHeight } from './map';
import { events, state, alive, say, isWeak, blueHasTransport, slotPos } from './state';
import { nearestAirfield, orderRtb, orderMoveHere, evacuate, captureByDrop } from './orders';
import { afterKill, chooseRaidTarget, updateEnemy } from './enemyAi';
import type { Loose } from './types';

export function computeVision() {
  const S = state, srcs: Loose = [];
  for (const pt of S.pts) if (pt.owner === 'blue' && pt.hp > 0) srcs.push({ x: pt.x, y: pt.y, r: pt.kind === 'air' ? tune.radarRangeAirfield : tune.radarRangeSite, ring: true, h: 0.05 });
  for (const p of S.planes) if (!p.dead && p.side === 'blue' && p.alt > 0.5) srcs.push({ x: p.x, y: p.y, r: p.type === 'scout' ? tune.radarRangeScout : tune.sightRange, ring: p.type === 'scout', h: flyHeight(p) });
  S.srcs = srcs;
  const see = (x: Loose, y: Loose, h: number) => { for (const s of srcs) if ((x - s.x) ** 2 + (y - s.y) ** 2 <= s.r * s.r && !losBlocked(s.x, s.y, s.h, x, y, h, heightFn)) return true; return false; };
  for (const p of S.planes) if (p.side === 'red') p.vis = !p.dead && see(p.x, p.y, flyHeight(p));
  for (const pt of S.pts) {
    pt.vis = pt.owner === 'blue' || see(pt.x, pt.y, 0.03);
    if (pt.vis) { pt.seen = true; pt.known = pt.destroyed ? 'ruin' : pt.owner; }
  }
  if (!S.flags.a2seen && S.pts.find((p: Loose) => p.id === 'A3').seen) S.flags.a2seen = true;
}

export function boom(x: Loose, y: Loose, size = 1, kind = 'boom') { state.fx.push({ x, y, t: 0, life: kind === 'smoke' ? 1.6 : 0.7, size, kind }); }
export function hurt(p: Loose, d: Loose) {
  if (p.dead) return; p.hp -= d;
  if (p.hp <= 0) {
    p.dead = true; boom(p.x, p.y, 1.4); boom(p.x, p.y, 1, 'smoke'); state.sel.delete(p.id);
    if (p.side === 'blue') { state.lost++; tone(110, 0.5, 'sawtooth', 0.25, -60); if (p.num) say(`${TNAME[p.type]} ${p.num} düştü!`, 3, '#ff8a8a'); }
    else { state.kills++; tone(200, 0.3, 'square', 0.18, -120); }
    events.push({ type: 'down', side: p.side });
  }
}
// A plane inside the range of its own side's radar site locks missiles better (+tune.radarLockBonus hit chance).
export function radarSupport(p: Loose) { return state.pts.some((q: Loose) => q.owner === p.side && q.kind === 'radar' && q.hp > 0 && Math.hypot(q.x - p.x, q.y - p.y) < tune.radarRangeSite); }
function fireMissile(p: Loose, e: Loose) {
  p.msl--; p.cd = tune.fireCooldown;
  state.missiles.push({ x: p.x, y: p.y, h: p.h, tgt: e, side: p.side, life: tune.missileLife, hit: rng() < hitChance(tune.missileHitChance, tune.radarLockBonus, radarSupport(p)), from: p.type });
  tone(900, 0.1, 'sawtooth', 0.08, -500);
}
function pickAutoTarget(p: Loose) {
  let best = null, bd = tune.fireRange;
  for (const e of state.planes) {
    if (e.dead || e.side === p.side || e.alt < 0.5) continue;
    if (p.side === 'blue' && !e.vis) continue;
    const d = dist(p, e); if (d >= bd) continue;
    if (Math.abs(angDiff(p.h, Math.atan2(e.y - p.y, e.x - p.x))) > tune.fireArc) continue;
    bd = d; best = e;
  }
  return best;
}
function dropBomb(p: Loose, pt: Loose) {
  p.ammo--; p.bcd = tune.bombCooldown;
  boom(pt.x + (rng() - 0.5) * 70, pt.y + (rng() - 0.5) * 50, 1.1);
  tone(90, 0.4, 'square', 0.25, -40);
  pt.hp -= tune.bombDmg; pt.bombedT = 0;
  if (pt.owner === 'red' && p.side === 'blue' && blueHasTransport()) { // bombs soften a point; troops take it
    const floor = pt.maxhp * tune.weakFrac;
    if (pt.hp <= floor) { pt.hp = floor; if (!pt.weakSaid) { pt.weakSaid = true; say(`${pt.name} ZAYIFLADI: nakliye birlik indirebilir!`, 5, '#ffe27a'); } }
  }
  if (pt.hp <= 0) destroyPoint(pt);
}
function destroyPoint(pt: Loose) {
  const wasRed = pt.owner === 'red';
  pt.hp = 0; pt.destroyed = true; pt.owner = null; pt.cap = 0; pt.known = 'ruin'; pt.seen = true;
  for (let i = 0; i < 4; i++) boom(pt.x + (rng() - 0.5) * 120, pt.y + (rng() - 0.5) * 80, 1.6);
  if (wasRed) state.destroyed++;
  say(`${pt.name} yok edildi!`, 5, wasRed ? '#9dffb0' : '#ff8a8a');
  evacuate(pt);
}

// ---- Plane update ----------------------------------------------------------------------------
function steer(p: Loose, ax: Loose, ay: Loose, dt: Loose) {
  const want = Math.atan2(ay - p.y, ax - p.x), d = angDiff(p.h, want), tr = tp(p, 'Turn') * dt;
  p.h += clamp(d, -tr, tr);
  p.v += (tp(p, 'Speed') - p.v) * Math.min(1, dt * 1.2);
  p.x += Math.cos(p.h) * p.v * dt; p.y += Math.sin(p.h) * p.v * dt;
  p.x = clamp(p.x, 10, WW - 10); p.y = clamp(p.y, 10, WH - 10);
}
function updatePlane(p: Loose, dt: Loose) {
  const S = state;
  p.cd -= dt; p.bcd -= dt;
  if (p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') {
    p.alt = Math.max(0, p.alt - dt * 0.9); p.v = 0;
    if (p.mode === 'queued') {
      p.hp = Math.min(tp(p, 'Hp'), p.hp + tune.healRate * dt); p.wait -= dt;
      if (p.wait <= 0) { const f = p.pending; p.pending = null; p.mode = 'parked'; if (f) f(); }
      return;
    }
    if (p.mode === 'rearm') {
      p.hp = Math.min(tp(p, 'Hp'), p.hp + tune.healRate * dt); p.rearm -= dt;
      if (p.rearm <= 0) { p.ammo = p.type === 'bomber' ? tune.bomberAmmo : 0; p.msl = p.type === 'fighter' ? tune.missilesPerPlane : 0; p.hp = Math.min(tp(p, 'Hp'), p.hp + 1); if (p.type === 'transport') p.troops = true; p.mode = 'parked'; if (p.side === 'blue') tone(700, 0.12, 'sine', 0.15); }
    } else p.hp = Math.min(tp(p, 'Hp'), p.hp + tune.healRate * dt);
    return;
  }
  p.alt = Math.min(1, p.alt + dt * 0.8);
  if (p.noBase) { p.noBaseT = (p.noBaseT || 0) - dt; if (p.noBaseT <= 0) { p.noBaseT = 1; const b = nearestAirfield(p.side, p.x, p.y); if (b) orderRtb(p, b); } }
  if (((p.type === 'fighter' && p.msl <= 0) || (p.type === 'bomber' && p.ammo <= 0)) && p.mode !== 'rtb' && !p.noBase) { orderRtb(p); if (p.side === 'blue' && p.mode === 'rtb') say(`${TNAME[p.type]} ${p.num}: cephane bitti, üsse dönüyor.`, 3, '#ffe27a'); }
  let ax = p.x + Math.cos(p.h) * 100, ay = p.y + Math.sin(p.h) * 100;
  if (p.mode === 'move') {
    const d = Math.hypot(p.tx - p.x, p.ty - p.y), R = 70;
    if (d < R * 1.5) p.arrived = true;
    if (p.arrived && d < R * 3) { const a = Math.atan2(p.y - p.ty, p.x - p.tx) + 0.7; ax = p.tx + Math.cos(a) * R; ay = p.ty + Math.sin(a) * R; }
    else { p.arrived = d < R * 1.5; ax = p.tx; ay = p.ty; }
    if (p.raid && p.arrived) { p.station -= dt; if (p.station <= 0) orderRtb(p); }
  } else if (p.mode === 'attackAir') {
    const e = p.target;
    if (!e || e.dead || (p.side === 'blue' && !e.vis)) {
      p.lostT += dt;
      if (!e || e.dead || p.lostT > 4) { p.target = null; if (p.side === 'red') afterKill(p); else orderMoveHere(p); }
    } else p.lostT = 0;
    if (p.target) { ax = p.target.x; ay = p.target.y; }
  } else if (p.mode === 'bomb') {
    const pt = p.tpt;
    if (!pt || pt.hp <= 0 || pt.owner === p.side || (p.side === 'red' && pt.owner !== 'blue') || (p.side === 'blue' && isWeak(pt) && blueHasTransport())) {
      if (p.side === 'red') { const t = chooseRaidTarget(); if (t) p.tpt = t; else orderRtb(p); } else orderMoveHere(p);
    } else {
      ax = pt.x; ay = pt.y;
      if (p.ammo > 0 && p.bcd <= 0 && Math.hypot(pt.x - p.x, pt.y - p.y) < tune.bombDropRange) dropBomb(p, pt);
    }
  } else if (p.mode === 'drop') {
    const pt = p.tpt;
    if (!p.troops) orderRtb(p);
    else if (!pt || pt.hp <= 0 || pt.owner !== 'red') orderMoveHere(p);
    else {
      const d = Math.hypot(pt.x - p.x, pt.y - p.y), so = tune.aaRange + 90;
      if (isWeak(pt)) { ax = pt.x; ay = pt.y; if (d < tune.dropRange) { captureByDrop(p, pt); return; } }
      else if (d > so) { ax = pt.x; ay = pt.y; }
      else { const a = Math.atan2(p.y - pt.y, p.x - pt.x) + 0.6; ax = pt.x + Math.cos(a) * so; ay = pt.y + Math.sin(a) * so; }
    }
  } else if (p.mode === 'rtb') {
    const pt = p.pt;
    if (!pt || pt.hp <= 0 || pt.owner !== p.side) orderRtb(p);
    else {
      ax = pt.x; ay = pt.y;
      if (Math.hypot(pt.x - p.x, pt.y - p.y) < 55) { // land: take a free parking slot
        const used = new Set(S.planes.filter((q: Loose) => !q.dead && q !== p && q.pt === pt && (q.mode === 'parked' || q.mode === 'rearm' || q.mode === 'queued')).map((q: Loose) => q.slot));
        let sl = 0; while (used.has(sl)) sl++;
        const sp = slotPos(pt, sl); p.x = sp.x; p.y = sp.y; p.h = pt.ang; p.slot = sl; p.mode = 'rearm'; p.rearm = tune.rearmTime; p.v = 0; p.arrived = false;
        if (p.side === 'blue') tone(330, 0.15, 'sine', 0.15);
        return;
      }
    }
  }
  steer(p, ax, ay, dt);
  // forward cannon on every plane: short-range strafing, unlimited rounds
  const gdps = ({ fighter: tune.gunDpsFighter, bomber: tune.gunDpsBomber, scout: tune.gunDpsScout, transport: tune.gunDpsTransport } as Loose)[p.type];
  for (const e of S.planes) {
    if (e.dead || e.side === p.side || e.alt < 0.5 || (p.side === 'blue' && !e.vis)) continue;
    if (dist(p, e) < tune.gunRange && Math.abs(angDiff(p.h, Math.atan2(e.y - p.y, e.x - p.x))) < tune.gunArc) {
      hurt(e, gdps * dt); if (rng() < 0.3) S.fx.push({ x: p.x, y: p.y, x2: e.x, y2: e.y, t: 0, life: 0.1, kind: 'tracer' });
    }
  }
  // every plane fires its missiles at will along its nose
  if (p.msl > 0 && p.cd <= 0) {
    const e = p.mode === 'attackAir' && p.target && dist(p, p.target) < tune.fireRange && Math.abs(angDiff(p.h, Math.atan2(p.target.y - p.y, p.target.x - p.x))) < tune.fireArc ? p.target : pickAutoTarget(p);
    if (e) fireMissile(p, e);
  }
  // bomber's defensive gun
  if (p.type === 'bomber') {
    for (const e of S.planes) if (!e.dead && e.side !== p.side && e.type === 'fighter' && e.alt > 0.5 && dist(p, e) < tune.bomberGunRange) { hurt(e, tune.bomberGunDps * dt); if (rng() < 0.12) S.fx.push({ x: p.x, y: p.y, x2: e.x, y2: e.y, t: 0, life: 0.1, kind: 'tracer' }); }
  }
}
function updateMissiles(dt: Loose) {
  const S = state;
  for (const m of S.missiles) {
    m.life -= dt;
    const e = m.tgt;
    if (e && !e.dead) { const d = angDiff(m.h, Math.atan2(e.y - m.y, e.x - m.x)); m.h += clamp(d, -4 * dt, 4 * dt); }
    m.x += Math.cos(m.h) * tune.missileSpeed * dt; m.y += Math.sin(m.h) * tune.missileSpeed * dt;
    if (rng() < 0.4) S.fx.push({ x: m.x, y: m.y, t: 0, life: 0.5, size: 0.4, kind: 'smoke' });
    if (e && !e.dead && Math.hypot(e.x - m.x, e.y - m.y) < 16 && m.hit) {
      hurt(e, e.type === 'fighter' ? tune.missileDmgFighter : e.type === 'bomber' ? tune.missileDmgBomber : tune.missileDmgScout);
      boom(m.x, m.y, 0.6); m.life = 0; tone(160, 0.15, 'square', 0.15, -60);
    }
  }
  S.missiles = S.missiles.filter((m: Loose) => m.life > 0);
  for (const f of S.fx) f.t += dt;
  S.fx = S.fx.filter((f: Loose) => f.t < f.life);
}

function updatePoints(dt: Loose) {
  const S = state;
  for (const pt of S.pts) {
    pt.bombedT += dt;
    if (pt.hp > 0 && pt.hp < pt.maxhp && pt.bombedT > 10 && pt.owner) pt.hp = Math.min(pt.maxhp, pt.hp + tune.repairRate * dt);
    if (!isWeak(pt)) pt.weakSaid = false;
    if (pt.destroyed || isWeak(pt)) continue; // a softened point's air defence is silent
    for (const p of S.planes) {
      if (p.dead || p.alt < 0.7) continue;
      const d = Math.hypot(p.x - pt.x, p.y - pt.y);
      if (pt.owner && pt.owner !== p.side && pt.kind === 'air' && d < tune.aaRange) { hurt(p, tune.aaDps * dt); if (rng() < 0.03) S.fx.push({ x: p.x, y: p.y, t: 0, life: 0.3, size: 0.4, kind: 'boom' }); }
    }
  }
}

/** Checks the end of the game; returns the scene to switch to ('results' on a win, 'over' on a loss) or null. */
export function checkEnd(): string | null {
  const S = state; if (S.ended) return null;
  const blueAlive = alive('blue').length, bluePts = S.pts.filter((p: Loose) => p.owner === 'blue').length, redPts = S.pts.filter((p: Loose) => p.owner === 'red').length;
  if (redPts === 0) { S.ended = true; S.gained = 'ZAFER: rakibin tüm stratejik noktaları gitti'; tone(523, 0.6, 'triangle', 0.3, 300); return 'results'; }
  else if (blueAlive === 0 || bluePts === 0) { S.ended = true; S.gained = blueAlive === 0 ? 'YENİLGİ: tüm uçaklar düştü' : 'YENİLGİ: tüm stratejik noktalar kaybedildi'; tone(180, 0.8, 'sawtooth', 0.3, -100); return 'over'; }
  return null;
}

/** One simulation step after the player's input: vision, planes, missiles, points, enemy, alerts, score, end check. Returns the next scene, if the game ended. */
export function stepSim(dt: number): string | null {
  const S = state;
  computeVision();
  for (const p of S.planes) if (!p.dead) updatePlane(p, dt);
  updateMissiles(dt); updatePoints(dt); updateEnemy(dt);
  if (S.alert) { S.alert.t -= dt; if (S.alert.t <= 0) S.alert = null; }
  for (const id of [...S.sel]) if (!S.planes.find((p: Loose) => p.id === id && !p.dead)) S.sel.delete(id);
  S.score = S.captured * 150 + S.destroyed * 100 + S.kills * 25;
  return checkEnd();
}
