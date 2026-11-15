// Orders: what a plane is told to do (move, attack, bomb, drop troops, return), take-off queueing and the
// player's right-click command. Pure game logic apart from the click-to-world projection in issueCommand.
import { tune } from '../config';
import { tone } from '../audio';
import { clamp, nextLaunchSlot } from './rules';
import { WW, WH } from './map';
import { MM, toWorld, sxOf, syOf, liftPx } from './camera';
import { state, say, selectedPlanes } from './state';
import type { Loose } from './types';

export function nearestAirfield(side: Loose, x: Loose, y: Loose) {
  let best = null, bd = 1e9;
  for (const pt of state.pts) if (pt.kind === 'air' && pt.owner === side && pt.hp > 0) { const d = Math.hypot(pt.x - x, pt.y - y); if (d < bd) { bd = d; best = pt; } }
  return best;
}
function takeoff(p: Loose) { if (p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') { p.pt = null; p.pending = null; p.v = 40; p.mode = 'move'; p.tx = p.x; p.ty = p.y; } }
// Planes on the ground leave one at a time: each airfield hands out take-off slots tune.takeoffInterval apart.
function launchOrder(p: Loose, fn: Loose) {
  if (p.mode === 'queued') { p.pending = fn; return; }
  if ((p.mode === 'parked' || p.mode === 'rearm') && p.pt) {
    const pt = p.pt, S = state;
    const slot = nextLaunchSlot(pt.launchT || 0, S.t, tune.takeoffInterval);
    const w = slot.wait; pt.launchT = slot.next;
    if (w > 0.05) { p.mode = 'queued'; p.wait = w; p.pending = fn; return; }
  }
  fn();
}
export function orderMove(p: Loose, x: Loose, y: Loose, n = 0) {
  p.raid = false;
  const a = n * 2.4, r = n === 0 ? 0 : 34 + 14 * Math.sqrt(n);
  const tx = clamp(x + Math.cos(a) * r, 30, WW - 30), ty = clamp(y + Math.sin(a) * r, 30, WH - 30);
  launchOrder(p, () => { takeoff(p); p.mode = 'move'; p.arrived = false; p.target = null; p.tpt = null; p.tx = tx; p.ty = ty; });
}
export function orderRtb(p: Loose, pt?: Loose) {
  pt = pt || nearestAirfield(p.side, p.x, p.y);
  if (!pt) { p.noBase = true; p.mode = 'move'; p.tx = p.x; p.ty = p.y; p.arrived = false; return; }
  p.raid = false;
  launchOrder(p, () => { takeoff(p); p.noBase = false; p.mode = 'rtb'; p.pt = pt; p.target = null; p.tpt = null; });
}
export function orderAttackAir(p: Loose, e: Loose) { launchOrder(p, () => { takeoff(p); p.mode = 'attackAir'; p.target = e; p.lostT = 0; p.tpt = null; }); }
export function orderBomb(p: Loose, pt: Loose) { launchOrder(p, () => { takeoff(p); p.mode = 'bomb'; p.tpt = pt; p.target = null; }); }
export function orderDrop(p: Loose, pt: Loose) { launchOrder(p, () => { takeoff(p); p.mode = 'drop'; p.tpt = pt; p.target = null; p.arrived = false; }); }
export function evacuate(pt: Loose) {
  for (const p of state.planes) {
    if (p.dead) continue;
    if ((p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') && p.pt === pt) { p.mode = 'move'; p.pending = null; p.pt = null; p.v = 40; p.tx = p.x; p.ty = p.y; p.arrived = false; }
    if (p.mode === 'rtb' && p.pt === pt) orderRtb(p);
  }
}
export function captureByDrop(p: Loose, pt: Loose) {
  pt.owner = 'blue'; pt.cap = 0; pt.hp = Math.max(pt.hp, pt.maxhp * 0.6); pt.known = 'blue'; pt.seen = true; pt.vis = true; pt.bombedT = 0; pt.weakSaid = false;
  state.captured++; state.flags.captured = true; p.troops = false;
  say(`${pt.name} ele geçirildi: birlikler indi${pt.kind === 'radar' ? ', radar senin' : ', havalimanı senin'}!`, 5, '#9dffb0'); tone(520, 0.4, 'triangle', 0.25, 400);
  evacuate(pt); orderRtb(p);
}
export function issueCommand(px: Loose, py: Loose) {
  const S = state, sel = selectedPlanes();
  if (!sel.length) return;
  if (sel.some((p: Loose) => p.mode === 'rearm')) { /* rearming planes ignore orders */ }
  const ord = sel.filter((p: Loose) => p.mode !== 'rearm');
  if (!ord.length) { say('İkmal sürüyor: uçak hazır olunca emir ver.', 3); return; }
  let w;
  if (px >= MM.x && px <= MM.x + MM.w && py >= MM.y && py <= MM.y + MM.h) w = { x: (px - MM.x) / MM.w * WW, y: (py - MM.y) / MM.h * WH };
  else w = toWorld(px, py);
  // enemy plane under the cursor
  if (!(px >= MM.x && py <= MM.y + MM.h)) {
    let best = null, bd = 26;
    for (const e of S.planes) if (!e.dead && e.side === 'red' && e.vis && e.alt > 0.3) { const d = Math.hypot(sxOf(e.x) - px, syOf(e.y) - liftPx(e) - py); if (d < bd) { bd = d; best = e; } }
    if (best) {
      let n = 0;
      for (const p of ord) { if (p.type === 'fighter' && p.msl > 0) orderAttackAir(p, best); else orderMove(p, best.x, best.y, n++); }
      S.flags.ordered = true; tone(520, 0.08, 'square', 0.15); return;
    }
  }
  let pt = null, bd = 1e9;
  for (const q of S.pts) { const d = Math.hypot(q.x - w.x, q.y - w.y); if (d < (q.kind === 'air' ? 200 : 120) && d < bd) { bd = d; pt = q; } }
  let n = 0;
  for (const p of ord) {
    if (pt && pt.owner === 'blue' && pt.kind === 'air' && pt.hp > 0) orderRtb(p, pt);
    else if (pt && pt.owner === 'red' && pt.hp > 0 && p.type === 'bomber' && pt.seen) orderBomb(p, pt);
    else if (pt && pt.owner === 'red' && pt.hp > 0 && p.type === 'transport' && pt.seen) { if (p.troops) orderDrop(p, pt); else say('Nakliyede birlik yok: önce havalimanına inip birlik al.', 3); }
    else if (pt && pt.hp > 0) orderMove(p, pt.x, pt.y, n++);
    else orderMove(p, w.x, w.y, n++);
  }
  S.flags.ordered = true; tone(420, 0.06, 'square', 0.12);
}

export function orderMoveHere(p: Loose) { p.mode = 'move'; p.tx = p.x + Math.cos(p.h) * 80; p.ty = p.y + Math.sin(p.h) * 80; p.arrived = false; p.target = null; p.tpt = null; }
export function cmdRtb() { for (const p of selectedPlanes()) if (p.mode !== 'parked' && p.mode !== 'rearm' && p.mode !== 'queued' && p.type !== undefined) orderRtb(p); state.flags.ordered = true; }
