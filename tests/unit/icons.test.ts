import { describe, it, expect, vi } from 'vitest';

// A bare-bones canvas/Path2D so the render module loads without a browser.
class FakePath { n = 0; moveTo() { this.n++; } lineTo() { this.n++; } rect() { this.n++; } ellipse() { this.n++; } closePath() { } }
const ctxStub = new Proxy({}, { get: () => () => { }, set: () => true });
vi.stubGlobal('Path2D', FakePath);
vi.stubEnv('DEV', false); vi.stubGlobal('window', {}); vi.stubGlobal('addEventListener', () => { });
vi.stubGlobal('devicePixelRatio', 1); vi.stubGlobal('innerWidth', 1280); vi.stubGlobal('innerHeight', 720);
vi.stubGlobal('document', { getElementById: () => ({ getContext: () => ctxStub, style: {} }) });

describe('icons', () => {
  it('every plane type has a silhouette and detail paths', async () => {
    const { TYPES } = await import('../../src/game/map');
    const { planeShapes } = await import('../../src/render/sprites');
    for (const t of TYPES) {
      expect(planeShapes.PATHS[t], t).toBeTruthy();
      const d = planeShapes.DETAIL[t];
      expect(d.dark && d.glass && d.lit && d.low && d.spine, t).toBeTruthy();
    }
  });
  it('point kinds are ones the world drawer handles (air or radar)', async () => {
    const { POINT_DEFS } = await import('../../src/game/map');
    for (const p of POINT_DEFS) expect(['air', 'radar']).toContain(p.kind);
  });
});
