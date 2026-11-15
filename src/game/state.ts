// Game state: the one live state object, its creation/reset and the small queries on it.
import { tune } from '../config';
import { setSeed, isSoftened } from './rules';
import { MS, POINT_DEFS, TYPES, tp } from './map';
import { setCam, clampCam } from './camera';
import type { Loose } from './types';

/** The log the hook exposes (kills and losses), emptied by a check. */
export const events: Loose[] = [];
/** The live game state; replaced by reset(). */
export let state: Loose;

export function makePoint(d: Loose) {
  const poly = [], R = d.kind === 'air' ? 250 : 150, n = 11;
  for (let i = 0; i < n; i++) {
    const a = i / n * Math.PI * 2, el = d.kind === 'air' ? 1 + 0.45 * Math.abs(Math.cos(a - d.ang)) : 1;
    const rr = R * el * (0.88 + 0.2 * ((Math.sin(i * 12.9 + d.x) + 1) / 2));
    poly.push([d.x + Math.cos(a) * rr, d.y + Math.sin(a) * rr * 0.8]);
  }
  const maxhp = d.kind === 'air' ? tune.airfieldHp : tune.radarHp;
  return { ...d, startOwner: d.owner, poly, maxhp, hp: maxhp, destroyed: false, cap: 0, bombedT: 99, seen: d.owner === 'blue', known: d.owner, vis: d.owner === 'blue' };
}
export function slotPos(pt: Loose, i: Loose) {
  const lx = -150 + (i % 6) * 60, ly = 72 + Math.floor(i / 6) * 46, c = Math.cos(pt.ang), s = Math.sin(pt.ang);
  return { x: pt.x + lx * c - ly * s, y: pt.y + lx * s + ly * c };
}
/** Starts a new game: seeds (seed) the RNG, builds the points, the fleets and the state. The terrain texture is made by the caller (render). */
export function reset(seed: number) {
  setSeed(seed);
  const pts = POINT_DEFS.map(makePoint);
  const planes = []; let id = 1;
  for (const side of ['blue', 'red']) {
    const home = pts.find(p => p.id === (side === 'blue' ? 'A1' : 'A4')); let slot = 0;
    const counts: Loose = { fighter: tune.fleetFighters, bomber: tune.fleetBombers, scout: tune.fleetScouts, transport: side === 'blue' ? tune.fleetTransports : 0 };
    for (const type of TYPES) for (let i = 0; i < counts[type]; i++) {
      const sp = slotPos(home, slot);
      const p: Loose = { id: id++, side, type, x: sp.x, y: sp.y, h: home.ang, v: 0, alt: 0, mode: 'parked', pt: home, slot: slot++, ammo: 0, hp: 0, cd: 0, bcd: 0, tx: 0, ty: 0, target: null, tpt: null, arrived: false, lostT: 0, rearm: 0, dead: false, vis: side === 'blue', raid: false, escort: null, blind: 0, station: 0, idx: 0, noBase: false, num: 0, troops: true, wait: 0, pending: null };
      p.hp = tp(p, 'Hp'); p.ammo = type === 'bomber' ? tune.bomberAmmo : 0; p.msl = type === 'fighter' ? tune.missilesPerPlane : 0;
      planes.push(p);
    }
  }
  let nb: Loose = { fighter: 0, bomber: 0, scout: 0, transport: 0 };
  for (const p of planes) if (p.side === 'blue') p.num = ++nb[p.type];
  const cam = { x: 800 * MS, y: 1750 * MS, z: tune.zoomStart }; setCam(cam); clampCam();
  state = {
    t: 0, score: 0, gained: '', cam, pts, planes, missiles: [], fx: [], sel: new Set(), srcs: [],
    raid: { n: 0, nextAt: tune.raidFirst, warned: false, target: null }, ping: null, alert: null,
    lost: 0, kills: 0, captured: 0, destroyed: 0, flags: { ordered: false, a2seen: false, captured: false, raidSeen: false },
    ended: false, scoutT: 0, redSeen: new Set<number>(),
  };
}
export const alive = (side: Loose) => state.planes.filter((p: Loose) => !p.dead && p.side === side);
export function say(msg: Loose, t = 5, col = '#ffe27a') { state.alert = { text: msg, t, col }; }
export function selectedPlanes() { return state.planes.filter((p: Loose) => !p.dead && p.side === 'blue' && state.sel.has(p.id)); }
export const isWeak = (pt: Loose): boolean => isSoftened(pt.owner, pt.hp, pt.maxhp, tune.weakFrac);
export const blueHasTransport = () => state.planes.some((p: Loose) => !p.dead && p.side === 'blue' && p.type === 'transport');
