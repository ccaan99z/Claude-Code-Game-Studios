// Rules with no browser in them: the seeded random, the small maths and the pure game rules.

let seed = 0;
/** Sets the seed the next rng() calls start from. */
export function setSeed(s: number): void { seed = s; }
/** The game's only source of chance (mulberry32), seeded and repeatable. */
export function rng(): number {
  seed = (seed + 0x6D2B79F5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), seed | 1);
  t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}

export const clamp = (v: number, a: number, b: number): number => Math.max(a, Math.min(b, v));
export const dist = (a: { x: number; y: number }, b: { x: number; y: number }): number => Math.hypot(a.x - b.x, a.y - b.y);
/** The signed turn from angle a to angle b, in -PI..PI. */
export const angDiff = (a: number, b: number): number => { let d = b - a; while (d > Math.PI) d -= 2 * Math.PI; while (d < -Math.PI) d += 2 * Math.PI; return d; };
/** Seconds as mm:ss. */
export const fmtTime = (s: number): string => `${String(Math.floor(s / 60)).padStart(2, '0')}:${String(Math.floor(s % 60)).padStart(2, '0')}`;

/** A red point bombed down to its soft level can be taken by troops (hp at or under frac of its maximum). */
export function isSoftened(owner: string | null, hp: number, maxhp: number, frac: number): boolean {
  return owner === 'red' && hp > 0 && hp <= maxhp * frac + 0.5;
}

/** Chance a missile hits: the base, plus the radar bonus inside friendly radar range. */
export function hitChance(base: number, bonus: number, supported: boolean): number {
  return base + (supported ? bonus : 0);
}

/** One airfield hands out take-off slots in turn: how long this plane waits, and when the next slot opens. */
export function nextLaunchSlot(launchT: number, now: number, interval: number): { wait: number; next: number } {
  const t = Math.max(launchT, now);
  return { wait: t - now, next: t + interval };
}

/** Seconds between enemy raids: the start interval shrinks each raid down to a floor. */
export function raidGap(start: number, shrink: number, n: number, min: number): number {
  return Math.max(min, start - shrink * n);
}

/** True when the straight line from (ax, ay) to (bx, by) passes through a circle that holds neither end.
 *  Ground radar uses it: a mountain between the radar and a target casts a radar shadow. */
export function segmentBlocked(ax: number, ay: number, bx: number, by: number, circles: { x: number; y: number; r: number }[]): boolean {
  const dx = bx - ax, dy = by - ay, len2 = dx * dx + dy * dy;
  for (const c of circles) {
    if (Math.hypot(ax - c.x, ay - c.y) < c.r || Math.hypot(bx - c.x, by - c.y) < c.r) continue;
    const t = len2 === 0 ? 0 : clamp(((c.x - ax) * dx + (c.y - ay) * dy) / len2, 0, 1);
    if (Math.hypot(ax + dx * t - c.x, ay + dy * t - c.y) < c.r) return true;
  }
  return false;
}
