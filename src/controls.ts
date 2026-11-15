// Player input wiring: camera pan, key shortcuts and the mouse (select, command, minimap, buttons).
import { tune } from './config';
import { W, H, canvas } from './screen';
import { down, pressed, mouse } from './input';
import { tone, startAudio, isMuted, setMuted } from './audio';
import { clamp } from './game/rules';
import { WW, WH, TILT } from './game/map';
import { cam, MM, toWorld, clampCam } from './game/camera';
import { state, alive, selectedPlanes } from './game/state';
import { issueCommand, cmdRtb } from './game/orders';
import { planeScreen } from './render/world';
import { ui } from './render/hud';
import { scene, setScene, startPlay } from './scene';
import type { Loose } from './game/types';

/** Camera pan and the key shortcuts of the play scene, read before the simulation step. */
export function playControls(dt: number): void {
  const S = state;
  // camera
  const sp = tune.camSpeed * dt / cam.z;
  let mx = 0, my = 0;
  if (down.has('KeyA')) mx -= 1;
  if (down.has('ArrowLeft')) mx -= 1; if (down.has('ArrowRight')) mx += 1; if (down.has('ArrowUp')) my -= 1; if (down.has('ArrowDown')) my += 1;
  if (down.has('KeyD')) mx += 1; if (down.has('KeyW')) my -= 1; if (down.has('KeyS')) my += 1;
  if (mouse.in && mouse.moved && !mouse.drag) { if (mouse.x < 8) mx -= 1; if (mouse.x > W - 8) mx += 1; if (mouse.y < 8) my -= 1; if (mouse.y > H - 8) my += 1; }
  cam.x += mx * sp; cam.y += my * sp / TILT; clampCam();
  // keys
  const selType = (t: Loose) => { S.sel = new Set(alive('blue').filter((p: Loose) => p.type === t).map((p: Loose) => p.id)); if (S.sel.size) tone(600, 0.05, 'square', 0.1); };
  if (pressed('Digit1')) selType('fighter'); if (pressed('Digit2')) selType('bomber'); if (pressed('Digit3')) selType('scout'); if (pressed('Digit4')) selType('transport');
  if (pressed('KeyQ')) S.sel = new Set(alive('blue').map((p: Loose) => p.id));
  if (pressed('KeyR')) cmdRtb();
  if (pressed('Space')) centerOnSel();
}
function centerOnSel() {
  const s = selectedPlanes(), a = s.length ? s : alive('blue'); if (!a.length) return;
  cam.x = a.reduce((t: Loose, p: Loose) => t + p.x, 0) / a.length; cam.y = a.reduce((t: Loose, p: Loose) => t + p.y, 0) / a.length; clampCam();
}

function mpos(e: Loose) { const r = canvas.getBoundingClientRect(); return { x: (e.clientX - r.left) * W / r.width, y: (e.clientY - r.top) * H / r.height }; }
const inMM = (x: Loose, y: Loose) => x >= MM.x && x <= MM.x + MM.w && y >= MM.y && y <= MM.y + MM.h;
function uiAction(a: Loose) {
  if (a === 'sel1') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'fighter').map((p: Loose) => p.id)); }
  else if (a === 'sel2') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'bomber').map((p: Loose) => p.id)); }
  else if (a === 'sel3') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'scout').map((p: Loose) => p.id)); }
  else if (a === 'sel4') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'transport').map((p: Loose) => p.id)); }
  else if (a === 'rtb') cmdRtb(); else if (a === 'pause') setScene('pause'); else if (a === 'mute') setMuted(!isMuted());
}
canvas.addEventListener('contextmenu', e => e.preventDefault());
canvas.addEventListener('mousemove', e => { const m = mpos(e); mouse.x = m.x; mouse.y = m.y; mouse.in = true; mouse.moved = true; if (mouse.drag && Math.hypot(m.x - mouse.drag.x0, m.y - mouse.drag.y0) > 6) mouse.drag.box = true; });
canvas.addEventListener('mouseleave', () => { mouse.in = false; mouse.drag = null; });
canvas.addEventListener('wheel', e => {
  if (scene !== 'play') return; e.preventDefault();
  const m = mpos(e), before = toWorld(m.x, m.y); cam.z = clamp(cam.z * (e.deltaY < 0 ? 1.1 : 1 / 1.1), 0.4, 1.3);
  const after = toWorld(m.x, m.y); cam.x += before.x - after.x; cam.y += before.y - after.y; clampCam();
}, { passive: false });
canvas.addEventListener('mousedown', e => {
  const m = mpos(e); mouse.x = m.x; mouse.y = m.y; startAudio();
  if (scene === 'title') { startPlay(); return; }
  if (scene === 'over' || scene === 'results') { startPlay(); return; }
  if (scene !== 'play') return;
  if (e.button === 2) { issueCommand(m.x, m.y); return; }
  if (e.button !== 0) return;
  if (inMM(m.x, m.y)) { cam.x = (m.x - MM.x) / MM.w * WW; cam.y = (m.y - MM.y) / MM.h * WH; clampCam(); return; }
  mouse.drag = { x0: m.x, y0: m.y, box: false };
});
addEventListener('mouseup', e => {
  if (scene !== 'play' || !mouse.drag || e.button !== 0) { mouse.drag = null; return; }
  const m = mpos(e), d = mouse.drag; mouse.drag = null; const S = state;
  for (const b of ui.buttons) if (m.x >= b.x && m.x <= b.x + b.w && m.y >= b.y && m.y <= b.y + b.h) { uiAction(b.act); return; }
  for (const c of ui.cards) if (m.x >= c.x && m.x <= c.x + c.w && m.y >= c.y && m.y <= c.y + c.h) { if (!c.dead) { if (e.shiftKey) S.sel.has(c.id) ? S.sel.delete(c.id) : S.sel.add(c.id); else S.sel = new Set([c.id]); } return; }
  const own = S.planes.filter((p: Loose) => !p.dead && p.side === 'blue');
  if (d.box) {
    const x0 = Math.min(d.x0, m.x), x1 = Math.max(d.x0, m.x), y0 = Math.min(d.y0, m.y), y1 = Math.max(d.y0, m.y);
    if (!e.shiftKey) S.sel = new Set();
    for (const p of own) { const [x, y] = planeScreen(p); if (x >= x0 && x <= x1 && y >= y0 && y <= y1) S.sel.add(p.id); }
  } else {
    let best = null, bd = 26; for (const p of own) { const [x, y] = planeScreen(p), dd = Math.hypot(x - m.x, y - m.y); if (dd < bd) { bd = dd; best = p; } }
    if (best) { if (e.shiftKey) S.sel.has(best.id) ? S.sel.delete(best.id) : S.sel.add(best.id); else S.sel = new Set([best.id]); tone(600, 0.05, 'square', 0.1); }
    else if (!e.shiftKey) S.sel = new Set();
  }
});
