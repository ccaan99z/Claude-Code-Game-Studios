// The map's ground, with no browser in it: a height grid made from the mountains plus ridged noise, a coast
// with a sea beyond it, a river valley, flat ground around the airfields, and a line of sight over the grid.
// Heights run from 0 (the plain) to about 1 (the highest peak); the sea is a separate mask, not a height.

/** A mountain or hill: a round massif at (x, y), as wide as r, as high as peak. */
export interface Relief { x: number; y: number; r: number; peak: number }
/** A place kept flat (an airfield or radar site): flat inside r, fading to rough ground at 2r. */
export interface FlatSpot { x: number; y: number; r: number }

/** A height grid over the whole map: data[gy * gw + gx] is the height at the cell's centre. */
export interface HeightGrid { gw: number; gh: number; cell: number; data: Float32Array }

function hash2(ix: number, iy: number, seed: number): number {
  let h = Math.imul(ix, 374761393) ^ Math.imul(iy, 668265263) ^ Math.imul(seed, 1103515245);
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}
function vnoise(x: number, y: number, seed: number): number {
  const ix = Math.floor(x), iy = Math.floor(y), fx = x - ix, fy = y - iy;
  const u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
  const a = hash2(ix, iy, seed), b = hash2(ix + 1, iy, seed), c = hash2(ix, iy + 1, seed), d = hash2(ix + 1, iy + 1, seed);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
/** Smooth noise, about 0..0.9. */
export function fbm(x: number, y: number, seed: number, octaves = 4): number {
  let s = 0, a = 0.5, f = 1;
  for (let i = 0; i < octaves; i++) { s += a * vnoise(x * f, y * f, seed + i * 17); f *= 2; a *= 0.5; }
  return s;
}
/** Ridged noise: sharp crests where the noise crosses its middle, about 0..0.7. */
export function ridged(x: number, y: number, seed: number, octaves = 4): number {
  let s = 0, a = 0.5, f = 1;
  for (let i = 0; i < octaves; i++) { const n = 1 - Math.abs(2 * vnoise(x * f, y * f, seed + i * 31) - 1); s += a * n * n; f *= 2; a *= 0.5; }
  return s;
}
const smoothstep = (e0: number, e1: number, v: number): number => { const t = Math.min(1, Math.max(0, (v - e0) / (e1 - e0))); return t * t * (3 - 2 * t); };

/** Where the coast runs on the west side of a map w wide: land lies east of x = coastX(y). */
export const coastX = (y: number, w: number): number => w * 0.06 + 70 * Math.sin(y / 260) + 45 * Math.sin(y / 95 + 1.3);

export interface GridOptions {
  w: number; h: number; cell: number; seed: number;
  massifs: Relief[]; flat: FlatSpot[];
  /** The river's x at a given y (it runs roughly north to south): the ground is carved into a valley along it. */
  riverX: (y: number) => number;
}

/** Builds the height grid: massifs warped and ridged, foothills, a valley along the river, flat ground around the spots. */
export function makeHeightGrid(o: GridOptions): HeightGrid {
  const gw = Math.ceil(o.w / o.cell), gh = Math.ceil(o.h / o.cell), data = new Float32Array(gw * gh);
  for (let gy = 0; gy < gh; gy++) for (let gx = 0; gx < gw; gx++) {
    const x = (gx + 0.5) * o.cell, y = (gy + 0.5) * o.cell;
    const wx = x + 190 * (fbm(x * 0.003, y * 0.003, o.seed + 1, 3) - 0.47), wy = y + 190 * (fbm(x * 0.003 + 7.1, y * 0.003 + 3.3, o.seed + 2, 3) - 0.47);
    let m = 0;
    for (const b of o.massifs) {
      const d2 = ((wx - b.x) ** 2 + (wy - b.y) ** 2) / ((b.r * 1.0) ** 2);
      if (d2 < 9) m = Math.max(m, b.peak * Math.exp(-d2));
    }
    let h = m * (0.5 + 1.25 * ridged(x * 0.006, y * 0.006, o.seed + 3, 4)) + 0.05 * fbm(x * 0.006, y * 0.006, o.seed + 4, 3);
    h *= 1 - 0.92 * Math.exp(-(((x - o.riverX(y)) / 70) ** 2));          // the river valley
    h *= smoothstep(coastX(y, o.w) + 20, coastX(y, o.w) + 320, x);       // a coastal plain
    let flat = 1;
    for (const f of o.flat) flat = Math.min(flat, smoothstep(f.r, f.r * 2, Math.hypot(x - f.x, y - f.y)));
    data[gy * gw + gx] = Math.min(1.15, Math.max(0, h * flat));
  }
  return { gw, gh, cell: o.cell, data };
}

/** The height at a point, interpolated between the grid's cell centres. */
export function sampleHeight(g: HeightGrid, x: number, y: number): number {
  const fx = Math.min(g.gw - 1.001, Math.max(0, x / g.cell - 0.5)), fy = Math.min(g.gh - 1.001, Math.max(0, y / g.cell - 0.5));
  const ix = Math.floor(fx), iy = Math.floor(fy), tx = fx - ix, ty = fy - iy, i = iy * g.gw + ix;
  const a = g.data[i], b = g.data[i + 1], c = g.data[i + g.gw], d = g.data[i + g.gw + 1];
  return a + (b - a) * tx + (c - a) * ty + (a - b - c + d) * tx * ty;
}

/**
 * True when the ground rises above the sight line between two points. A looks from height ha, B is at
 * height hb (both above the plain, in the same units as the heights), so a low target is hidden behind a
 * ridge that a high one is seen over.
 */
export function losBlocked(ax: number, ay: number, ha: number, bx: number, by: number, hb: number, height: (x: number, y: number) => number, steps = 24): boolean {
  for (let i = 1; i < steps; i++) {
    const t = i / steps, x = ax + (bx - ax) * t, y = ay + (by - ay) * t;
    if (height(x, y) > ha + (hb - ha) * t) return true;
  }
  return false;
}
