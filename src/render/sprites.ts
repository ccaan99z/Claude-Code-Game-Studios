// Side colours and the plane silhouettes (drawn with the canvas; nothing here changes the game).
import { ctx } from '../screen';
import { TILT, TYPES } from '../game/map';
import type { Loose } from '../game/types';

export const COL = { blue: '#37c9e6', blueD: '#12566f', red: '#ef4b4b', redD: '#6b1517', neu: '#aab0b9', neuD: '#4a4f58' };
export const sideCol = (s: Loose, dark?: Loose) => s === 'blue' ? (dark ? COL.blueD : COL.blue) : s === 'red' ? (dark ? COL.redD : COL.red) : (dark ? COL.neuD : COL.neu);

// ---- Silhouettes (nose to +x; half outlines mirrored) ---------------------------------------
const HALF: Loose = {
  // fighter: sharp nose, swept delta wings, small tailplanes
  fighter: [[19, 0], [11, 1.6], [5, 2.6], [-2, 13.5], [-6.5, 13.5], [-4.5, 3.4], [-9, 2.8], [-13, 7], [-15.5, 7], [-14.5, 0]],
  // bomber: blunt nose, long straight wings, wide body, broad tail
  bomber: [[22, 0], [20, 3], [16, 4.6], [7, 5], [6, 21], [-0.5, 21], [-2, 5.6], [-13, 5], [-17, 11.5], [-21.5, 11.5], [-22, 0]],
  // scout: needle nose, very long thin wings, slim body, big tail
  scout: [[28, 0], [12, 1.6], [3.5, 2], [2.5, 19], [-0.5, 19], [-3, 2.2], [-19, 1.8], [-22.5, 7], [-25.5, 7], [-26, 0]],
  // transport: rounded fat body, high wing, T-tail
  transport: [[20, 0], [17.5, 4.5], [13, 7.5], [-3, 8], [-3, 17], [-9, 17], [-11, 8], [-19, 7.5], [-21, 12.5], [-24, 12.5], [-24.5, 0]],
};
// Detail shapes per type, built once: engines/dark parts, glass, and a lit upper half (light from the upper left).
type Detail = { dark: Path2D; glass: Path2D; lit: Path2D; low: Path2D; spine: Path2D };
const rect = (p: Path2D, x: number, y: number, w: number, h: number) => p.rect(x, y, w, h);
const poly = (p: Path2D, pts: number[][]) => { p.moveTo(pts[0][0], pts[0][1]); for (let i = 1; i < pts.length; i++) p.lineTo(pts[i][0], pts[i][1]); p.closePath(); };
const PATHS: Loose = {}, DETAIL: Record<string, Detail> = {};
for (const k of TYPES) {
  const h = HALF[k], p = new Path2D();
  p.moveTo(h[0][0], h[0][1]);
  for (let i = 1; i < h.length; i++) p.lineTo(h[i][0], h[i][1]);
  for (let i = h.length - 1; i >= 0; i--) p.lineTo(h[i][0], -h[i][1]);
  p.closePath(); PATHS[k] = p;
  const lit = new Path2D(); lit.moveTo(h[0][0], 0); for (let i = 0; i < h.length; i++) lit.lineTo(h[i][0], -h[i][1]); lit.lineTo(h[h.length - 1][0], 0); lit.closePath();
  const low = new Path2D(); low.moveTo(h[0][0], 0); for (let i = 0; i < h.length; i++) low.lineTo(h[i][0], h[i][1]); low.lineTo(h[h.length - 1][0], 0); low.closePath();
  const dark = new Path2D(), glass = new Path2D(), spine = new Path2D();
  if (k === 'fighter') {
    rect(dark, -16, -3.4, 3.6, 2.4); rect(dark, -16, 1, 3.6, 2.4); // twin exhausts
    rect(dark, -9, -9.5, 5, 1.6); rect(dark, -9, 7.9, 5, 1.6); // wing-root intakes read as stripes
    poly(glass, [[11, 0], [6, -2.2], [2, -1.9], [1, 0], [2, 1.9], [6, 2.2]]);
    spine.moveTo(-14, 0); spine.lineTo(-1, 0);
  } else if (k === 'bomber') {
    for (const y of [-15, -9, 9, 15]) { rect(dark, 1, y - 1.9, 9, 3.8); rect(dark, 10, y - 1.2, 1.4, 2.4); } // four nacelles with spinner caps
    rect(dark, -19, -1.2, 7, 2.4); // tail gun/fairing
    poly(glass, [[19, 0], [14.5, -2.6], [11, -2.6], [10, 0], [11, 2.6], [14.5, 2.6]]);
    spine.moveTo(-18, 0); spine.lineTo(8, 0);
  } else if (k === 'scout') {
    poly(dark, [[-3, 0], [-14, -2.8], [-14, 2.8]]); // tail fin spread
    dark.moveTo(1, 0); dark.ellipse(-8, 0, 4.2, 1.6, 0, 0, 6.28); // dorsal sensor pod
    poly(glass, [[14, 0], [8, -1.6], [5, 0], [8, 1.6]]);
    spine.moveTo(-22, 0); spine.lineTo(12, 0);
  } else {
    rect(dark, -3, -13.5, 7, 2.8); rect(dark, -3, 10.7, 7, 2.8); // two wing engines
    rect(dark, -14, -3.2, 10, 6.4); // cargo hatch / ramp
    poly(glass, [[17, 0], [12.5, -3.4], [9, -3.4], [8, 0], [9, 3.4], [12.5, 3.4]]);
    spine.moveTo(-23, 0); spine.lineTo(7, 0);
  }
  DETAIL[k] = { dark, glass, lit, low, spine };
}
export function drawPlane(type: Loose, side: Loose, px: Loose, py: Loose, h: Loose, sc: Loose, alpha = 1, shadow = false) {
  ctx.save(); ctx.globalAlpha = alpha; ctx.translate(px, py); ctx.scale(1, TILT); ctx.rotate(h); ctx.scale(sc, sc);
  if (shadow) { ctx.fillStyle = 'rgba(0,0,0,0.3)'; ctx.fill(PATHS[type]); ctx.restore(); return; }
  const d = DETAIL[type], body = PATHS[type], dk = sideCol(side, true);
  ctx.fillStyle = sideCol(side); ctx.fill(body);
  ctx.fillStyle = 'rgba(255,255,255,0.22)'; ctx.fill(d.lit); // lit upper half
  ctx.fillStyle = 'rgba(0,0,0,0.18)'; ctx.fill(d.low); // shaded lower half
  ctx.lineWidth = 1.3 / sc * 1.2; ctx.lineJoin = 'round'; ctx.strokeStyle = dk; ctx.stroke(body);
  ctx.lineWidth = 0.9; ctx.stroke(d.spine);
  ctx.fillStyle = dk; ctx.fill(d.dark);
  ctx.fillStyle = type === 'scout' ? '#f4f0c8' : '#d7f3ff'; ctx.fill(d.glass);
  ctx.lineWidth = 0.7; ctx.strokeStyle = dk; ctx.stroke(d.glass);
  ctx.restore();
}
/** The silhouette and detail paths exist for every plane type (for tests). */
export const planeShapes = { PATHS, DETAIL };
