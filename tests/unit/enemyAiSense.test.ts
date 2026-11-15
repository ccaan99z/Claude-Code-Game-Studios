// Vitest: what red can see, how it weighs raid targets and where its escorts fly (src/game/enemyAiSense.ts).
import { describe, expect, it } from 'vitest';
import config from '../../data/config.json';
import { detectedBlues, escortSpot, pickWeighted, redSources, targetWeight, type Ranges } from '../../src/game/enemyAiSense';

const v = (k: keyof typeof config) => (config[k] as { value: number }).value;
const rg: Ranges = { air: v('radarRangeAirfield'), radar: v('radarRangeSite'), scout: v('radarRangeScout'), sight: v('sightRange') };
const flyH = () => 0.4, open = () => false;
const plane = (id: number, side: string, x: number, y: number, type = 'fighter') => ({ id, side, type, x, y, dead: false, alt: 1 });
const redRadar = { x: 0, y: 0, owner: 'red', hp: 100, kind: 'radar' };

describe('red detection', () => {
  it('ignores a blue plane outside every red sensor, sees one inside radar range', () => {
    const srcs = redSources([redRadar], [], rg, flyH);
    const planes = [plane(1, 'blue', rg.radar + 200, 0), plane(2, 'blue', rg.radar - 200, 0)];
    const seen = detectedBlues(planes, srcs, open, flyH);
    expect(seen.has(1)).toBe(false);
    expect(seen.has(2)).toBe(true);
  });
  it('does not see a plane hidden behind a ridge, nor a parked one', () => {
    const srcs = redSources([redRadar], [], rg, flyH);
    const parked = { ...plane(3, 'blue', 100, 0), alt: 0 };
    expect(detectedBlues([plane(4, 'blue', 100, 0)], srcs, () => true, flyH).size).toBe(0);
    expect(detectedBlues([parked], srcs, open, flyH).size).toBe(0);
  });
  it('a red scout extends detection, a dead radar sees nothing', () => {
    const scout = plane(9, 'red', 3000, 0, 'scout');
    const srcs = redSources([{ ...redRadar, hp: 0 }], [scout], rg, flyH);
    expect(detectedBlues([plane(5, 'blue', 3000 + rg.scout - 100, 0)], srcs, open, flyH).has(5)).toBe(true);
    expect(detectedBlues([plane(6, 'blue', 10, 0)], srcs, open, flyH).has(6)).toBe(false);
  });
});

describe('raid target weight', () => {
  const w = { weakBias: v('raidWeakBias'), isolationDist: v('raidIsolationDist'), retakeBias: v('raidRetakeBias') };
  const pt = { kind: 'air', id: 'A2', hp: 100, maxhp: 100 };
  const guarded = { defenders: 3, airfieldDist: 400, covered: true, lost: false };
  const bare = { defenders: 0, airfieldDist: v('raidIsolationDist'), covered: false, lost: false };
  it('prefers an undefended, isolated, uncovered point over a guarded one', () => {
    expect(targetWeight(pt, bare, w)).toBeGreaterThan(targetWeight(pt, guarded, w) * 2);
  });
  it('prefers a hurt point, and a lost red point, all else equal', () => {
    expect(targetWeight({ ...pt, hp: 30 }, guarded, w)).toBeGreaterThan(targetWeight(pt, guarded, w));
    expect(targetWeight(pt, { ...guarded, lost: true }, w)).toBeGreaterThan(targetWeight(pt, guarded, w));
  });
  it('still values a radar over an airfield, and keeps every point possible', () => {
    expect(targetWeight({ ...pt, kind: 'radar', id: 'R1' }, guarded, w)).toBeGreaterThan(targetWeight(pt, guarded, w));
    expect(targetWeight(pt, guarded, w)).toBeGreaterThan(0);
  });
  it('picks by weight from a draw', () => {
    expect(pickWeighted([1, 1, 2], 0.1)).toBe(0);
    expect(pickWeighted([1, 1, 2], 0.9)).toBe(2);
  });
});

describe('escort positions', () => {
  it('keeps every escort within reach of the bomber, ahead of it, and apart from each other', () => {
    const b = { x: 500, y: 300, h: 0.7 };
    const ahead = v('escortAhead'), side = v('escortSide'), n = 3;
    const spots = [0, 1, 2].map(i => escortSpot(b, i, n, ahead, side));
    for (const s of spots) expect(Math.hypot(s.x - b.x, s.y - b.y)).toBeLessThan(Math.hypot(ahead, side) + 1);
    for (const s of spots) expect((s.x - b.x) * Math.cos(b.h) + (s.y - b.y) * Math.sin(b.h)).toBeCloseTo(ahead, 6);
    expect(Math.hypot(spots[0].x - spots[2].x, spots[0].y - spots[2].y)).toBeGreaterThan(side);
  });
  it('a lone escort still sits beside the bomber line, not on it', () => {
    const s = escortSpot({ x: 0, y: 0, h: 0 }, 0, 1, 100, 80);
    expect(s.x).toBeCloseTo(100, 6);
    expect(Math.abs(s.y)).toBeGreaterThan(0);
  });
});
