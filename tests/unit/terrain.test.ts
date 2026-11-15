// Vitest: the map's ground and the line of sight over it, run in Node with no browser.
import { describe, expect, it } from 'vitest';
import { coastX, losBlocked, makeHeightGrid, sampleHeight, type GridOptions } from '../../src/game/terrain';

const opts: GridOptions = {
  w: 2000, h: 1500, cell: 20, seed: 5,
  massifs: [{ x: 1200, y: 700, r: 220, peak: 1 }],
  flat: [{ x: 1200, y: 700, r: 0 }],
  riverX: () => 700,
};

describe('makeHeightGrid', () => {
  it('builds the same ground from the same seed', () => {
    const a = makeHeightGrid({ ...opts, flat: [] }), b = makeHeightGrid({ ...opts, flat: [] });
    expect(Array.from(a.data.slice(0, 200))).toEqual(Array.from(b.data.slice(0, 200)));
  });
  it('raises the massif and leaves the far plain low', () => {
    const g = makeHeightGrid({ ...opts, flat: [] });
    expect(Math.max(...Array.from(g.data))).toBeGreaterThan(0.4);
    expect(sampleHeight(g, 1900, 1400)).toBeLessThan(0.15);
  });
  it('keeps the ground flat around an airfield', () => {
    const g = makeHeightGrid({ ...opts, flat: [{ x: 1200, y: 700, r: 300 }] });
    expect(sampleHeight(g, 1200, 700)).toBe(0);
  });
  it('cuts a valley along the river', () => {
    const g = makeHeightGrid({ ...opts, massifs: [{ x: 700, y: 700, r: 300, peak: 1 }], flat: [], riverX: () => 700 });
    expect(sampleHeight(g, 700, 700)).toBeLessThan(sampleHeight(g, 700 + 140, 700));
  });
});

describe('coastX', () => {
  it('keeps the coast on the west edge of the map', () => {
    for (let y = 0; y < 4000; y += 100) expect(coastX(y, 5000)).toBeGreaterThan(100);
    for (let y = 0; y < 4000; y += 100) expect(coastX(y, 5000)).toBeLessThan(600);
  });
});

describe('losBlocked', () => {
  const ridge = (x: number): number => (Math.abs(x - 100) < 30 ? 1 : 0);
  it('hides a low target behind a mountain', () => {
    expect(losBlocked(0, 0, 0.05, 200, 0, 0.1, ridge)).toBe(true);
  });
  it('shows a high target over the same mountain', () => {
    expect(losBlocked(0, 0, 0.05, 200, 0, 3, ridge)).toBe(false);
  });
  it('lets a line pass beside the mountain', () => {
    expect(losBlocked(0, 0, 0.05, 60, 0, 0.1, ridge)).toBe(false);
  });
});
