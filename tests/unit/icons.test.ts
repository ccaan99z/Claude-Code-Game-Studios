import { describe, it, expect, vi } from 'vitest';

// A bare-bones canvas/Path2D so the render module loads without a browser.
class FakePath { n = 0; moveTo() { this.n++; } lineTo() { this.n++; } rect() { this.n++; } ellipse() { this.n++; } closePath() { } }
const ctxStub = new Proxy({}, { get: () => () => { }, set: () => true });
vi.stubGlobal('Path2D', FakePath);
vi.stubEnv('DEV', false); vi.stubGlobal('window', {}); vi.stubGlobal('addEventListener', () => { });
vi.stubGlobal('devicePixelRatio', 1); vi.stubGlobal('innerWidth', 1280); vi.stubGlobal('innerHeight', 720);
vi.stubGlobal('document', { getElementById: () => ({ getContext: () => ctxStub, style: {} }) });

describe('icons', () => {
  it('every plane type and side has a built airframe with all its paths', async () => {
    const { TYPES } = await import('../../src/game/map');
    const { planeShapes } = await import('../../src/render/sprites');
    for (const t of TYPES) for (const side of ['blue', 'red']) {
      const b = planeShapes.PATHS[t]?.[side];
      expect(b, t + side).toBeTruthy();
      expect(b.sil && b.wing && b.lit && b.low && b.dark && b.trim && b.glass && b.glint && b.fins && b.panel && b.disc && b.mark, t + side).toBeTruthy();
    }
  });
  it('blue and red fly different designs for each type', async () => {
    const { DESIGNS } = await import('../../src/render/aircraftDesigns');
    const { TYPES } = await import('../../src/game/map');
    for (const t of TYPES) expect(JSON.stringify(DESIGNS[t].blue.fus)).not.toBe(JSON.stringify(DESIGNS[t].red.fus));
  });
  it('point kinds are ones the world drawer handles (air or radar)', async () => {
    const { POINT_DEFS } = await import('../../src/game/map');
    for (const p of POINT_DEFS) expect(['air', 'radar']).toContain(p.kind);
  });
});
