// The map: world size, the strategic points, the ground (height grid) and the per-type lookups.
// Pure data and maths; no canvas.
import { tune } from '../config';
import { makeHeightGrid, sampleHeight } from './terrain';
import type { Loose } from './types';

export const MS = 1.7; // map scale: airfields sit further apart (1 in the first build, 1.4 before this)
export const WW = 3200 * MS, WH = 2400 * MS, TILT = 0.93; // world size; sin(68 deg): the camera's squash of the ground (0.766 was 50 deg; 1 would be straight down)
export const TYPES = ['fighter', 'bomber', 'scout', 'transport'];
export const TNAME: Loose = { fighter: 'AVCI', bomber: 'BOMBARDIMAN', scout: 'KEŞİF', transport: 'NAKLİYE' };
export const SIDE_NAME: Loose = { blue: 'DOST', red: 'DÜŞMAN' };
export const tp = (p: Loose, k: Loose) => tune[p.type + k];

export const POINT_DEFS = [
  { id: 'A1', name: 'KARTAL ÜSSÜ', kind: 'air', x: 520, y: 1960, ang: -0.3, owner: 'blue' },
  { id: 'R1', name: 'BATI RADAR', kind: 'radar', x: 980, y: 1640, ang: 0, owner: 'blue' },
  { id: 'A2', name: 'ORTA PİST', kind: 'air', x: 1560, y: 1180, ang: 0.25, owner: 'blue' },
  { id: 'A3', name: 'KUZEY PİST', kind: 'air', x: 1720, y: 440, ang: 0.08, owner: 'red' },
  { id: 'R2', name: 'DOĞU RADAR', kind: 'radar', x: 2400, y: 1300, ang: 0, owner: 'red' },
  { id: 'A4', name: 'KIZIL ÜS', kind: 'air', x: 2700, y: 520, ang: -0.2, owner: 'red' },
];
for (const d of POINT_DEFS) { d.x = Math.round(d.x * MS); d.y = Math.round(d.y * MS); }

// Mountains cast radar shadows on ground radar (radar sites and airfields); aircraft fly over them, so a
// scout sees past a ridge. Hills are only scenery. Both in the map's base units, scaled like the points.
const MOUNTAINS = [
  { x: 1300, y: 1500, r: 140 }, { x: 2050, y: 1250, r: 150 }, { x: 2250, y: 600, r: 160 }, { x: 800, y: 900, r: 150 },
  { x: 2800, y: 1650, r: 170 }, { x: 1500, y: 2050, r: 160 }, { x: 1200, y: 350, r: 140 }, { x: 2900, y: 1000, r: 120 }, { x: 2600, y: 300, r: 130 }, { x: 2850, y: 420, r: 140 }, { x: 3050, y: 650, r: 150 },
  { x: 1900, y: 2250, r: 150 }, { x: 2200, y: 2300, r: 160 }, { x: 2500, y: 2200, r: 150 }, { x: 500, y: 1100, r: 130 }, { x: 650, y: 700, r: 140 },
].map(m => ({ x: m.x * MS, y: m.y * MS, r: m.r * MS }));
const HILLS = [
  { x: 600, y: 1300, r: 90 }, { x: 1450, y: 800, r: 80 }, { x: 1900, y: 1650, r: 100 }, { x: 2500, y: 900, r: 85 },
  { x: 3000, y: 1350, r: 90 }, { x: 400, y: 600, r: 100 }, { x: 1000, y: 2200, r: 85 }, { x: 2300, y: 2000, r: 95 },
  { x: 1750, y: 300, r: 70 }, { x: 2650, y: 2150, r: 80 }, { x: 700, y: 1750, r: 70 }, { x: 1900, y: 1000, r: 65 },
].map(m => ({ x: m.x * MS, y: m.y * MS, r: m.r * MS }));
/** The ground: a height grid made once from the mountains, the hills, the river valley and the flat ground around the points. */
export const RIVER_X = (y: number): number => 1180 * MS + Math.sin(y / 330) * 110 + Math.sin(y / 140) * 30;
export const GRID = makeHeightGrid({
  w: WW, h: WH, cell: 8, seed: 11, riverX: RIVER_X,
  massifs: [...MOUNTAINS.map(m => ({ ...m, peak: 0.95 })), ...HILLS.map(m => ({ ...m, peak: 0.3 }))],
  flat: POINT_DEFS.map(p => ({ x: p.x, y: p.y, r: 190 * MS })),
});
export const heightFn = (x: number, y: number): number => sampleHeight(GRID, x, y);
/** How high each plane type flies above the plain: low flyers hide behind ridges, high ones see over them. */
export const flyHeight = (p: Loose): number => (p.alt > 0.3 ? tune[p.type + 'Height'] : 0.02);
