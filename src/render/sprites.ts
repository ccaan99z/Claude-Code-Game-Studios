// Side colours and the plane airframes (drawn with the canvas; nothing here changes the game).
import { ctx } from '../screen';
import { TILT, TYPES } from '../game/map';
import type { Loose } from '../game/types';
import { DESIGNS } from './aircraftDesigns';
import type { Design, Pt } from './aircraftDesigns';

export const COL = { blue: '#37c9e6', blueD: '#12566f', red: '#ef4b4b', redD: '#6b1517', neu: '#aab0b9', neuD: '#4a4f58' };
export const sideCol = (s: Loose, dark?: Loose) => s === 'blue' ? (dark ? COL.blueD : COL.blue) : s === 'red' ? (dark ? COL.redD : COL.red) : (dark ? COL.neuD : COL.neu);

// ---- Airframes: every Path2D is built once at load (blue and red fly different designs) --------
type Built = { sil: Path2D; wing: Path2D; lit: Path2D; low: Path2D; dark: Path2D; rad: Path2D | null; trim: Path2D; glass: Path2D; glint: Path2D; fins: Path2D; panel: Path2D; disc: Path2D; mark: Path2D };
/** Adds a polygon with one fixed winding (mirrored across the long axis if asked) so overlapping parts never cancel. */
const addPoly = (p: Path2D, pts: Pt[], mirror: boolean) => {
  const n = pts.length; let a = 0;
  for (let i = 0; i < n; i++) { const q = pts[(i + 1) % n]; a += pts[i][0] * q[1] - q[0] * pts[i][1]; }
  const rev = (a < 0) !== mirror;
  for (let i = 0; i < n; i++) { const q = pts[rev ? n - 1 - i : i]; const y = mirror ? -q[1] : q[1]; if (i) p.lineTo(q[0], y); else p.moveTo(q[0], y); }
  p.closePath();
};
const both = (p: Path2D, pts: Pt[]) => { addPoly(p, pts, false); addPoly(p, pts, true); };
const seg = (p: Path2D, s: number[]) => { p.moveTo(s[0], s[1]); p.lineTo(s[2], s[3]); p.moveTo(s[0], -s[1]); p.lineTo(s[2], -s[3]); };
function build(d: Design): Built {
  const b: Built = { sil: new Path2D(), wing: new Path2D(), lit: new Path2D(), low: new Path2D(), dark: new Path2D(), rad: null, trim: new Path2D(), glass: new Path2D(), glint: new Path2D(), fins: new Path2D(), panel: new Path2D(), disc: new Path2D(), mark: new Path2D() };
  const part = (pts: Pt[]) => { both(b.sil, pts); addPoly(b.lit, pts, true); addPoly(b.low, pts, false); };
  part(d.fus);
  for (const w of d.wings) { part(w); both(b.wing, w); }
  for (const x of d.dark) { part(x); both(b.dark, x); }
  if (d.rad) { part(d.rad); b.rad = new Path2D(); both(b.rad, d.rad); }
  for (const t of d.trim) both(b.trim, t);
  both(b.glass, d.glass); addPoly(b.glint, d.glint, false);
  for (const s of d.fins) seg(b.fins, s);
  for (const s of d.panel) seg(b.panel, s);
  for (const [x, y, ry] of d.discs) for (const sy of [y, -y]) { b.disc.moveTo(x + 0.7, sy); b.disc.ellipse(x, sy, 0.7, ry, 0, 0, 6.2832); }
  for (const [x, y, r] of d.mark) for (const sy of [y, -y]) {
    if (d.markShape === 'circle') { b.mark.moveTo(x + r, sy); b.mark.ellipse(x, sy, r, r, 0, 0, 6.2832); }
    else { b.mark.moveTo(x + r, sy); b.mark.lineTo(x, sy + r); b.mark.lineTo(x - r, sy); b.mark.lineTo(x, sy - r); b.mark.closePath(); }
  }
  return b;
}
const PATHS: Record<string, Record<string, Built>> = {};
for (const k of TYPES) { const dd = DESIGNS[k] || DESIGNS.fighter; PATHS[k] = { blue: build(dd.blue), red: build(dd.red) }; }

/** Draws one plane: light from the top-left (the lit half is lighter), flat two-tone shading, no per-call allocations. */
export function drawPlane(type: Loose, side: Loose, px: Loose, py: Loose, h: Loose, sc: Loose, alpha = 1, shadow = false) {
  const set = PATHS[type] || PATHS.fighter, b = set[side === 'red' ? 'red' : 'blue'];
  ctx.save(); ctx.globalAlpha = alpha; ctx.translate(px, py); ctx.scale(1, TILT); ctx.rotate(h); ctx.scale(sc, sc);
  if (shadow) { ctx.fillStyle = 'rgba(0,0,0,0.3)'; ctx.fill(b.sil); ctx.restore(); return; }
  const dk = sideCol(side, true);
  ctx.lineJoin = 'round'; ctx.lineWidth = 3 / sc; ctx.strokeStyle = dk; ctx.stroke(b.sil); // outline: the inner half is covered by the fill
  ctx.fillStyle = sideCol(side); ctx.fill(b.sil);
  ctx.fillStyle = 'rgba(0,0,0,0.11)'; ctx.fill(b.wing); // wings a tone darker than the fuselage
  ctx.fillStyle = 'rgba(255,255,255,0.2)'; ctx.fill(b.lit);
  ctx.fillStyle = 'rgba(0,0,0,0.18)'; ctx.fill(b.low);
  ctx.fillStyle = dk; ctx.fill(b.dark); ctx.fill(b.trim);
  if (b.rad) { ctx.fillStyle = 'rgba(232,238,244,0.9)'; ctx.fill(b.rad); }
  ctx.lineWidth = 0.35; ctx.strokeStyle = 'rgba(0,0,0,0.3)'; ctx.stroke(b.panel);
  ctx.lineWidth = 1.2; ctx.strokeStyle = dk; ctx.stroke(b.fins);
  ctx.fillStyle = 'rgba(225,235,245,0.4)'; ctx.fill(b.disc);
  ctx.fillStyle = type === 'scout' ? '#f4f0c8' : '#d7f3ff'; ctx.fill(b.glass);
  ctx.fillStyle = 'rgba(255,255,255,0.85)'; ctx.fill(b.glint);
  ctx.fillStyle = 'rgba(255,255,255,0.75)'; ctx.fill(b.mark);
  ctx.restore();
}
/** Every plane type has a built airframe per side (for tests). */
export const planeShapes = { PATHS };
