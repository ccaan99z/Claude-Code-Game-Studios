// What the enemy can see and how it weighs a target: pure functions with no config, canvas or state in them
// (ranges and the line-of-sight test come in as arguments), so Vitest can run them in Node.

export interface Pos { x: number; y: number }
/** One red sensor: a radar point, a scout or a plane's own eyes. h is its height for the line-of-sight test. */
export interface Src extends Pos { r: number; h: number }
/** Detection ranges, the same numbers the player's fog of war uses. */
export interface Ranges { air: number; radar: number; scout: number; sight: number }
/** True when the ground blocks the view from (ax, ay, ha) to (bx, by, hb). */
export type Blocked = (ax: number, ay: number, ha: number, bx: number, by: number, hb: number) => boolean

interface SPoint extends Pos { owner: string | null; hp: number; kind: string }
interface SPlane extends Pos { id: number; side: string; type: string; dead: boolean; alt: number }

/** Red's sensors, mirrored from the player's: red radar points, airborne red scouts and the sight of every airborne red plane. */
export function redSources(pts: SPoint[], planes: SPlane[], rg: Ranges, flyH: (p: SPlane) => number): Src[] {
  const out: Src[] = [];
  for (const pt of pts) if (pt.owner === 'red' && pt.hp > 0) out.push({ x: pt.x, y: pt.y, r: pt.kind === 'air' ? rg.air : rg.radar, h: 0.05 });
  for (const p of planes) if (!p.dead && p.side === 'red' && p.alt > 0.5) out.push({ x: p.x, y: p.y, r: p.type === 'scout' ? rg.scout : rg.sight, h: flyH(p) });
  return out;
}

/** The ids of the airborne blue planes inside some red sensor's range and not hidden behind a ridge. */
export function detectedBlues(planes: SPlane[], srcs: Src[], blocked: Blocked, flyH: (p: SPlane) => number): Set<number> {
  const seen = new Set<number>();
  for (const p of planes) {
    if (p.dead || p.side !== 'blue' || p.alt <= 0.5) continue;
    const h = flyH(p);
    for (const s of srcs) if ((p.x - s.x) ** 2 + (p.y - s.y) ** 2 <= s.r * s.r && !blocked(s.x, s.y, s.h, p.x, p.y, h)) { seen.add(p.id); break; }
  }
  return seen;
}

/** What red knows about the ground around a blue point when it weighs it as a raid target. */
export interface TargetCtx {
  /** Blue fighters near the point that red knows of (detected in the air, or parked at an airfield). */
  defenders: number;
  /** Distance to the nearest other blue airfield. */
  airfieldDist: number;
  /** True when another blue radar or airfield covers the point. */
  covered: boolean;
  /** True when the point was red at the start and blue holds it now. */
  lost: boolean;
}
export interface TargetW { weakBias: number; isolationDist: number; retakeBias: number }

/**
 * The weight of a blue point as a raid target: its base value (radars count most) times a "weak spot" factor
 * (few defenders, far from other airfields, hurt, outside radar cover), times a bonus when it is a lost red point.
 */
export function targetWeight(pt: { kind: string; id: string; hp: number; maxhp: number }, c: TargetCtx, w: TargetW): number {
  const base = pt.kind === 'radar' ? 1.5 : pt.id === 'A1' ? 0.8 : 1.3;
  const weak = 0.4 / (1 + c.defenders) + 0.2 * Math.min(1, c.airfieldDist / w.isolationDist) + 0.2 * (1 - pt.hp / pt.maxhp) + (c.covered ? 0 : 0.2);
  return base * (0.5 + w.weakBias * weak) * (c.lost ? 1 + w.retakeBias : 1);
}

/** Picks an index by weight; r is a draw in [0, 1) from the game's seeded rng. */
export function pickWeighted(weights: number[], r: number): number {
  let x = r * weights.reduce((a, b) => a + b, 0);
  for (let i = 0; i < weights.length; i++) { x -= weights[i]; if (x <= 0) return i; }
  return weights.length - 1;
}

/** Where escort i of n flies: ahead of the bomber along its heading, fanned out to the sides. */
export function escortSpot(b: Pos & { h: number }, i: number, n: number, ahead: number, side: number): Pos {
  const lat = n > 1 ? (i - (n - 1) / 2) * 2 * side / (n - 1) : side * (i % 2 ? -1 : 1) * 0.5;
  const c = Math.cos(b.h), s = Math.sin(b.h);
  return { x: b.x + c * ahead - s * lat, y: b.y + s * ahead + c * lat };
}
