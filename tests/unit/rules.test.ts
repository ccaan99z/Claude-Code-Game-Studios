// Vitest: the rules in src/game/, run in Node with no browser.
import { describe, expect, it } from 'vitest';
import config from '../../data/config.json';
import { hitChance, isSoftened, nextLaunchSlot, raidGap, rng, segmentBlocked, setSeed } from '../../src/game/rules';

const v = (k: keyof typeof config) => (config[k] as { value: number }).value;

describe('rng', () => {
  it('repeats the same numbers for the same seed', () => {
    setSeed(7); const first = [rng(), rng(), rng()];
    setSeed(7);
    expect([rng(), rng(), rng()]).toEqual(first);
    expect(first.every(n => n >= 0 && n < 1)).toBe(true);
  });
});

describe('isSoftened', () => {
  it('is true for a red point bombed down to the soft level, false above it', () => {
    const max = v('airfieldHp'), frac = v('weakFrac');
    expect(isSoftened('red', max * frac, max, frac)).toBe(true);
    expect(isSoftened('red', max * frac + 20, max, frac)).toBe(false);
  });
  it('is never true for a blue point or a destroyed one', () => {
    expect(isSoftened('blue', 1, 200, v('weakFrac'))).toBe(false);
    expect(isSoftened('red', 0, 200, v('weakFrac'))).toBe(false);
  });
});

describe('hitChance', () => {
  it('adds the radar bonus only inside friendly radar range', () => {
    expect(hitChance(v('missileHitChance'), v('radarLockBonus'), false)).toBeCloseTo(v('missileHitChance'), 9);
    expect(hitChance(v('missileHitChance'), v('radarLockBonus'), true)).toBeCloseTo(v('missileHitChance') + v('radarLockBonus'), 9);
  });
});

describe('nextLaunchSlot', () => {
  it('lets the first plane go at once and each next one an interval later', () => {
    const gap = v('takeoffInterval');
    const a = nextLaunchSlot(0, 10, gap);
    expect(a.wait).toBe(0);
    const b = nextLaunchSlot(a.next, 10, gap);
    expect(b.wait).toBeCloseTo(gap, 9);
    expect(nextLaunchSlot(b.next, 10, gap).wait).toBeCloseTo(2 * gap, 9);
  });
});

describe('raidGap', () => {
  it('shrinks every raid and stops at the floor', () => {
    const g = (n: number) => raidGap(v('raidInterval'), v('raidShrink'), n, v('raidMinInterval'));
    expect(g(0)).toBe(v('raidInterval'));
    expect(g(1)).toBe(v('raidInterval') - v('raidShrink'));
    expect(g(99)).toBe(v('raidMinInterval'));
  });
});

describe('segmentBlocked', () => {
  const ridge = [{ x: 100, y: 0, r: 30 }];
  it('blocks a line that passes through a mountain', () => {
    expect(segmentBlocked(0, 0, 200, 0, ridge)).toBe(true);
  });
  it('lets a line pass beside the mountain', () => {
    expect(segmentBlocked(0, 100, 200, 100, ridge)).toBe(false);
  });
  it('does not block when an end of the line is inside the mountain', () => {
    expect(segmentBlocked(0, 0, 110, 0, ridge)).toBe(false);
  });
});
