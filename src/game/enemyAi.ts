// The enemy: raid timer and warning, what red can see, raid target choice, escorted raids, scrambles and scouts.
import { tune } from '../config';
import { tone } from '../audio';
import { rng, dist, raidGap } from './rules';
import { losBlocked } from './terrain';
import { MS, heightFn, flyHeight } from './map';
import { state, say } from './state';
import { orderMove, orderRtb, orderAttackAir, orderBomb } from './orders';
import { redSources, detectedBlues, targetWeight, pickWeighted, escortSpot } from './enemyAiSense';
import type { Loose } from './types';

/** After a red kill: an escort goes back to its bomber, a raider with missiles goes on to the target, the rest go home. */
export function afterKill(p: Loose) {
  const t = state.raid.target;
  if (p.escort != null) { p.mode = 'move'; p.target = null; p.arrived = false; p.tx = p.x; p.ty = p.y; return; }
  if (p.raid && t && t.owner === 'blue' && p.msl > 0) { p.mode = 'move'; p.tx = t.x; p.ty = t.y; p.arrived = false; } else orderRtb(p);
}

/** Red's picture of the sky: the blue planes its radars, scouts and planes detect (refreshed on the AI tick). */
function sense() {
  const S = state, rg = { air: tune.radarRangeAirfield, radar: tune.radarRangeSite, scout: tune.radarRangeScout, sight: tune.sightRange };
  const srcs = redSources(S.pts, S.planes, rg, flyHeight);
  S.redSeen = detectedBlues(S.planes, srcs, (ax, ay, ha, bx, by, hb) => losBlocked(ax, ay, ha, bx, by, hb, heightFn), flyHeight);
}

/** Picks a blue point to raid: radars and weak spots (few known defenders, isolated, hurt, uncovered) weigh most; lost red points get a bonus. */
export function chooseRaidTarget() {
  const S = state, c = S.pts.filter((p: Loose) => p.owner === 'blue' && p.hp > 0);
  if (!c.length) return null;
  const blueAir = c.filter((p: Loose) => p.kind === 'air');
  // red knows parked garrisons, but airborne blue fighters only when it detects them
  const fighters = S.planes.filter((p: Loose) => !p.dead && p.side === 'blue' && p.type === 'fighter' && (p.alt <= 0.5 || S.redSeen.has(p.id)));
  const range = (q: Loose) => (q.kind === 'air' ? tune.radarRangeAirfield : tune.radarRangeSite);
  const w = c.map((p: Loose) => {
    let ad = tune.raidIsolationDist; for (const q of blueAir) if (q !== p) ad = Math.min(ad, dist(p, q));
    return targetWeight(p, {
      defenders: fighters.filter((f: Loose) => dist(f, p) < tune.raidDefenseRadius).length, airfieldDist: ad,
      covered: c.some((q: Loose) => q !== p && dist(q, p) < range(q)), lost: p.startOwner === 'red',
    }, { weakBias: tune.raidWeakBias, isolationDist: tune.raidIsolationDist, retakeBias: tune.raidRetakeBias });
  });
  return c[pickWeighted(w, rng())];
}

/** A raid fighter flies with its bomber (ahead of it, fanned out) and breaks off to engage detected blue planes near it. */
function escortTick(p: Loose, byId: Map<number, Loose>, bombers: Loose[]) {
  const S = state;
  if (p.mode === 'rtb') { p.escort = null; return; }
  let b = byId.get(p.escort);
  if (!b || b.dead || b.mode === 'rtb' || b.mode === 'rearm') {
    b = bombers.find((q: Loose) => q.mode === 'bomb' || q.mode === 'queued');
    if (b) p.escort = b.id; else { p.escort = null; orderRtb(p); return; }
  }
  const mine = S.planes.filter((q: Loose) => !q.dead && q.escort === b.id);
  const spot = escortSpot(b, Math.max(0, mine.indexOf(p)), mine.length, tune.escortAhead, tune.escortSide);
  if (p.mode === 'move') { p.tx = spot.x; p.ty = spot.y; p.station = tune.raidStationTime; }
  if (p.mode === 'attackAir') {
    const e = p.target;
    if (!e || e.dead || dist(p, b) > tune.escortLeash || !S.redSeen.has(e.id)) { p.target = null; afterKill(p); }
    return;
  }
  if (p.mode !== 'move') return;
  let tg = null, bd = tune.escortGuard;
  for (const e of S.planes) if (!e.dead && e.side === 'blue' && e.alt > 0.5 && S.redSeen.has(e.id)) { const d = dist(e, b); if (d < bd) { bd = d; tg = e; } }
  if (tg) orderAttackAir(p, tg);
}

