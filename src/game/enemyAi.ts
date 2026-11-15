// The enemy: raid timer and warning, raid target choice, scrambles and scouts, and what a raider does after a kill.
import { tune } from '../config';
import { tone } from '../audio';
import { rng, dist, raidGap } from './rules';
import { MS } from './map';
import { state, say } from './state';
import { orderMove, orderRtb, orderAttackAir, orderBomb } from './orders';
import type { Loose } from './types';

export function afterKill(p: Loose) {
  const t = state.raid.target;
  if (p.raid && t && t.owner === 'blue' && p.msl > 0) { p.mode = 'move'; p.tx = t.x; p.ty = t.y; p.arrived = false; } else orderRtb(p);
}

export function chooseRaidTarget() {
  const c = state.pts.filter((p: Loose) => p.owner === 'blue' && p.hp > 0);
  if (!c.length) return null;
  const w = c.map((p: Loose) => (p.kind === 'radar' ? 1.5 : p.id === 'A1' ? 0.8 : 1.3)); let tot = w.reduce((a: Loose, b: Loose) => a + b, 0), r = rng() * tot;
  for (let i = 0; i < c.length; i++) { r -= w[i]; if (r <= 0) return c[i]; }
  return c[0];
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
      parked('bomber').slice(0, nb).forEach((p: Loose) => { orderBomb(p, R.target); });
      parked('fighter').slice(0, nf).forEach((p: Loose, i: Loose) => { orderMove(p, R.target.x, R.target.y, i + 1); p.raid = true; p.station = tune.raidStationTime; });
      R.n++; R.warned = false; R.nextAt = S.t + raidGap(tune.raidInterval, tune.raidShrink, R.n - 1, tune.raidMinInterval);
      tone(300, 0.3, 'sawtooth', 0.15);
    }
  }
  if (S.ping) { S.ping.t -= dt; if (S.ping.t <= 0) S.ping = null; }
  S.aiT = (S.aiT || 0) - dt;
  if (S.aiT > 0) return; S.aiT = 0.5;
  const blues = S.planes.filter((p: Loose) => !p.dead && p.side === 'blue' && p.alt > 0.5);
  const reds = S.planes.filter((p: Loose) => !p.dead && p.side === 'red');
  const redPts = S.pts.filter((p: Loose) => p.owner === 'red' && p.hp > 0);
  for (const p of reds) {
    if (p.type === 'fighter' && p.msl > 0) {
      if (p.mode === 'parked') { // scramble
        let tg = null, bd = 1e9;
        for (const b of blues) for (const q of redPts) { const d = dist(b, q); if (d < tune.scrambleRange && d < bd) { bd = d; tg = b; } }
        if (tg) orderAttackAir(p, tg);
      } else if (p.mode === 'move' && !p.noBase) {
        let tg = null, bd = 380;
        for (const b of blues) { const d = dist(b, p); if (d < bd) { bd = d; tg = b; } }
        if (tg && (p.raid || redPts.some((q: Loose) => dist(q, tg) < tune.scrambleRange))) orderAttackAir(p, tg);
      } else if (p.mode === 'attackAir' && !p.raid && p.target && !redPts.some((q: Loose) => dist(q, p.target) < tune.scrambleRange * 1.8)) { orderRtb(p); }
    }
    if (p.type === 'scout' && p.mode === 'parked' && S.t > 8) orderMove(p, 1900 * MS, (950 + p.id * 20) * MS);
  }
}
