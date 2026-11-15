// Side colours and the plane silhouettes (drawn with the canvas; nothing here changes the game).
import { ctx } from '../screen';
import { TILT, TYPES } from '../game/map';
import type { Loose } from '../game/types';

export const COL = { blue: '#37c9e6', blueD: '#12566f', red: '#ef4b4b', redD: '#6b1517', neu: '#aab0b9', neuD: '#4a4f58' };
export const sideCol = (s: Loose, dark?: Loose) => s === 'blue' ? (dark ? COL.blueD : COL.blue) : s === 'red' ? (dark ? COL.redD : COL.red) : (dark ? COL.neuD : COL.neu);

// ---- Silhouettes (nose to +x; half outlines mirrored) ---------------------------------------
const HALF: Loose = {
  fighter: [[17, 0], [6, 2.2], [-1, 12.5], [-5, 12.5], [-3, 3], [-9, 2.6], [-12.5, 6.5], [-14.5, 6.5], [-13, 0]],
  bomber: [[22, 0], [17, 3.5], [6, 4.5], [5, 20], [0, 20], [-2, 5.5], [-14, 4.5], [-18, 10], [-21, 10], [-21, 0]],
  scout: [[27, 0], [12, 1.7], [3, 2.2], [2.5, 17], [-1, 17], [-3, 2.4], [-20, 1.8], [-23, 5.5], [-25, 5.5], [-25, 0]],
  transport: [[19, 0], [14, 6], [-4, 7], [-4, 16], [-9, 16], [-11, 7], [-18, 6.5], [-21, 12], [-23, 12], [-23, 0]],
};
const PATHS: Loose = {};
for (const k of TYPES) {
  const h = HALF[k], p = new Path2D();
  p.moveTo(h[0][0], h[0][1]);
  for (let i = 1; i < h.length; i++) p.lineTo(h[i][0], h[i][1]);
  for (let i = h.length - 1; i >= 0; i--) p.lineTo(h[i][0], -h[i][1]);
  p.closePath(); PATHS[k] = p;
}
export function drawPlane(type: Loose, side: Loose, px: Loose, py: Loose, h: Loose, sc: Loose, alpha = 1, shadow = false) {
  ctx.save(); ctx.globalAlpha = alpha; ctx.translate(px, py); ctx.scale(1, TILT); ctx.rotate(h); ctx.scale(sc, sc);
  if (shadow) { ctx.fillStyle = 'rgba(0,0,0,0.3)'; ctx.fill(PATHS[type]); ctx.restore(); return; }
  ctx.fillStyle = sideCol(side); ctx.fill(PATHS[type]);
  ctx.lineWidth = 1.3 / sc * 1.2; ctx.strokeStyle = sideCol(side, true); ctx.stroke(PATHS[type]);
  ctx.fillStyle = sideCol(side, true);
  if (type === 'bomber') { for (const y of [-14, -8, 8, 14]) ctx.fillRect(1, y - 1.7, 8, 3.4); ctx.fillRect(-20, -1, 6, 2); }
  if (type === 'fighter') { ctx.fillRect(-14, -3.2, 3, 2); ctx.fillRect(-14, 1.2, 3, 2); }
  if (type === 'scout') { ctx.beginPath(); ctx.moveTo(-2, 0); ctx.lineTo(-12, -2.4); ctx.lineTo(-12, 2.4); ctx.closePath(); ctx.fill(); }
  if (type === 'transport') { ctx.fillRect(-12, -3.6, 9, 7.2); ctx.fillRect(-4, -14, 2.4, 5); ctx.fillRect(-4, 9, 2.4, 5); }
  ctx.fillStyle = type === 'scout' ? '#f4f0c8' : '#d7f3ff';
  ctx.beginPath(); ctx.moveTo(type === 'bomber' ? 15 : 10, 0); ctx.lineTo(type === 'bomber' ? 9 : 4, -2); ctx.lineTo(type === 'bomber' ? 7 : 2, 0); ctx.lineTo(type === 'bomber' ? 9 : 4, 2); ctx.closePath(); ctx.fill();
  ctx.restore();
}