export function updateEnemy(dt: Loose) {
  const S = state, R = S.raid;
  if (S.t >= R.nextAt - tune.raidWarning && !R.warned) {
    R.target = chooseRaidTarget(); R.warned = true;
    if (R.target) { S.ping = { x: R.target.x, y: R.target.y, t: tune.raidWarning + 14 }; say(`BASKIN UYARISI: ${R.target.name} hedefte!`, tune.raidWarning, '#ff6b6b'); tone(660, 0.25, 'square', 0.3); S.flags.raidSeen = true; S.chime = 0.3; }
  }
  if (S.chime > 0) { S.chime -= dt; if (S.chime <= 0) tone(880, 0.35, 'square', 0.3); }
  if (S.t >= R.nextAt && R.warned) {
    if (!R.target || R.target.owner !== 'blue' || R.target.hp <= 0) R.target = chooseRaidTarget();
    const parked = (t: Loose) => S.planes.filter((p: Loose) => !p.dead && p.side === 'red' && p.type === t && p.mode === 'parked');
    const k = R.n;
    const nb = Math.min(parked('bomber').length, Math.round(tune.raidBombers0 + tune.raidGrowBombers * k));
    const nf = Math.min(Math.max(0, parked('fighter').length - tune.defenderReserve), Math.round(tune.raidFighters0 + tune.raidGrowFighters * k));
    if (!R.target) { R.nextAt = S.t + 20; }
    else if (nb + nf === 0) { R.nextAt = S.t + 10; }
    else {
      const bs = parked('bomber').slice(0, nb);
      bs.forEach((p: Loose) => { orderBomb(p, R.target); });
      parked('fighter').slice(0, nf).forEach((p: Loose, i: Loose) => {
        if (bs.length) { const b = bs[i % bs.length]; orderMove(p, b.x, b.y, 0); p.escort = b.id; } else orderMove(p, R.target.x, R.target.y, i + 1);
        p.raid = true; p.station = tune.raidStationTime; p.blind = 0;
      });
      R.n++; R.warned = false; R.nextAt = S.t + raidGap(tune.raidInterval, tune.raidShrink, R.n - 1, tune.raidMinInterval);
      tone(300, 0.3, 'sawtooth', 0.15);
    }
  }
  if (S.ping) { S.ping.t -= dt; if (S.ping.t <= 0) S.ping = null; }
  S.aiT = (S.aiT || 0) - dt;
  if (S.aiT > 0) return; S.aiT = 0.5;
  sense();
  const seen: Set<number> = S.redSeen;
  const blues = S.planes.filter((p: Loose) => !p.dead && p.side === 'blue' && p.alt > 0.5 && seen.has(p.id)); // only what red detects
  const reds = S.planes.filter((p: Loose) => !p.dead && p.side === 'red');
  const redPts = S.pts.filter((p: Loose) => p.owner === 'red' && p.hp > 0);
  const byId = new Map<number, Loose>(reds.map((p: Loose) => [p.id, p])), bombers = reds.filter((p: Loose) => p.type === 'bomber');
  for (const p of reds) {
    if (p.type === 'fighter' && p.msl > 0) {
      if (p.escort != null) { escortTick(p, byId, bombers); continue; }
      if (p.mode === 'parked') { // scramble
        let tg = null, bd = 1e9;
        for (const b of blues) for (const q of redPts) { const d = dist(b, q); if (d < tune.scrambleRange && d < bd) { bd = d; tg = b; } }
        if (tg) { orderAttackAir(p, tg); p.blind = 0; }
      } else if (p.mode === 'move' && !p.noBase) {
        let tg = null, bd = 380;
        for (const b of blues) { const d = dist(b, p); if (d < bd) { bd = d; tg = b; } }
        if (tg && (p.raid || redPts.some((q: Loose) => dist(q, tg) < tune.scrambleRange))) { orderAttackAir(p, tg); p.blind = 0; }
      } else if (p.mode === 'attackAir') {
        if (p.target && !seen.has(p.target.id)) p.blind += 0.5; else p.blind = 0;
        if (p.blind > tune.redLoseContact) { p.target = null; p.blind = 0; afterKill(p); }
        else if (!p.raid && p.target && !redPts.some((q: Loose) => dist(q, p.target) < tune.scrambleRange * 1.8)) orderRtb(p);
      }
    }
    if (p.type === 'scout' && p.mode === 'parked' && S.t > 8) orderMove(p, 1900 * MS, (950 + p.id * 20) * MS);
  }
}
