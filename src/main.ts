// The game: scenes, the fixed step and the drawing. Rules with no browser in them are in src/game/;
// the canvas, the keys, the sound and the values are in their own modules.
import { SEED, tune } from './config';
import { params, clock, install, seedFrom } from './hook';
import { W, H, FONT, PIXEL, canvas, ctx, clear, text } from './screen';
import { down, hit, pressed } from './input';
import { isMuted, setMuted, tone, startAudio } from './audio';
import { rng, setSeed, clamp, dist, angDiff, fmtTime, isSoftened, hitChance, nextLaunchSlot, raidGap } from './game/rules';
import { coastX, losBlocked, makeHeightGrid, sampleHeight } from './game/terrain';
import type { Loose } from './game/types';

const STEP = 1 / 60;
const TITLE = 'GÖK KOMUTA';
const CONTROLS = [
  'Sol tık / sürükle: uçak seç     Sağ tık: emir (zemin = git, düşman = saldır, dost havalimanı = in)',
  'WASD / oklar / ekran kenarı: kaydır     Tekerlek: yakınlaştır     Mini harita: tıkla',
  '1 Avcı   2 Bombardıman   3 Keşif   4 Nakliye   Q Hepsi   R Üsse dön   Boşluk: kamerayı seçime götür   P: duraklat   M: ses',
];
const CHEAP = params.get('render') === 'cheap';
const events: Loose[] = [];

// ---- The game: constants and helpers ------------------------------------------------------
const MS = 1.7; // map scale: airfields sit further apart (1 in the first build, 1.4 before this)
const WW = 3200 * MS, WH = 2400 * MS, TILT = 0.93; // world size; sin(68 deg): the camera's squash of the ground (0.766 was 50 deg; 1 would be straight down)
const COL = { blue: '#37c9e6', blueD: '#12566f', red: '#ef4b4b', redD: '#6b1517', neu: '#aab0b9', neuD: '#4a4f58' };
const TYPES = ['fighter', 'bomber', 'scout', 'transport'];
const TNAME: Loose = { fighter: 'AVCI', bomber: 'BOMBARDIMAN', scout: 'KEŞİF', transport: 'NAKLİYE' };
const SIDE_NAME: Loose = { blue: 'DOST', red: 'DÜŞMAN' };
const sideCol = (s: Loose, dark?: Loose) => s === 'blue' ? (dark ? COL.blueD : COL.blue) : s === 'red' ? (dark ? COL.redD : COL.red) : (dark ? COL.neuD : COL.neu);
const tp = (p: Loose, k: Loose) => tune[p.type + k];

const POINT_DEFS = [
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
const RIVER_X = (y: number): number => 1180 * MS + Math.sin(y / 330) * 110 + Math.sin(y / 140) * 30;
const GRID = makeHeightGrid({
  w: WW, h: WH, cell: 8, seed: 11, riverX: RIVER_X,
  massifs: [...MOUNTAINS.map(m => ({ ...m, peak: 0.95 })), ...HILLS.map(m => ({ ...m, peak: 0.3 }))],
  flat: POINT_DEFS.map(p => ({ x: p.x, y: p.y, r: 190 * MS })),
});
const heightFn = (x: number, y: number): number => sampleHeight(GRID, x, y);
/** How high each plane type flies above the plain: low flyers hide behind ridges, high ones see over them. */
const flyHeight = (p: Loose): number => (p.alt > 0.3 ? tune[p.type + 'Height'] : 0.02);

// ---- Silhouettes (nose to +x; half outlines mirrored) ---------------------------------------
const HALF: Loose = {
  fighter: [[17, 0], [6, 2.2], [-1, 12.5], [-5, 12.5], [-3, 3], [-9, 2.6], [-12.5, 6.5], [-14.5, 6.5], [-13, 0]],
  bomber: [[22, 0], [17, 3.5], [6, 4.5], [5, 20], [0, 20], [-2, 5.5], [-14, 4.5], [-18, 10], [-21, 10], [-21, 0]],
  scout: [[27, 0], [12, 1.7], [3, 2.2], [2.5, 17], [-1, 17], [-3, 2.4], [-20, 1.8], [-23, 5.5], [-25, 5.5], [-25, 0]],
  transport: [[19, 0], [14, 6], [-4, 7], [-4, 16], [-9, 16], [-11, 7], [-18, 6.5], [-21, 12], [-23, 12], [-23, 0]],
};
const PATHS: Loose = {};
for (const k of TYPES) {
  const h = HALF[k], p = new Path2D();
  p.moveTo(h[0][0], h[0][1]);
  for (let i = 1; i < h.length; i++) p.lineTo(h[i][0], h[i][1]);
  for (let i = h.length - 1; i >= 0; i--) p.lineTo(h[i][0], -h[i][1]);
  p.closePath(); PATHS[k] = p;
}
function drawPlane(type: Loose, side: Loose, px: Loose, py: Loose, h: Loose, sc: Loose, alpha = 1, shadow = false) {
  ctx.save(); ctx.globalAlpha = alpha; ctx.translate(px, py); ctx.scale(1, TILT); ctx.rotate(h); ctx.scale(sc, sc);
  if (shadow) { ctx.fillStyle = 'rgba(0,0,0,0.3)'; ctx.fill(PATHS[type]); ctx.restore(); return; }
  ctx.fillStyle = sideCol(side); ctx.fill(PATHS[type]);
  ctx.lineWidth = 1.3 / sc * 1.2; ctx.strokeStyle = sideCol(side, true); ctx.stroke(PATHS[type]);
  ctx.fillStyle = sideCol(side, true);
  if (type === 'bomber') { for (const y of [-14, -8, 8, 14]) ctx.fillRect(1, y - 1.7, 8, 3.4); ctx.fillRect(-20, -1, 6, 2); }
  if (type === 'fighter') { ctx.fillRect(-14, -3.2, 3, 2); ctx.fillRect(-14, 1.2, 3, 2); }
  if (type === 'scout') { ctx.beginPath(); ctx.moveTo(-2, 0); ctx.lineTo(-12, -2.4); ctx.lineTo(-12, 2.4); ctx.closePath(); ctx.fill(); }
  if (type === 'transport') { ctx.fillRect(-12, -3.6, 9, 7.2); ctx.fillRect(-4, -14, 2.4, 5); ctx.fillRect(-4, 9, 2.4, 5); }
  ctx.fillStyle = type === 'scout' ? '#f4f0c8' : '#d7f3ff';
  ctx.beginPath(); ctx.moveTo(type === 'bomber' ? 15 : 10, 0); ctx.lineTo(type === 'bomber' ? 9 : 4, -2); ctx.lineTo(type === 'bomber' ? 7 : 2, 0); ctx.lineTo(type === 'bomber' ? 9 : 4, 2); ctx.closePath(); ctx.fill();
  ctx.restore();
}

// ---- Camera -------------------------------------------------------------------------------
let cam: Loose;
const sxOf = (wx: Loose) => (wx - cam.x) * cam.z + W / 2;
const syOf = (wy: Loose) => (wy - cam.y) * cam.z * TILT + H / 2;
const toWorld = (px: Loose, py: Loose) => ({ x: (px - W / 2) / cam.z + cam.x, y: (py - H / 2) / (cam.z * TILT) + cam.y });
function clampCam() {
  const hw = W / 2 / cam.z, hh = H / 2 / (cam.z * TILT);
  cam.x = WW <= hw * 2 ? WW / 2 : clamp(cam.x, hw, WW - hw);
  cam.y = WH <= hh * 2 ? WH / 2 : clamp(cam.y, hh, WH - hh);
}
const iconSc = () => tune.iconScale * (0.55 + cam.z * 0.8);
const liftPx = (p: Loose) => p.alt * (8 + 26 * tune[p.type + 'Height']) * (0.6 + cam.z * 0.6);

// ---- Terrain texture (drawn once, world space; the projection is affine so it is one drawImage) -
let terr: Loose = null;
function buildTerrain() {
  const TS = 0.5, c = document.createElement('canvas'); c.width = WW * TS; c.height = WH * TS;
  const g = c.getContext('2d') as CanvasRenderingContext2D; g.scale(TS, TS);
  let s = 77; const r = () => { s = (s + 0x6D2B79F5) | 0; let t = Math.imul(s ^ (s >>> 15), s | 1); t ^= t + Math.imul(t ^ (t >>> 7), t | 61); return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
  g.fillStyle = '#6e8c4a'; g.fillRect(0, 0, WW, WH);
  const pal = ['#8aa65a', '#a3b86a', '#6f8f4a', '#b9a368', '#8b7a4e', '#c3b27a', '#74914d', '#9aa860', '#7d6b45', '#b0b56e'];
  const cw = 190, ch = 160;
  for (let gy = -1; gy < WH / ch + 1; gy++) for (let gx = -1; gx < WW / cw + 1; gx++) {
    const j = () => (r() - 0.5) * 55, x0 = gx * cw, y0 = gy * ch, ins = 4;
    const q = [[x0 + j() + ins, y0 + j() + ins], [x0 + cw + j() - ins, y0 + j() + ins], [x0 + cw + j() - ins, y0 + ch + j() - ins], [x0 + j() + ins, y0 + ch + j() - ins]];
    g.fillStyle = pal[Math.floor(r() * pal.length)];
    g.beginPath(); g.moveTo(q[0][0], q[0][1]); for (let i = 1; i < 4; i++) g.lineTo(q[i][0], q[i][1]); g.closePath(); g.fill();
    g.strokeStyle = 'rgba(40,30,10,0.13)'; g.lineWidth = 2;
    const n = 7, horiz = r() < 0.5;
    for (let i = 1; i < n; i++) {
      const t = i / n; g.beginPath();
      if (horiz) { g.moveTo(q[0][0] + (q[3][0] - q[0][0]) * t, q[0][1] + (q[3][1] - q[0][1]) * t); g.lineTo(q[1][0] + (q[2][0] - q[1][0]) * t, q[1][1] + (q[2][1] - q[1][1]) * t); }
      else { g.moveTo(q[0][0] + (q[1][0] - q[0][0]) * t, q[0][1] + (q[1][1] - q[0][1]) * t); g.lineTo(q[3][0] + (q[2][0] - q[3][0]) * t, q[3][1] + (q[2][1] - q[3][1]) * t); }
      g.stroke();
    }
  }
  for (let k = 0; k < 16; k++) { // forests
    const fx = r() * WW, fy = r() * WH;
    for (let i = 0; i < 34; i++) {
      const a = r() * 6.28, d = r() * 150, rr = 14 + r() * 16;
      g.fillStyle = r() < 0.5 ? '#3f6b3a' : '#2f5a33'; g.beginPath(); g.ellipse(fx + Math.cos(a) * d, fy + Math.sin(a) * d * 0.8, rr, rr * 0.85, 0, 0, 6.28); g.fill();
    }
  }
  const road = (a: Loose, b: Loose, bend: Loose) => {
    const mx = (a.x + b.x) / 2 + bend, my = (a.y + b.y) / 2 - bend * 0.6;
    for (const [w, col] of [[13, '#6f6141'], [7, '#d9ca9f']] as [number, string][]) { g.strokeStyle = col; g.lineWidth = w; g.lineCap = 'round'; g.beginPath(); g.moveTo(a.x, a.y); g.quadraticCurveTo(mx, my, b.x, b.y); g.stroke(); }
  };
  const P = Object.fromEntries(POINT_DEFS.map(p => [p.id, p]));
  road(P.A1, P.R1, 40); road(P.R1, P.A2, -80); road(P.A2, P.A3, 90); road(P.A2, P.R2, -60); road(P.R2, P.A4, 70); road(P.A3, P.A4, -50);
  // river
  const rv: Loose = []; for (let y = -60; y <= WH + 60; y += 120) rv.push([RIVER_X(y), y]);
  const rpath = () => { g.beginPath(); g.moveTo(rv[0][0], rv[0][1]); for (let i = 1; i < rv.length - 1; i++) g.quadraticCurveTo(rv[i][0], rv[i][1], (rv[i][0] + rv[i + 1][0]) / 2, (rv[i][1] + rv[i + 1][1]) / 2); };
  g.lineCap = 'round'; g.lineJoin = 'round';
  g.strokeStyle = '#cbbf8e'; g.lineWidth = 70; rpath(); g.stroke();
  g.strokeStyle = '#5b8fae'; g.lineWidth = 48; rpath(); g.stroke();
  g.strokeStyle = '#7fb0c8'; g.lineWidth = 20; rpath(); g.stroke();
  // villages
  for (const [vx, vy] of [[700, 700], [1950, 1850], [2250, 700], [900, 1200], [2900, 1650], [1400, 2100], [300, 1300], [2050, 1100], [1450, 700], [3400, 2400], [3700, 900], [2600, 2800], [1100, 2900], [3300, 1500]].map(([a, b]) => [a * (a > 3000 || b > 2400 ? 1 : MS), b * (a > 3000 || b > 2400 ? 1 : MS)])) {
    for (let i = 0; i < 12; i++) {
      const hx = vx + (r() - 0.5) * 150, hy = vy + (r() - 0.5) * 100, w = 16 + r() * 10, d = 12 + r() * 8;
      g.fillStyle = 'rgba(0,0,0,0.25)'; g.fillRect(hx + 4, hy + 3, w, d);
      g.fillStyle = '#d9cdb8'; g.fillRect(hx, hy, w, d);
      g.fillStyle = r() < 0.6 ? '#a9503c' : '#7a5a46'; g.beginPath(); g.moveTo(hx - 2, hy + d * 0.5); g.lineTo(hx + w / 2, hy - 5); g.lineTo(hx + w + 2, hy + d * 0.5); g.closePath(); g.fill();
    }
  }
  // The ground from the height grid, drawn last so it lies over the fields: the sea and a sandy shore, forest on the
  // low slopes, bare rock higher up, snow on the peaks, hill-shading (light from the upper left) and fine red contour lines.
  const CELL = GRID.cell, gw = GRID.gw, gh = GRID.gh, hmap = GRID.data;
  const small = document.createElement('canvas'); small.width = gw; small.height = gh;
  const sg = small.getContext('2d') as CanvasRenderingContext2D, img = sg.createImageData(gw, gh), px = img.data;
  const LX = -0.5, LY = -0.6, LZ = 0.62, LN = Math.hypot(LX, LY, LZ), flat = LZ / LN, Z = 210;
  const smooth = (v: number, e0: number, e1: number) => { const t = clamp((v - e0) / (e1 - e0), 0, 1); return t * t * (3 - 2 * t); };
  const at = (x: number, y: number) => hmap[clamp(y, 0, gh - 1) * gw + clamp(x, 0, gw - 1)];
  const mix = (c: number[], t: number, to: number[]) => [c[0] + (to[0] - c[0]) * t, c[1] + (to[1] - c[1]) * t, c[2] + (to[2] - c[2]) * t];
  for (let y = 0; y < gh; y++) for (let x = 0; x < gw; x++) {
    const o = (y * gw + x) * 4, wx = (x + 0.5) * CELL, wy = (y + 0.5) * CELL, shore = wx - coastX(wy, WW);
    if (shore < 0) { // the sea: deeper blue the further from the coast, a pale edge at the beach
      const depth = clamp(-shore / 240, 0, 1), c = mix([54, 128, 150], depth, [12, 36, 52]);
      const wave = 0.5 + 0.5 * Math.sin(wx / 70 + wy / 45 + depth * 6), k = depth > 0.04 ? 1 : 0.8;
      px[o] = c[0] + wave * 8; px[o + 1] = c[1] + wave * 10; px[o + 2] = c[2] + wave * 12; px[o + 3] = Math.round(255 * k);
      continue;
    }
    const h = hmap[y * gw + x];
    let r8 = 0, g8 = 0, b8 = 0, al = 0;
    if (shore < 70) { const k = 1 - shore / 70; r8 = 214; g8 = 200; b8 = 156; al = 0.85 * k; } // the beach
    const forest = smooth(h, 0.035, 0.18) * (1 - smooth(h, 0.36, 0.55)) * 0.7, rock = smooth(h, 0.4, 0.75) * 0.7, snow = smooth(h, 0.74, 0.95) * 0.92;
    const layer = (cr: number, cg: number, cb: number, k: number) => { if (k <= 0) return; const t = k / (al + k); r8 = r8 * (1 - t) + cr * t; g8 = g8 * (1 - t) + cg * t; b8 = b8 * (1 - t) + cb * t; al = Math.max(al, k); };
    layer(38, 82, 52, forest); layer(132, 124, 108, rock); layer(236, 243, 250, snow);
    if (h > 0.003) {
      const hx = (at(x + 1, y) - at(x - 1, y)) / (2 * CELL), hy = (at(x, y + 1) - at(x, y - 1)) / (2 * CELL);
      const nl = Math.hypot(hx * Z, hy * Z, 1), d = (-hx * Z * LX / nl + -hy * Z * LY / nl + LZ / nl) / LN - flat;
      if (d < 0) { const k = Math.min(0.5, -d * 1.8); r8 *= 1 - k; g8 *= 1 - k; b8 *= 1 - k; al = Math.max(al, k); }
      else { const k = Math.min(0.45, d * 2.2); r8 += (255 - r8) * k; g8 += (255 - g8) * k; b8 += (255 - b8) * k; al = Math.max(al, k * 0.9); }
      const lv = Math.floor(h * 8);
      if (lv > 0 && (Math.floor(at(x + 1, y) * 8) !== lv || Math.floor(at(x, y + 1) * 8) !== lv)) { r8 = r8 * 0.55 + 150 * 0.45; g8 = g8 * 0.55 + 70 * 0.45; b8 = b8 * 0.55 + 58 * 0.45; al = Math.max(al, 0.32); }
    }
    px[o] = r8; px[o + 1] = g8; px[o + 2] = b8; px[o + 3] = Math.round(al * 255);
  }
  sg.putImageData(img, 0, 0);
  g.imageSmoothingEnabled = true; g.drawImage(small, 0, 0, WW, WH);
  terr = c;
}

// ---- Game state -----------------------------------------------------------------------------
let scene: Loose, state: Loose;
const mouse: Loose = { x: 0, y: 0, in: false, moved: false, drag: null };
let ui: Loose = { cards: [], buttons: [] };
const MM = { x: W - 250, y: 10, w: 240, h: 180 };

function makePoint(d: Loose) {
  const poly = [], R = d.kind === 'air' ? 250 : 150, n = 11;
  for (let i = 0; i < n; i++) {
    const a = i / n * Math.PI * 2, el = d.kind === 'air' ? 1 + 0.45 * Math.abs(Math.cos(a - d.ang)) : 1;
    const rr = R * el * (0.88 + 0.2 * ((Math.sin(i * 12.9 + d.x) + 1) / 2));
    poly.push([d.x + Math.cos(a) * rr, d.y + Math.sin(a) * rr * 0.8]);
  }
  const maxhp = d.kind === 'air' ? tune.airfieldHp : tune.radarHp;
  return { ...d, poly, maxhp, hp: maxhp, destroyed: false, cap: 0, bombedT: 99, seen: d.owner === 'blue', known: d.owner, vis: d.owner === 'blue' };
}
function slotPos(pt: Loose, i: Loose) {
  const lx = -150 + (i % 6) * 60, ly = 72 + Math.floor(i / 6) * 46, c = Math.cos(pt.ang), s = Math.sin(pt.ang);
  return { x: pt.x + lx * c - ly * s, y: pt.y + lx * s + ly * c };
}
function reset() {
  setSeed(seedFrom(SEED));
  const pts = POINT_DEFS.map(makePoint);
  const planes = []; let id = 1;
  for (const side of ['blue', 'red']) {
    const home = pts.find(p => p.id === (side === 'blue' ? 'A1' : 'A4')); let slot = 0;
    const counts: Loose = { fighter: tune.fleetFighters, bomber: tune.fleetBombers, scout: tune.fleetScouts, transport: side === 'blue' ? tune.fleetTransports : 0 };
    for (const type of TYPES) for (let i = 0; i < counts[type]; i++) {
      const sp = slotPos(home, slot);
      const p: Loose = { id: id++, side, type, x: sp.x, y: sp.y, h: home.ang, v: 0, alt: 0, mode: 'parked', pt: home, slot: slot++, ammo: 0, hp: 0, cd: 0, bcd: 0, tx: 0, ty: 0, target: null, tpt: null, arrived: false, lostT: 0, rearm: 0, dead: false, vis: side === 'blue', raid: false, station: 0, idx: 0, noBase: false, num: 0, troops: true, wait: 0, pending: null };
      p.hp = tp(p, 'Hp'); p.ammo = type === 'bomber' ? tune.bomberAmmo : 0; p.msl = type === 'fighter' ? tune.missilesPerPlane : 0;
      planes.push(p);
    }
  }
  let nb: Loose = { fighter: 0, bomber: 0, scout: 0, transport: 0 };
  for (const p of planes) if (p.side === 'blue') p.num = ++nb[p.type];
  cam = { x: 800 * MS, y: 1750 * MS, z: tune.zoomStart }; clampCam();
  state = {
    t: 0, score: 0, gained: '', cam, pts, planes, missiles: [], fx: [], sel: new Set(), srcs: [],
    raid: { n: 0, nextAt: tune.raidFirst, warned: false, target: null }, ping: null, alert: null,
    lost: 0, kills: 0, captured: 0, destroyed: 0, flags: { ordered: false, a2seen: false, captured: false, raidSeen: false },
    ended: false, scoutT: 0,
  };
  if (!terr) buildTerrain();
}
const alive = (side: Loose) => state.planes.filter((p: Loose) => !p.dead && p.side === side);
function say(msg: Loose, t = 5, col = '#ffe27a') { state.alert = { text: msg, t, col }; }

// ---- Visibility ---------------------------------------------------------------------------
function computeVision() {
  const S = state, srcs: Loose = [];
  for (const pt of S.pts) if (pt.owner === 'blue' && pt.hp > 0) srcs.push({ x: pt.x, y: pt.y, r: pt.kind === 'air' ? tune.radarRangeAirfield : tune.radarRangeSite, ring: true, h: 0.05 });
  for (const p of S.planes) if (!p.dead && p.side === 'blue' && p.alt > 0.5) srcs.push({ x: p.x, y: p.y, r: p.type === 'scout' ? tune.radarRangeScout : tune.sightRange, ring: p.type === 'scout', h: flyHeight(p) });
  S.srcs = srcs;
  const see = (x: Loose, y: Loose, h: number) => { for (const s of srcs) if ((x - s.x) ** 2 + (y - s.y) ** 2 <= s.r * s.r && !losBlocked(s.x, s.y, s.h, x, y, h, heightFn)) return true; return false; };
  for (const p of S.planes) if (p.side === 'red') p.vis = !p.dead && see(p.x, p.y, flyHeight(p));
  for (const pt of S.pts) {
    pt.vis = pt.owner === 'blue' || see(pt.x, pt.y, 0.03);
    if (pt.vis) { pt.seen = true; pt.known = pt.destroyed ? 'ruin' : pt.owner; }
  }
  if (!S.flags.a2seen && S.pts.find((p: Loose) => p.id === 'A3').seen) S.flags.a2seen = true;
}

// ---- Orders -------------------------------------------------------------------------------
function nearestAirfield(side: Loose, x: Loose, y: Loose) {
  let best = null, bd = 1e9;
  for (const pt of state.pts) if (pt.kind === 'air' && pt.owner === side && pt.hp > 0) { const d = Math.hypot(pt.x - x, pt.y - y); if (d < bd) { bd = d; best = pt; } }
  return best;
}
function takeoff(p: Loose) { if (p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') { p.pt = null; p.pending = null; p.v = 40; p.mode = 'move'; p.tx = p.x; p.ty = p.y; } }
// Planes on the ground leave one at a time: each airfield hands out take-off slots tune.takeoffInterval apart.
function launchOrder(p: Loose, fn: Loose) {
  if (p.mode === 'queued') { p.pending = fn; return; }
  if ((p.mode === 'parked' || p.mode === 'rearm') && p.pt) {
    const pt = p.pt, S = state;
    const slot = nextLaunchSlot(pt.launchT || 0, S.t, tune.takeoffInterval);
    const w = slot.wait; pt.launchT = slot.next;
    if (w > 0.05) { p.mode = 'queued'; p.wait = w; p.pending = fn; return; }
  }
  fn();
}
const isWeak = (pt: Loose): boolean => isSoftened(pt.owner, pt.hp, pt.maxhp, tune.weakFrac);
const blueHasTransport = () => state.planes.some((p: Loose) => !p.dead && p.side === 'blue' && p.type === 'transport');
function orderMove(p: Loose, x: Loose, y: Loose, n = 0) {
  p.raid = false;
  const a = n * 2.4, r = n === 0 ? 0 : 34 + 14 * Math.sqrt(n);
  const tx = clamp(x + Math.cos(a) * r, 30, WW - 30), ty = clamp(y + Math.sin(a) * r, 30, WH - 30);
  launchOrder(p, () => { takeoff(p); p.mode = 'move'; p.arrived = false; p.target = null; p.tpt = null; p.tx = tx; p.ty = ty; });
}
function orderRtb(p: Loose, pt?: Loose) {
  pt = pt || nearestAirfield(p.side, p.x, p.y);
  if (!pt) { p.noBase = true; p.mode = 'move'; p.tx = p.x; p.ty = p.y; p.arrived = false; return; }
  p.raid = false;
  launchOrder(p, () => { takeoff(p); p.noBase = false; p.mode = 'rtb'; p.pt = pt; p.target = null; p.tpt = null; });
}
function orderAttackAir(p: Loose, e: Loose) { launchOrder(p, () => { takeoff(p); p.mode = 'attackAir'; p.target = e; p.lostT = 0; p.tpt = null; }); }
function orderBomb(p: Loose, pt: Loose) { launchOrder(p, () => { takeoff(p); p.mode = 'bomb'; p.tpt = pt; p.target = null; }); }
function orderDrop(p: Loose, pt: Loose) { launchOrder(p, () => { takeoff(p); p.mode = 'drop'; p.tpt = pt; p.target = null; p.arrived = false; }); }
function evacuate(pt: Loose) {
  for (const p of state.planes) {
    if (p.dead) continue;
    if ((p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') && p.pt === pt) { p.mode = 'move'; p.pending = null; p.pt = null; p.v = 40; p.tx = p.x; p.ty = p.y; p.arrived = false; }
    if (p.mode === 'rtb' && p.pt === pt) orderRtb(p);
  }
}
function captureByDrop(p: Loose, pt: Loose) {
  pt.owner = 'blue'; pt.cap = 0; pt.hp = Math.max(pt.hp, pt.maxhp * 0.6); pt.known = 'blue'; pt.seen = true; pt.vis = true; pt.bombedT = 0; pt.weakSaid = false;
  state.captured++; state.flags.captured = true; p.troops = false;
  say(`${pt.name} ele geçirildi: birlikler indi${pt.kind === 'radar' ? ', radar senin' : ', havalimanı senin'}!`, 5, '#9dffb0'); tone(520, 0.4, 'triangle', 0.25, 400);
  evacuate(pt); orderRtb(p);
}
function selectedPlanes() { return state.planes.filter((p: Loose) => !p.dead && p.side === 'blue' && state.sel.has(p.id)); }
function issueCommand(px: Loose, py: Loose) {
  const S = state, sel = selectedPlanes();
  if (!sel.length) return;
  if (sel.some((p: Loose) => p.mode === 'rearm')) { /* rearming planes ignore orders */ }
  const ord = sel.filter((p: Loose) => p.mode !== 'rearm');
  if (!ord.length) { say('İkmal sürüyor: uçak hazır olunca emir ver.', 3); return; }
  let w;
  if (px >= MM.x && px <= MM.x + MM.w && py >= MM.y && py <= MM.y + MM.h) w = { x: (px - MM.x) / MM.w * WW, y: (py - MM.y) / MM.h * WH };
  else w = toWorld(px, py);
  // enemy plane under the cursor
  if (!(px >= MM.x && py <= MM.y + MM.h)) {
    let best = null, bd = 26;
    for (const e of S.planes) if (!e.dead && e.side === 'red' && e.vis && e.alt > 0.3) { const d = Math.hypot(sxOf(e.x) - px, syOf(e.y) - liftPx(e) - py); if (d < bd) { bd = d; best = e; } }
    if (best) {
      let n = 0;
      for (const p of ord) { if (p.type === 'fighter' && p.msl > 0) orderAttackAir(p, best); else orderMove(p, best.x, best.y, n++); }
      S.flags.ordered = true; tone(520, 0.08, 'square', 0.15); return;
    }
  }
  let pt = null, bd = 1e9;
  for (const q of S.pts) { const d = Math.hypot(q.x - w.x, q.y - w.y); if (d < (q.kind === 'air' ? 200 : 120) && d < bd) { bd = d; pt = q; } }
  let n = 0;
  for (const p of ord) {
    if (pt && pt.owner === 'blue' && pt.kind === 'air' && pt.hp > 0) orderRtb(p, pt);
    else if (pt && pt.owner === 'red' && pt.hp > 0 && p.type === 'bomber' && pt.seen) orderBomb(p, pt);
    else if (pt && pt.owner === 'red' && pt.hp > 0 && p.type === 'transport' && pt.seen) { if (p.troops) orderDrop(p, pt); else say('Nakliyede birlik yok: önce havalimanına inip birlik al.', 3); }
    else if (pt && pt.hp > 0) orderMove(p, pt.x, pt.y, n++);
    else orderMove(p, w.x, w.y, n++);
  }
  S.flags.ordered = true; tone(420, 0.06, 'square', 0.12);
}

// ---- Combat helpers ---------------------------------------------------------------------------
function boom(x: Loose, y: Loose, size = 1, kind = 'boom') { state.fx.push({ x, y, t: 0, life: kind === 'smoke' ? 1.6 : 0.7, size, kind }); }
function hurt(p: Loose, d: Loose) {
  if (p.dead) return; p.hp -= d;
  if (p.hp <= 0) {
    p.dead = true; boom(p.x, p.y, 1.4); boom(p.x, p.y, 1, 'smoke'); state.sel.delete(p.id);
    if (p.side === 'blue') { state.lost++; tone(110, 0.5, 'sawtooth', 0.25, -60); if (p.num) say(`${TNAME[p.type]} ${p.num} düştü!`, 3, '#ff8a8a'); }
    else { state.kills++; tone(200, 0.3, 'square', 0.18, -120); }
    events.push({ type: 'down', side: p.side });
  }
}
// A plane inside the range of its own side's radar site locks missiles better (+tune.radarLockBonus hit chance).
function radarSupport(p: Loose) { return state.pts.some((q: Loose) => q.owner === p.side && q.kind === 'radar' && q.hp > 0 && Math.hypot(q.x - p.x, q.y - p.y) < tune.radarRangeSite); }
function fireMissile(p: Loose, e: Loose) {
  p.msl--; p.cd = tune.fireCooldown;
  state.missiles.push({ x: p.x, y: p.y, h: p.h, tgt: e, side: p.side, life: tune.missileLife, hit: rng() < hitChance(tune.missileHitChance, tune.radarLockBonus, radarSupport(p)), from: p.type });
  tone(900, 0.1, 'sawtooth', 0.08, -500);
}
function pickAutoTarget(p: Loose) {
  let best = null, bd = tune.fireRange;
  for (const e of state.planes) {
    if (e.dead || e.side === p.side || e.alt < 0.5) continue;
    if (p.side === 'blue' && !e.vis) continue;
    const d = dist(p, e); if (d >= bd) continue;
    if (Math.abs(angDiff(p.h, Math.atan2(e.y - p.y, e.x - p.x))) > tune.fireArc) continue;
    bd = d; best = e;
  }
  return best;
}
function dropBomb(p: Loose, pt: Loose) {
  p.ammo--; p.bcd = tune.bombCooldown;
  boom(pt.x + (rng() - 0.5) * 70, pt.y + (rng() - 0.5) * 50, 1.1);
  tone(90, 0.4, 'square', 0.25, -40);
  pt.hp -= tune.bombDmg; pt.bombedT = 0;
  if (pt.owner === 'red' && p.side === 'blue' && blueHasTransport()) { // bombs soften a point; troops take it
    const floor = pt.maxhp * tune.weakFrac;
    if (pt.hp <= floor) { pt.hp = floor; if (!pt.weakSaid) { pt.weakSaid = true; say(`${pt.name} ZAYIFLADI: nakliye birlik indirebilir!`, 5, '#ffe27a'); } }
  }
  if (pt.hp <= 0) destroyPoint(pt);
}
function destroyPoint(pt: Loose) {
  const wasRed = pt.owner === 'red';
  pt.hp = 0; pt.destroyed = true; pt.owner = null; pt.cap = 0; pt.known = 'ruin'; pt.seen = true;
  for (let i = 0; i < 4; i++) boom(pt.x + (rng() - 0.5) * 120, pt.y + (rng() - 0.5) * 80, 1.6);
  if (wasRed) state.destroyed++;
  say(`${pt.name} yok edildi!`, 5, wasRed ? '#9dffb0' : '#ff8a8a');
  evacuate(pt);
}

// ---- Plane update ----------------------------------------------------------------------------
function steer(p: Loose, ax: Loose, ay: Loose, dt: Loose) {
  const want = Math.atan2(ay - p.y, ax - p.x), d = angDiff(p.h, want), tr = tp(p, 'Turn') * dt;
  p.h += clamp(d, -tr, tr);
  p.v += (tp(p, 'Speed') - p.v) * Math.min(1, dt * 1.2);
  p.x += Math.cos(p.h) * p.v * dt; p.y += Math.sin(p.h) * p.v * dt;
  p.x = clamp(p.x, 10, WW - 10); p.y = clamp(p.y, 10, WH - 10);
}
function updatePlane(p: Loose, dt: Loose) {
  const S = state;
  p.cd -= dt; p.bcd -= dt;
  if (p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') {
    p.alt = Math.max(0, p.alt - dt * 0.9); p.v = 0;
    if (p.mode === 'queued') {
      p.hp = Math.min(tp(p, 'Hp'), p.hp + tune.healRate * dt); p.wait -= dt;
      if (p.wait <= 0) { const f = p.pending; p.pending = null; p.mode = 'parked'; if (f) f(); }
      return;
    }
    if (p.mode === 'rearm') {
      p.hp = Math.min(tp(p, 'Hp'), p.hp + tune.healRate * dt); p.rearm -= dt;
      if (p.rearm <= 0) { p.ammo = p.type === 'bomber' ? tune.bomberAmmo : 0; p.msl = p.type === 'fighter' ? tune.missilesPerPlane : 0; p.hp = Math.min(tp(p, 'Hp'), p.hp + 1); if (p.type === 'transport') p.troops = true; p.mode = 'parked'; if (p.side === 'blue') tone(700, 0.12, 'sine', 0.15); }
    } else p.hp = Math.min(tp(p, 'Hp'), p.hp + tune.healRate * dt);
    return;
  }
  p.alt = Math.min(1, p.alt + dt * 0.8);
  if (p.noBase) { p.noBaseT = (p.noBaseT || 0) - dt; if (p.noBaseT <= 0) { p.noBaseT = 1; const b = nearestAirfield(p.side, p.x, p.y); if (b) orderRtb(p, b); } }
  if (((p.type === 'fighter' && p.msl <= 0) || (p.type === 'bomber' && p.ammo <= 0)) && p.mode !== 'rtb' && !p.noBase) { orderRtb(p); if (p.side === 'blue' && p.mode === 'rtb') say(`${TNAME[p.type]} ${p.num}: cephane bitti, üsse dönüyor.`, 3, '#ffe27a'); }
  let ax = p.x + Math.cos(p.h) * 100, ay = p.y + Math.sin(p.h) * 100;
  if (p.mode === 'move') {
    const d = Math.hypot(p.tx - p.x, p.ty - p.y), R = 70;
    if (d < R * 1.5) p.arrived = true;
    if (p.arrived && d < R * 3) { const a = Math.atan2(p.y - p.ty, p.x - p.tx) + 0.7; ax = p.tx + Math.cos(a) * R; ay = p.ty + Math.sin(a) * R; }
    else { p.arrived = d < R * 1.5; ax = p.tx; ay = p.ty; }
    if (p.raid && p.arrived) { p.station -= dt; if (p.station <= 0) orderRtb(p); }
  } else if (p.mode === 'attackAir') {
    const e = p.target;
    if (!e || e.dead || (p.side === 'blue' && !e.vis)) {
      p.lostT += dt;
      if (!e || e.dead || p.lostT > 4) { p.target = null; if (p.side === 'red') afterKill(p); else orderMoveHere(p); }
    } else p.lostT = 0;
    if (p.target) { ax = p.target.x; ay = p.target.y; }
  } else if (p.mode === 'bomb') {
    const pt = p.tpt;
    if (!pt || pt.hp <= 0 || pt.owner === p.side || (p.side === 'red' && pt.owner !== 'blue') || (p.side === 'blue' && isWeak(pt) && blueHasTransport())) {
      if (p.side === 'red') { const t = chooseRaidTarget(); if (t) p.tpt = t; else orderRtb(p); } else orderMoveHere(p);
    } else {
      ax = pt.x; ay = pt.y;
      if (p.ammo > 0 && p.bcd <= 0 && Math.hypot(pt.x - p.x, pt.y - p.y) < tune.bombDropRange) dropBomb(p, pt);
    }
  } else if (p.mode === 'drop') {
    const pt = p.tpt;
    if (!p.troops) orderRtb(p);
    else if (!pt || pt.hp <= 0 || pt.owner !== 'red') orderMoveHere(p);
    else {
      const d = Math.hypot(pt.x - p.x, pt.y - p.y), so = tune.aaRange + 90;
      if (isWeak(pt)) { ax = pt.x; ay = pt.y; if (d < tune.dropRange) { captureByDrop(p, pt); return; } }
      else if (d > so) { ax = pt.x; ay = pt.y; }
      else { const a = Math.atan2(p.y - pt.y, p.x - pt.x) + 0.6; ax = pt.x + Math.cos(a) * so; ay = pt.y + Math.sin(a) * so; }
    }
  } else if (p.mode === 'rtb') {
    const pt = p.pt;
    if (!pt || pt.hp <= 0 || pt.owner !== p.side) orderRtb(p);
    else {
      ax = pt.x; ay = pt.y;
      if (Math.hypot(pt.x - p.x, pt.y - p.y) < 55) { // land: take a free parking slot
        const used = new Set(S.planes.filter((q: Loose) => !q.dead && q !== p && q.pt === pt && (q.mode === 'parked' || q.mode === 'rearm' || q.mode === 'queued')).map((q: Loose) => q.slot));
        let sl = 0; while (used.has(sl)) sl++;
        const sp = slotPos(pt, sl); p.x = sp.x; p.y = sp.y; p.h = pt.ang; p.slot = sl; p.mode = 'rearm'; p.rearm = tune.rearmTime; p.v = 0; p.arrived = false;
        if (p.side === 'blue') tone(330, 0.15, 'sine', 0.15);
        return;
      }
    }
  }
  steer(p, ax, ay, dt);
  // forward cannon on every plane: short-range strafing, unlimited rounds
  const gdps = ({ fighter: tune.gunDpsFighter, bomber: tune.gunDpsBomber, scout: tune.gunDpsScout, transport: tune.gunDpsTransport } as Loose)[p.type];
  for (const e of S.planes) {
    if (e.dead || e.side === p.side || e.alt < 0.5 || (p.side === 'blue' && !e.vis)) continue;
    if (dist(p, e) < tune.gunRange && Math.abs(angDiff(p.h, Math.atan2(e.y - p.y, e.x - p.x))) < tune.gunArc) {
      hurt(e, gdps * dt); if (rng() < 0.3) S.fx.push({ x: p.x, y: p.y, x2: e.x, y2: e.y, t: 0, life: 0.1, kind: 'tracer' });
    }
  }
  // every plane fires its missiles at will along its nose
  if (p.msl > 0 && p.cd <= 0) {
    const e = p.mode === 'attackAir' && p.target && dist(p, p.target) < tune.fireRange && Math.abs(angDiff(p.h, Math.atan2(p.target.y - p.y, p.target.x - p.x))) < tune.fireArc ? p.target : pickAutoTarget(p);
    if (e) fireMissile(p, e);
  }
  // bomber's defensive gun
  if (p.type === 'bomber') {
    for (const e of S.planes) if (!e.dead && e.side !== p.side && e.type === 'fighter' && e.alt > 0.5 && dist(p, e) < tune.bomberGunRange) { hurt(e, tune.bomberGunDps * dt); if (rng() < 0.12) S.fx.push({ x: p.x, y: p.y, x2: e.x, y2: e.y, t: 0, life: 0.1, kind: 'tracer' }); }
  }
}
function orderMoveHere(p: Loose) { p.mode = 'move'; p.tx = p.x + Math.cos(p.h) * 80; p.ty = p.y + Math.sin(p.h) * 80; p.arrived = false; p.target = null; p.tpt = null; }
function afterKill(p: Loose) {
  const t = state.raid.target;
  if (p.raid && t && t.owner === 'blue' && p.msl > 0) { p.mode = 'move'; p.tx = t.x; p.ty = t.y; p.arrived = false; } else orderRtb(p);
}

function updateMissiles(dt: Loose) {
  const S = state;
  for (const m of S.missiles) {
    m.life -= dt;
    const e = m.tgt;
    if (e && !e.dead) { const d = angDiff(m.h, Math.atan2(e.y - m.y, e.x - m.x)); m.h += clamp(d, -4 * dt, 4 * dt); }
    m.x += Math.cos(m.h) * tune.missileSpeed * dt; m.y += Math.sin(m.h) * tune.missileSpeed * dt;
    if (rng() < 0.4) S.fx.push({ x: m.x, y: m.y, t: 0, life: 0.5, size: 0.4, kind: 'smoke' });
    if (e && !e.dead && Math.hypot(e.x - m.x, e.y - m.y) < 16 && m.hit) {
      hurt(e, e.type === 'fighter' ? tune.missileDmgFighter : e.type === 'bomber' ? tune.missileDmgBomber : tune.missileDmgScout);
      boom(m.x, m.y, 0.6); m.life = 0; tone(160, 0.15, 'square', 0.15, -60);
    }
  }
  S.missiles = S.missiles.filter((m: Loose) => m.life > 0);
  for (const f of S.fx) f.t += dt;
  S.fx = S.fx.filter((f: Loose) => f.t < f.life);
}

// ---- Points: capture, AA, repair -------------------------------------------------------------------
function updatePoints(dt: Loose) {
  const S = state;
  for (const pt of S.pts) {
    pt.bombedT += dt;
    if (pt.hp > 0 && pt.hp < pt.maxhp && pt.bombedT > 10 && pt.owner) pt.hp = Math.min(pt.maxhp, pt.hp + tune.repairRate * dt);
    if (!isWeak(pt)) pt.weakSaid = false;
    if (pt.destroyed || isWeak(pt)) continue; // a softened point's air defence is silent
    for (const p of S.planes) {
      if (p.dead || p.alt < 0.7) continue;
      const d = Math.hypot(p.x - pt.x, p.y - pt.y);
      if (pt.owner && pt.owner !== p.side && pt.kind === 'air' && d < tune.aaRange) { hurt(p, tune.aaDps * dt); if (rng() < 0.03) S.fx.push({ x: p.x, y: p.y, t: 0, life: 0.3, size: 0.4, kind: 'boom' }); }
    }
  }
}

// ---- Enemy: raids, scrambles, scouts ---------------------------------------------------------------
function chooseRaidTarget() {
  const c = state.pts.filter((p: Loose) => p.owner === 'blue' && p.hp > 0);
  if (!c.length) return null;
  const w = c.map((p: Loose) => (p.kind === 'radar' ? 1.5 : p.id === 'A1' ? 0.8 : 1.3)); let tot = w.reduce((a: Loose, b: Loose) => a + b, 0), r = rng() * tot;
  for (let i = 0; i < c.length; i++) { r -= w[i]; if (r <= 0) return c[i]; }
  return c[0];
}
function updateEnemy(dt: Loose) {
  const S = state, R = S.raid;
  if (S.t >= R.nextAt - tune.raidWarning && !R.warned) {
    R.target = chooseRaidTarget(); R.warned = true;
    if (R.target) { S.ping = { x: R.target.x, y: R.target.y, t: tune.raidWarning + 14 }; say(`BASKIN UYARISI: ${R.target.name} hedefte!`, tune.raidWarning, '#ff6b6b'); tone(660, 0.25, 'square', 0.3); S.flags.raidSeen = true; S.chime = 0.3; }
  }
  if (S.chime > 0) { S.chime -= dt; if (S.chime <= 0) tone(880, 0.35, 'square', 0.3); }
  if (S.t >= R.nextAt && R.warned) {
    if (!R.target || R.target.owner !== 'blue' || R.target.hp <= 0) R.target = chooseRaidTarget();
    const parked = (t: Loose) => S.planes.filter((p: Loose) => !p.dead && p.side === 'red' && p.type === t && p.mode === 'parked');
    const k = R.n;
    const nb = Math.min(parked('bomber').length, Math.round(tune.raidBombers0 + tune.raidGrowBombers * k));
    const nf = Math.min(Math.max(0, parked('fighter').length - tune.defenderReserve), Math.round(tune.raidFighters0 + tune.raidGrowFighters * k));
    if (!R.target) { R.nextAt = S.t + 20; }
    else if (nb + nf === 0) { R.nextAt = S.t + 10; }
    else {
      parked('bomber').slice(0, nb).forEach((p: Loose) => { orderBomb(p, R.target); });
      parked('fighter').slice(0, nf).forEach((p: Loose, i: Loose) => { orderMove(p, R.target.x, R.target.y, i + 1); p.raid = true; p.station = tune.raidStationTime; });
      R.n++; R.warned = false; R.nextAt = S.t + raidGap(tune.raidInterval, tune.raidShrink, R.n - 1, tune.raidMinInterval);
      tone(300, 0.3, 'sawtooth', 0.15);
    }
  }
  if (S.ping) { S.ping.t -= dt; if (S.ping.t <= 0) S.ping = null; }
  S.aiT = (S.aiT || 0) - dt;
  if (S.aiT > 0) return; S.aiT = 0.5;
  const blues = S.planes.filter((p: Loose) => !p.dead && p.side === 'blue' && p.alt > 0.5);
  const reds = S.planes.filter((p: Loose) => !p.dead && p.side === 'red');
  const redPts = S.pts.filter((p: Loose) => p.owner === 'red' && p.hp > 0);
  for (const p of reds) {
    if (p.type === 'fighter' && p.msl > 0) {
      if (p.mode === 'parked') { // scramble
        let tg = null, bd = 1e9;
        for (const b of blues) for (const q of redPts) { const d = dist(b, q); if (d < tune.scrambleRange && d < bd) { bd = d; tg = b; } }
        if (tg) orderAttackAir(p, tg);
      } else if (p.mode === 'move' && !p.noBase) {
        let tg = null, bd = 380;
        for (const b of blues) { const d = dist(b, p); if (d < bd) { bd = d; tg = b; } }
        if (tg && (p.raid || redPts.some((q: Loose) => dist(q, tg) < tune.scrambleRange))) orderAttackAir(p, tg);
      } else if (p.mode === 'attackAir' && !p.raid && p.target && !redPts.some((q: Loose) => dist(q, p.target) < tune.scrambleRange * 1.8)) { orderRtb(p); }
    }
    if (p.type === 'scout' && p.mode === 'parked' && S.t > 8) orderMove(p, 1900 * MS, (950 + p.id * 20) * MS);
  }
}

// ---- Win / loss -------------------------------------------------------------------------------------
function checkEnd() {
  const S = state; if (S.ended) return;
  const blueAlive = alive('blue').length, bluePts = S.pts.filter((p: Loose) => p.owner === 'blue').length, redPts = S.pts.filter((p: Loose) => p.owner === 'red').length;
  if (redPts === 0) { S.ended = true; S.gained = 'ZAFER: rakibin tüm stratejik noktaları gitti'; scene = 'results'; tone(523, 0.6, 'triangle', 0.3, 300); }
  else if (blueAlive === 0 || bluePts === 0) { S.ended = true; S.gained = blueAlive === 0 ? 'YENİLGİ: tüm uçaklar düştü' : 'YENİLGİ: tüm stratejik noktalar kaybedildi'; scene = 'over'; tone(180, 0.8, 'sawtooth', 0.3, -100); }
}

// ---- Main update ------------------------------------------------------------------------------------
function updatePlay(dt: Loose) {
  const S = state;
  S.t += dt;
  // camera
  const sp = tune.camSpeed * dt / cam.z;
  let mx = 0, my = 0;
  if (down.has('KeyA')) mx -= 1;
  if (down.has('ArrowLeft')) mx -= 1; if (down.has('ArrowRight')) mx += 1; if (down.has('ArrowUp')) my -= 1; if (down.has('ArrowDown')) my += 1;
  if (down.has('KeyD')) mx += 1; if (down.has('KeyW')) my -= 1; if (down.has('KeyS')) my += 1;
  if (mouse.in && mouse.moved && !mouse.drag) { if (mouse.x < 8) mx -= 1; if (mouse.x > W - 8) mx += 1; if (mouse.y < 8) my -= 1; if (mouse.y > H - 8) my += 1; }
  cam.x += mx * sp; cam.y += my * sp / TILT; clampCam();
  // keys
  const selType = (t: Loose) => { S.sel = new Set(alive('blue').filter((p: Loose) => p.type === t).map((p: Loose) => p.id)); if (S.sel.size) tone(600, 0.05, 'square', 0.1); };
  if (pressed('Digit1')) selType('fighter'); if (pressed('Digit2')) selType('bomber'); if (pressed('Digit3')) selType('scout'); if (pressed('Digit4')) selType('transport');
  if (pressed('KeyQ')) S.sel = new Set(alive('blue').map((p: Loose) => p.id));
  if (pressed('KeyR')) cmdRtb();
  if (pressed('Space')) centerOnSel();
  // sim
  computeVision();
  for (const p of S.planes) if (!p.dead) updatePlane(p, dt);
  updateMissiles(dt); updatePoints(dt); updateEnemy(dt);
  if (S.alert) { S.alert.t -= dt; if (S.alert.t <= 0) S.alert = null; }
  for (const id of [...S.sel]) if (!S.planes.find((p: Loose) => p.id === id && !p.dead)) S.sel.delete(id);
  S.score = S.captured * 150 + S.destroyed * 100 + S.kills * 25;
  checkEnd();
}
function cmdRtb() { for (const p of selectedPlanes()) if (p.mode !== 'parked' && p.mode !== 'rearm' && p.mode !== 'queued' && p.type !== undefined) orderRtb(p); state.flags.ordered = true; }
function centerOnSel() {
  const s = selectedPlanes(), a = s.length ? s : alive('blue'); if (!a.length) return;
  cam.x = a.reduce((t: Loose, p: Loose) => t + p.x, 0) / a.length; cam.y = a.reduce((t: Loose, p: Loose) => t + p.y, 0) / a.length; clampCam();
}

// ---- Drawing: world ------------------------------------------------------------------------------------
function drawTerrain() {
  ctx.save(); ctx.transform(cam.z, 0, 0, cam.z * TILT, W / 2 - cam.x * cam.z, H / 2 - cam.y * cam.z * TILT);
  ctx.drawImage(terr, 0, 0, WW, WH); ctx.restore();
  const g = ctx.createLinearGradient(0, 0, 0, H * 0.55); g.addColorStop(0, 'rgba(190,205,215,0.40)'); g.addColorStop(1, 'rgba(190,205,215,0)');
  ctx.fillStyle = g; ctx.fillRect(0, 0, W, H * 0.55); // distance haze: the far side of the map is softer
}
function box(bx: Loose, by: Loose, w: Loose, d: Loose, hh: Loose, top: Loose, side: Loose) { // an extruded block seen from the camera
  const z = cam.z * 1.0, tw = w * z, td = d * z * TILT, th = hh * z;
  ctx.fillStyle = side; ctx.fillRect(bx - tw / 2, by - th + td / 2, tw, th);
  ctx.fillStyle = top; ctx.fillRect(bx - tw / 2, by - th - td / 2, tw, td);
}
function drawPointArt(pt: Loose, px: Loose, py: Loose, z: Loose, owner: Loose, destroyed: Loose, tms: Loose) {
  const col = sideCol(owner), dk = sideCol(owner, true);
  ctx.save(); ctx.translate(px, py); ctx.scale(z, z * TILT); ctx.rotate(pt.ang);
  if (pt.kind === 'air') {
    ctx.fillStyle = destroyed ? '#3b3733' : '#4b4f55'; ctx.fillRect(-190, -22, 380, 44);
    ctx.fillStyle = destroyed ? '#55504a' : '#7a7e84'; ctx.fillRect(-185, 40, 370, 100); ctx.fillRect(-20, 20, 22, 22);
    ctx.strokeStyle = '#d8d8d0'; ctx.lineWidth = 2; ctx.strokeRect(-190, -22, 380, 44);
    ctx.setLineDash([16, 14]); ctx.beginPath(); ctx.moveTo(-170, 0); ctx.lineTo(170, 0); ctx.stroke(); ctx.setLineDash([]);
    ctx.fillStyle = col; ctx.globalAlpha = 0.8; ctx.fillRect(-186, -18, 8, 36); ctx.fillRect(178, -18, 8, 36); ctx.globalAlpha = 1;
    if (destroyed) { ctx.fillStyle = '#1f1a16'; for (const [cx, cy, r] of [[-90, 4, 26], [20, -6, 30], [110, 2, 22], [-40, 70, 24]]) { ctx.beginPath(); ctx.ellipse(cx, cy, r, r * 0.7, 0.3, 0, 6.28); ctx.fill(); } }
  } else {
    ctx.fillStyle = destroyed ? '#3b3733' : '#6b6f63'; ctx.beginPath(); ctx.moveTo(-70, -40); ctx.lineTo(60, -50); ctx.lineTo(75, 40); ctx.lineTo(-60, 50); ctx.closePath(); ctx.fill();
    ctx.strokeStyle = dk; ctx.lineWidth = 3; ctx.stroke();
  }
  ctx.restore();
  const c = Math.cos(pt.ang), s = Math.sin(pt.ang), at = (lx: Loose, ly: Loose) => [px + (lx * c - ly * s) * z, py + (lx * s + ly * c) * z * TILT];
  if (destroyed) { for (const [lx, ly, w] of [[-120, 130, 26], [-60, 120, 18], [50, -60, 14]]) { const [bx, by] = at(lx, ly); box(bx, by, w, w * 0.8, 5, '#2b2723', '#1d1a17'); } return; }
  if (pt.kind === 'air') {
    for (const lx of [-130, -85, -40]) { const [bx, by] = at(lx, 168); box(bx, by, 36, 30, 18, dk, '#6a727c'); }
    const [tx, ty] = at(70, -62); box(tx, ty, 14, 14, 46, '#8c939c', '#6b727b'); box(tx, ty - 46 * z, 22, 22, 6, col, dk);
  } else {
    const [bx, by] = at(0, 20); box(bx, by, 40, 34, 14, '#8c939c', '#69707a');
    const mx = bx, my = by - 14 * z;
    ctx.strokeStyle = '#2b2f36'; ctx.lineWidth = Math.max(1.5, 3 * z);
    ctx.beginPath(); ctx.moveTo(mx - 10 * z, my); ctx.lineTo(mx, my - 40 * z); ctx.lineTo(mx + 10 * z, my); ctx.moveTo(mx - 6 * z, my - 14 * z); ctx.lineTo(mx + 6 * z, my - 14 * z); ctx.stroke();
    const a = tms * 1.4, wd = Math.abs(Math.cos(a)) * 26 + 5;
    ctx.fillStyle = col; ctx.strokeStyle = dk; ctx.lineWidth = Math.max(1, 2 * z);
    ctx.beginPath(); ctx.ellipse(mx, my - 44 * z, wd * z, 12 * z, -0.3, 0, 6.28); ctx.fill(); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(mx, my - 44 * z); ctx.lineTo(mx + 14 * z * Math.sign(Math.cos(a) || 1), my - 58 * z); ctx.stroke();
  }
}
function drawPoints(S: Loose) {
  ctx.save();
  for (const pt of S.pts) {
    const owner = pt.vis ? (pt.destroyed ? null : pt.owner) : (pt.known === 'ruin' ? null : pt.known);
    const col = pt.seen ? sideCol(owner) : COL.neu;
    // border polygon
    ctx.save(); ctx.transform(cam.z, 0, 0, cam.z * TILT, W / 2 - cam.x * cam.z, H / 2 - cam.y * cam.z * TILT);
    ctx.beginPath(); pt.poly.forEach(([x, y]: Loose, i: Loose) => i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)); ctx.closePath();
    ctx.globalAlpha = 0.10; ctx.fillStyle = col; ctx.fill(); ctx.globalAlpha = 0.95; ctx.strokeStyle = col; ctx.lineWidth = 3.5 / cam.z; ctx.stroke();
    if (isWeak(pt) && pt.vis) { ctx.strokeStyle = '#ffe27a'; ctx.lineWidth = 6 / cam.z; ctx.setLineDash([14 / cam.z, 10 / cam.z]); ctx.beginPath(); ctx.ellipse(pt.x, pt.y, 130, 130, 0, 0, Math.PI * 2); ctx.stroke(); ctx.setLineDash([]); }
    if (false) { ctx.strokeStyle = COL.blue; ctx.lineWidth = 7 / cam.z; ctx.globalAlpha = 0.9; ctx.beginPath(); ctx.ellipse(pt.x, pt.y, 130, 130, -Math.PI / 2, -Math.PI / 2, -Math.PI / 2 + pt.cap / 100 * Math.PI * 2); ctx.stroke(); }
    ctx.restore();
    const px = sxOf(pt.x), py = syOf(pt.y);
    if (px < -400 || px > W + 400 || py < -300 || py > H + 300) continue;
    drawPointArt(pt, px, py, cam.z * tune.pointScale, pt.seen ? owner : null, pt.destroyed && pt.seen, S.t);
    // flattened name on the ground
    ctx.save(); ctx.translate(px, py + 215 * cam.z * TILT); ctx.scale(cam.z, cam.z * TILT);
    ctx.font = `bold 62px ${FONT}`; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
    ctx.globalAlpha = 0.82; ctx.fillStyle = col; ctx.strokeStyle = 'rgba(0,0,0,0.5)'; ctx.lineWidth = 6;
    const label = pt.seen ? pt.name : 'BİLİNMİYOR'; ctx.strokeText(label, 0, 0); ctx.fillText(label, 0, 0); ctx.restore();
    // status tag
    if (pt.seen && pt.vis && !pt.destroyed && pt.hp < pt.maxhp) {
      const bw = 70, bx = px - bw / 2, by = py - 70 * cam.z - 16;
      ctx.fillStyle = 'rgba(0,0,0,0.6)'; ctx.fillRect(bx - 1, by - 1, bw + 2, 8); ctx.fillStyle = pt.hp / pt.maxhp > 0.4 ? '#7be08a' : '#ff6b5a'; ctx.fillRect(bx, by, bw * pt.hp / pt.maxhp, 6);
    }
  }
  ctx.restore();
}
let fogC: Loose = null;
function drawFog(S: Loose) {
  if (!fogC) { fogC = document.createElement('canvas'); fogC.width = W; fogC.height = H; }
  const f = fogC.getContext('2d'); f.globalCompositeOperation = 'source-over'; f.clearRect(0, 0, W, H);
  f.fillStyle = 'rgba(6,16,26,0.45)'; f.fillRect(0, 0, W, H); f.globalCompositeOperation = 'destination-out';
  for (const s of S.srcs) {
    const x = sxOf(s.x), y = syOf(s.y), rx = s.r * cam.z, ry = s.r * cam.z * TILT;
    f.fillStyle = 'rgba(0,0,0,0.5)'; f.beginPath(); f.ellipse(x, y, rx * 1.05, ry * 1.05, 0, 0, 6.28); f.fill();
    f.fillStyle = 'rgba(0,0,0,1)'; f.beginPath(); f.ellipse(x, y, rx, ry, 0, 0, 6.28); f.fill();
  }
  ctx.drawImage(fogC, 0, 0);
  ctx.save(); ctx.strokeStyle = 'rgba(80,220,255,0.55)'; ctx.lineWidth = 1.6; ctx.setLineDash([10, 8]);
  for (const s of S.srcs) if (s.ring) { ctx.beginPath(); ctx.ellipse(sxOf(s.x), syOf(s.y), s.r * cam.z, s.r * cam.z * TILT, 0, 0, 6.28); ctx.stroke(); }
  ctx.restore();
}
function planeScreen(p: Loose) { return [sxOf(p.x), syOf(p.y) - liftPx(p)]; }
function drawPlanes(S: Loose) {
  const sc = iconSc(), list = S.planes.filter((p: Loose) => !p.dead && (p.side === 'blue' || p.vis)).sort((a: Loose, b: Loose) => a.y - b.y);
  for (const p of list) drawPlane(p.type, p.side, sxOf(p.x) + 3 + p.alt * 6, syOf(p.y) + 2 + p.alt * 4, p.h, sc, 1, true);
  for (const p of list) {
    const [x, y] = planeScreen(p);
    if (p.side === 'blue' && S.sel.has(p.id)) { ctx.strokeStyle = '#d6ff6a'; ctx.lineWidth = 2; ctx.beginPath(); ctx.ellipse(x, y + 2, 26 * sc * 0.9, 26 * sc * 0.9 * TILT, 0, 0, 6.28); ctx.stroke(); }
    drawPlane(p.type, p.side, x, y, p.h, sc);
    if (p.side === 'blue' && p.mode === 'rtb' && p.mode !== 'parked') { /* returning: drawn in card */ }
  }
  for (const p of list) { // tags
    if (p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') continue;
    const [x, y] = planeScreen(p), lab = (p.side === 'blue' ? `${TNAME[p.type]} ${p.num}` : `${TNAME[p.type]}`) + (radarSupport(p) ? ' +R' : '');
    ctx.font = `bold 12px ${FONT}`; const w = ctx.measureText(lab).width + 10;
    ctx.fillStyle = p.side === 'blue' ? 'rgba(12,70,95,0.78)' : 'rgba(110,20,22,0.82)'; ctx.fillRect(x - w / 2, y - 38, w, 16);
    ctx.strokeStyle = sideCol(p.side); ctx.lineWidth = 1; ctx.strokeRect(x - w / 2 + 0.5, y - 37.5, w - 1, 15);
    text(lab, x, y - 30, 12, '#fff', 'center', true);
  }
}
function drawFx(S: Loose) {
  for (const m of S.missiles) {
    const x = sxOf(m.x), y = syOf(m.y) - 18, tx = sxOf(m.x - Math.cos(m.h) * 28), ty = syOf(m.y - Math.sin(m.h) * 28) - 18;
    ctx.strokeStyle = 'rgba(255,255,255,0.35)'; ctx.lineWidth = 4; ctx.beginPath(); ctx.moveTo(tx, ty); ctx.lineTo(x, y); ctx.stroke();
    ctx.strokeStyle = m.side === 'blue' ? '#aef2ff' : '#ffc0a0'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(tx, ty); ctx.lineTo(x, y); ctx.stroke();
  }
  for (const f of S.fx) {
    const k = f.t / f.life, x = sxOf(f.x), y = syOf(f.y) - (f.kind === 'smoke' ? 18 + k * 20 : 10);
    if (f.kind === 'tracer') { ctx.strokeStyle = '#ffe9a0'; ctx.lineWidth = 1.5; ctx.beginPath(); ctx.moveTo(x, y); ctx.lineTo(sxOf(f.x2), syOf(f.y2) - 18); ctx.stroke(); continue; }
    if (f.kind === 'smoke') { ctx.fillStyle = `rgba(60,60,60,${0.5 * (1 - k)})`; const r = (5 + k * 12) * f.size * cam.z * 1.4; ctx.beginPath(); ctx.ellipse(x, y, r, r * 0.8, 0, 0, 6.28); ctx.fill(); continue; }
    const r = (10 + k * 28) * f.size * (0.5 + cam.z), n = 9; ctx.beginPath(); // jagged blast, not a circle
    for (let i = 0; i < n * 2; i++) { const a = i / (n * 2) * 6.283, rr = i % 2 ? r * 0.55 : r * (0.9 + 0.2 * Math.sin(i * 7.3)); const xx = x + Math.cos(a) * rr, yy = y + Math.sin(a) * rr * 0.8; i ? ctx.lineTo(xx, yy) : ctx.moveTo(xx, yy); }
    ctx.closePath(); ctx.fillStyle = `rgba(255,${Math.floor(200 - k * 140)},60,${1 - k})`; ctx.fill();
    ctx.fillStyle = `rgba(255,255,200,${0.8 * (1 - k)})`; ctx.save(); ctx.translate(x, y); ctx.scale(0.5, 0.4); ctx.fill(); ctx.restore();
  }
}

// ---- Drawing: UI ---------------------------------------------------------------------------------------
function panel(x: Loose, y: Loose, w: Loose, h: Loose, a = 0.72) { ctx.fillStyle = `rgba(8,18,28,${a})`; ctx.fillRect(x, y, w, h); ctx.strokeStyle = 'rgba(120,200,230,0.45)'; ctx.lineWidth = 1; ctx.strokeRect(x + 0.5, y + 0.5, w - 1, h - 1); }
function button(x: Loose, y: Loose, w: Loose, h: Loose, label: Loose, act: Loose, on = false) {
  ctx.fillStyle = on ? 'rgba(40,110,130,0.9)' : 'rgba(20,45,60,0.9)'; ctx.fillRect(x, y, w, h); ctx.strokeStyle = 'rgba(120,200,230,0.7)'; ctx.strokeRect(x + 0.5, y + 0.5, w - 1, h - 1);
  text(label, x + w / 2, y + h / 2 + 1, 12, '#e8f6ff', 'center', true); ui.buttons.push({ x, y, w, h, act });
}
const wx2mm = (wx: Loose, wy: Loose) => [MM.x + wx / WW * MM.w, MM.y + wy / WH * MM.h];
function drawMini(S: Loose) {
  panel(MM.x - 3, MM.y - 3, MM.w + 6, MM.h + 6, 0.85);
  ctx.save(); ctx.beginPath(); ctx.rect(MM.x, MM.y, MM.w, MM.h); ctx.clip();
  ctx.drawImage(terr, MM.x, MM.y, MM.w, MM.h); ctx.fillStyle = 'rgba(5,15,25,0.35)'; ctx.fillRect(MM.x, MM.y, MM.w, MM.h);
  for (const s of S.srcs) if (s.ring) { const [x, y] = wx2mm(s.x, s.y); ctx.strokeStyle = 'rgba(80,220,255,0.6)'; ctx.lineWidth = 1; ctx.beginPath(); ctx.ellipse(x, y, s.r / WW * MM.w, s.r / WH * MM.h, 0, 0, 6.28); ctx.stroke(); }
  for (const pt of S.pts) {
    const [x, y] = wx2mm(pt.x, pt.y), owner = pt.vis ? (pt.destroyed ? null : pt.owner) : (pt.known === 'ruin' ? null : pt.known), col = pt.seen ? sideCol(owner) : COL.neu;
    ctx.fillStyle = col; ctx.strokeStyle = '#06121c'; ctx.lineWidth = 1.5;
    if (pt.kind === 'air') { ctx.save(); ctx.translate(x, y); ctx.rotate(pt.ang); ctx.fillRect(-9, -2.5, 18, 5); ctx.strokeRect(-9, -2.5, 18, 5); ctx.restore(); }
    else { ctx.beginPath(); ctx.moveTo(x, y - 6); ctx.lineTo(x + 5.5, y + 4); ctx.lineTo(x - 5.5, y + 4); ctx.closePath(); ctx.fill(); ctx.stroke(); }
  }
  for (const p of S.planes) {
    if (p.dead || (p.side === 'red' && !p.vis) || p.mode === 'parked' || p.mode === 'rearm' || p.mode === 'queued') continue;
    const [x, y] = wx2mm(p.x, p.y); ctx.save(); ctx.translate(x, y); ctx.rotate(p.h); ctx.fillStyle = sideCol(p.side); ctx.beginPath(); ctx.moveTo(5, 0); ctx.lineTo(-3.5, -3.2); ctx.lineTo(-1.5, 0); ctx.lineTo(-3.5, 3.2); ctx.closePath(); ctx.fill(); ctx.restore();
  }
  if (S.ping) { const [x, y] = wx2mm(S.ping.x, S.ping.y), k = (S.t * 1.6) % 1; ctx.strokeStyle = `rgba(255,70,70,${1 - k})`; ctx.lineWidth = 2.5; ctx.beginPath(); ctx.ellipse(x, y, 6 + k * 24, (6 + k * 24) * 0.75, 0, 0, 6.28); ctx.stroke(); ctx.strokeStyle = '#ff5050'; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(x - 9, y); ctx.lineTo(x + 9, y); ctx.moveTo(x, y - 9); ctx.lineTo(x, y + 9); ctx.stroke(); }
  const c = [[0, 0], [W, 0], [W, H], [0, H]].map(([a, b]) => { const w = toWorld(a, b); return wx2mm(clamp(w.x, 0, WW), clamp(w.y, 0, WH)); });
  ctx.strokeStyle = '#fff'; ctx.lineWidth = 1.5; ctx.beginPath(); c.forEach(([x, y], i) => i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)); ctx.closePath(); ctx.stroke();
  ctx.restore();
}
function statusOf(p: Loose) {
  if (p.dead) return 'DÜŞTÜ';
  return ({ parked: 'HAZIR', queued: 'KALKIŞ SIRASI', drop: 'BİRLİK İNDİR', rearm: 'İKMAL', move: p.arrived ? 'DEVRİYE' : 'GİDİYOR', attackAir: 'SALDIRI', bomb: 'BOMBALAMA', rtb: 'İNİŞE DÖN' } as Loose)[p.mode] || '';
}
function drawHUD(S: Loose) {
  ui = { cards: [], buttons: [] };
  // top left
  panel(10, 10, 360, 30); const pts = S.pts.filter((p: Loose) => p.owner === 'blue').length, rp = S.pts.filter((p: Loose) => p.owner === 'red').length;
  text(`SÜRE ${fmtTime(S.t)}   FİLO ${alive('blue').length}/${S.planes.filter((p: Loose) => p.side === 'blue').length}   NOKTA ${pts}   DÜŞMAN ${rp}`, 20, 26, 14, '#e8f6ff', 'left', true);
  // next raid timer
  const nr = Math.max(0, S.raid.nextAt - S.t); panel(10, 44, 360, 22, 0.55);
  text(S.raid.warned ? `BASKIN GELİYOR: ${Math.ceil(nr)} sn` : `Sonraki baskın: ${fmtTime(nr)}`, 20, 55, 13, S.raid.warned ? '#ff8a8a' : '#b8d8e8', 'left', S.raid.warned);
  // alert banner
  if (S.alert) { const w = 640; ctx.fillStyle = 'rgba(10,10,14,0.78)'; ctx.fillRect(W / 2 - w / 2 - 110, 74, w, 34); ctx.strokeStyle = S.alert.col; ctx.strokeRect(W / 2 - w / 2 - 109.5, 74.5, w - 1, 33); text(S.alert.text, W / 2 - 110, 91, 18, S.alert.col, 'center', true); }
  drawMini(S);
  // right control panel
  const rx = W - 253, ry = 200; panel(rx, ry, 246, 238, 0.78);
  text('EMİRLER', rx + 10, ry + 14, 13, '#7fd8f2', 'left', true);
  const lines = ['Sağ tık zemin: git / devriye', 'Sağ tık düşman uçak: saldır', 'Sağ tık düşman nokta:', '  bombardıman = bombala (ZAYIF yap)', '  nakliye = birlik indir, ele geçir', 'Sağ tık dost havalimanı: in, ikmal', 'Dağ yer radarını gölgeler; +R: isabet artar'];
  lines.forEach((l, i) => text(l, rx + 10, ry + 34 + i * 17, 12, '#cfe6f2', 'left'));
  const by = ry + 160;
  button(rx + 8, by, 74, 20, '1 AVCI', 'sel1'); button(rx + 86, by, 74, 20, '2 BOMBA', 'sel2'); button(rx + 164, by, 74, 20, '3 KEŞİF', 'sel3');
  button(rx + 8, by + 24, 74, 20, '4 NAKLİYE', 'sel4'); button(rx + 86, by + 24, 74, 20, 'R DÖN', 'rtb'); button(rx + 164, by + 24, 74, 20, 'P DURAK', 'pause');
  button(rx + 8, by + 48, 230, 20, isMuted() ? 'M SES: KAPALI' : 'M SES: AÇIK', 'mute');
  // roster cards
  const mine = S.planes.filter((p: Loose) => p.side === 'blue');
  mine.forEach((p: Loose, i: Loose) => {
    const x = 10 + i * 92, y = H - 74, w = 88, h = 64, sel = S.sel.has(p.id);
    ctx.fillStyle = p.dead ? 'rgba(30,10,10,0.7)' : 'rgba(8,24,36,0.82)'; ctx.fillRect(x, y, w, h);
    ctx.strokeStyle = sel ? '#d6ff6a' : p.dead ? '#663' : 'rgba(120,200,230,0.5)'; ctx.lineWidth = sel ? 2 : 1; ctx.strokeRect(x + 0.5, y + 0.5, w - 1, h - 1);
    if (!p.dead) drawPlane(p.type, 'blue', x + 22, y + 22, -0.4, 0.8);
    text(`${TNAME[p.type]} ${p.num}`.replace('BOMBARDIMAN', 'BOMBA'), x + 80, y + 10, 12, '#e8f6ff', 'right', true);
    text(statusOf(p), x + 5, y + 54, 11.5, p.dead ? '#ff8a8a' : p.mode === 'rtb' ? '#ffe27a' : p.mode === 'rearm' ? '#9dffb0' : '#b8d8e8', 'left', true);
    if (!p.dead) {
      const pips = (n: Loose, max: Loose, yy: Loose, col: Loose) => { const pw = Math.min(8, 56 / max - 1); for (let a = 0; a < max; a++) { ctx.fillStyle = a < n ? col : 'rgba(255,255,255,0.15)'; ctx.fillRect(x + 28 + a * (pw + 1.5), yy, pw, 5); } };
      if (p.type === 'fighter') pips(p.msl, tune.missilesPerPlane, y + 17, p.msl <= 0 ? '#ff9a50' : '#d6ff6a'); // missiles: fighters only
      if (p.type === 'bomber') pips(p.ammo, tune.bomberAmmo, y + 25, p.ammo <= 1 ? '#ff9a50' : '#ffd060'); // bombs
      else if (p.type === 'transport') text(p.troops ? 'birlik: dolu' : 'birlik: boş', x + 28, y + 31, 11, p.troops ? '#d6ff6a' : '#ffb070', 'left');
      const hm = tp(p, 'Hp'); ctx.fillStyle = 'rgba(255,255,255,0.15)'; ctx.fillRect(x + 5, y + 40, w - 10, 5); ctx.fillStyle = p.hp / hm > 0.5 ? '#6fe08a' : p.hp / hm > 0.25 ? '#ffd060' : '#ff6b5a'; ctx.fillRect(x + 5, y + 40, (w - 10) * clamp(p.hp / hm, 0, 1), 5);
    }
    ui.cards.push({ x, y, w, h, id: p.id, dead: p.dead });
  });
  // hint
  const f = S.flags; let hint = '';
  if (!f.ordered) hint = S.sel.size ? 'Sağ tık ile hedefe gönder: önce keşif uçağını kuzeye, KUZEY PİST yönüne yolla.' : 'Başlangıç: bir uçağa sol tıkla (veya 3 ile keşifleri seç), sonra haritaya sağ tıkla.';
  else if (!f.a2seen) hint = 'Keşif radar menzilini genişletir: kuzeye uçur, kırmızı noktaları bul.';
  else if (!f.captured) hint = 'Bombardımanla bir kırmızı noktayı ZAYIF yap (sarı halka), sonra nakliyeyi (4) üstüne yolla: birlik indirince bölge senin olur.';
  else if (!f.raidSeen && S.t < 120) hint = 'Nakliye birlik indirince ikmal için havalimanına dönmeli. Cephanesi biten uçak kendiliğinden döner.';
  if (hint && !S.alert) { ctx.fillStyle = 'rgba(8,18,28,0.75)'; ctx.fillRect(W / 2 - 330, H - 112, 660, 28); text(hint, W / 2, H - 98, 14, '#ffe9a0', 'center', true); }
  // selection box
  if (mouse.drag && mouse.drag.box) { const d = mouse.drag; ctx.strokeStyle = '#d6ff6a'; ctx.fillStyle = 'rgba(214,255,106,0.12)'; const x = Math.min(d.x0, mouse.x), y = Math.min(d.y0, mouse.y), w = Math.abs(mouse.x - d.x0), h = Math.abs(mouse.y - d.y0); ctx.fillRect(x, y, w, h); ctx.strokeRect(x, y, w, h); }
}

// ---- Mouse ----------------------------------------------------------------------------------------------
function mpos(e: Loose) { const r = canvas.getBoundingClientRect(); return { x: (e.clientX - r.left) * W / r.width, y: (e.clientY - r.top) * H / r.height }; }
const inMM = (x: Loose, y: Loose) => x >= MM.x && x <= MM.x + MM.w && y >= MM.y && y <= MM.y + MM.h;
function uiAction(a: Loose) {
  if (a === 'sel1') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'fighter').map((p: Loose) => p.id)); }
  else if (a === 'sel2') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'bomber').map((p: Loose) => p.id)); }
  else if (a === 'sel3') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'scout').map((p: Loose) => p.id)); }
  else if (a === 'sel4') { state.sel = new Set(alive('blue').filter((p: Loose) => p.type === 'transport').map((p: Loose) => p.id)); }
  else if (a === 'rtb') cmdRtb(); else if (a === 'pause') scene = 'pause'; else if (a === 'mute') setMuted(!isMuted());
}
canvas.addEventListener('contextmenu', e => e.preventDefault());
canvas.addEventListener('mousemove', e => { const m = mpos(e); mouse.x = m.x; mouse.y = m.y; mouse.in = true; mouse.moved = true; if (mouse.drag && Math.hypot(m.x - mouse.drag.x0, m.y - mouse.drag.y0) > 6) mouse.drag.box = true; });
canvas.addEventListener('mouseleave', () => { mouse.in = false; mouse.drag = null; });
canvas.addEventListener('wheel', e => {
  if (scene !== 'play') return; e.preventDefault();
  const m = mpos(e), before = toWorld(m.x, m.y); cam.z = clamp(cam.z * (e.deltaY < 0 ? 1.1 : 1 / 1.1), 0.4, 1.3);
  const after = toWorld(m.x, m.y); cam.x += before.x - after.x; cam.y += before.y - after.y; clampCam();
}, { passive: false });
canvas.addEventListener('mousedown', e => {
  const m = mpos(e); mouse.x = m.x; mouse.y = m.y; startAudio();
  if (scene === 'title') { reset(); scene = 'play'; return; }
  if (scene === 'over' || scene === 'results') { reset(); scene = 'play'; return; }
  if (scene !== 'play') return;
  if (e.button === 2) { issueCommand(m.x, m.y); return; }
  if (e.button !== 0) return;
  if (inMM(m.x, m.y)) { cam.x = (m.x - MM.x) / MM.w * WW; cam.y = (m.y - MM.y) / MM.h * WH; clampCam(); return; }
  mouse.drag = { x0: m.x, y0: m.y, box: false };
});
addEventListener('mouseup', e => {
  if (scene !== 'play' || !mouse.drag || e.button !== 0) { mouse.drag = null; return; }
  const m = mpos(e), d = mouse.drag; mouse.drag = null; const S = state;
  for (const b of ui.buttons) if (m.x >= b.x && m.x <= b.x + b.w && m.y >= b.y && m.y <= b.y + b.h) { uiAction(b.act); return; }
  for (const c of ui.cards) if (m.x >= c.x && m.x <= c.x + c.w && m.y >= c.y && m.y <= c.y + c.h) { if (!c.dead) { if (e.shiftKey) S.sel.has(c.id) ? S.sel.delete(c.id) : S.sel.add(c.id); else S.sel = new Set([c.id]); } return; }
  const own = S.planes.filter((p: Loose) => !p.dead && p.side === 'blue');
  if (d.box) {
    const x0 = Math.min(d.x0, m.x), x1 = Math.max(d.x0, m.x), y0 = Math.min(d.y0, m.y), y1 = Math.max(d.y0, m.y);
    if (!e.shiftKey) S.sel = new Set();
    for (const p of own) { const [x, y] = planeScreen(p); if (x >= x0 && x <= x1 && y >= y0 && y <= y1) S.sel.add(p.id); }
  } else {
    let best = null, bd = 26; for (const p of own) { const [x, y] = planeScreen(p), dd = Math.hypot(x - m.x, y - m.y); if (dd < bd) { bd = dd; best = p; } }
    if (best) { if (e.shiftKey) S.sel.has(best.id) ? S.sel.delete(best.id) : S.sel.add(best.id); else S.sel = new Set([best.id]); tone(600, 0.05, 'square', 0.1); }
    else if (!e.shiftKey) S.sel = new Set();
  }
});

// ---- Scenes ---------------------------------------------------------------------------------------------
function drawWorld() {
  const S = state; drawTerrain(); drawPoints(S); drawFog(S); drawPlanes(S); drawFx(S);
}
function drawEdgeVignette() { const g = ctx.createRadialGradient(W / 2, H / 2, H * 0.55, W / 2, H / 2, H * 1.0); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,0.38)'); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); }
const scenes: Loose = {
  figures: {
    update(dt: Loose) { state.t += dt; },
    draw() {
      clear('#1c2a30'); text('FİGÜRLER', W / 2, 36, 28, '#fff', 'center', true);
      const names: Loose = { fighter: 'AVCI', bomber: 'BOMBARDIMAN', scout: 'KEŞİF', transport: 'NAKLİYE' };
      ['blue', 'red'].forEach((side, r) => TYPES.forEach((t, i) => {
        const x = 120 + i * 190, y = 150 + r * 190; ctx.fillStyle = 'rgba(255,255,255,0.05)'; ctx.fillRect(x - 90, y - 60, 180, 150);
        drawPlane(t, side, x + 6, y + 6, -0.35, 3, 1, true); drawPlane(t, side, x, y, -0.35, 3);
        text(`${names[t]} (${SIDE_NAME[side]})`, x, y + 66, 15, '#fff', 'center', true);
      }));
      const z = 0.9; cam = { x: 0, y: 0, z };
      const pa = { kind: 'air', ang: 0 }, pr = { kind: 'radar', ang: 0 };
      drawPointArt(pa, 880, 190, 0.8, 'blue', false, state.t); text('HAVALİMANI (DOST)', 880, 330, 15, '#fff', 'center', true);
      drawPointArt(pr, 1170, 190, 1.2, 'red', false, state.t); text('RADAR SİTESİ (DÜŞMAN)', 1170, 330, 15, '#fff', 'center', true);
      drawPointArt(pa, 880, 440, 0.8, 'red', true, state.t); text('HAVALİMANI (YIKIK)', 880, 580, 15, '#fff', 'center', true);
      cam = state.cam;
    },
  },
  title: {
    update() { if (pressed('Enter') || pressed('Space')) { reset(); scene = 'play'; } },
    draw() {
      drawTerrain(); ctx.fillStyle = 'rgba(6,16,26,0.72)'; ctx.fillRect(0, 0, W, H);
      drawPlane('fighter', 'blue', W / 2 - 180, 170, -0.3, 2.6, 1, true); drawPlane('fighter', 'blue', W / 2 - 184, 164, -0.3, 2.6);
      drawPlane('bomber', 'red', W / 2 + 170, 180, Math.PI + 0.3, 2.4, 1, true); drawPlane('bomber', 'red', W / 2 + 166, 174, Math.PI + 0.3, 2.4);
      text(TITLE, W / 2, 130, 72, '#e8f6ff', 'center', true);
      text('Bombala, nakliyeyle birlik indir, radar ağını büyüt, rakibin hava üssünü çökert.', W / 2, 215, 20, '#9fd8ee');
      CONTROLS.forEach((c, i) => text(c, W / 2, 330 + i * 34, 17, '#d8ecf6'));
      text('Amaç: kırmızı havalimanlarını ve radar sitesini yok et veya nakliyeyle ele geçir. İlk baskın yaklaşık 2:30\'da gelir.', W / 2, 460, 17, '#ffe27a');
      text('Cephanesi biten uçak en yakın dost havalimanına kendiliğinden döner, iner ve yeniler.', W / 2, 492, 17, '#ffe27a');
      text('Avcıda 2 füze, her uçakta top. Radar menzilindeki avcı +R alır. Dağlar yer radarını gölgeler, keşif uçağı aşar.', W / 2, 524, 17, '#ffe27a');
      text('Enter veya tıkla: BAŞLA', W / 2, H - 100, 30, '#fff', 'center', true);
    },
  },
  play: {
    update(dt: Loose) {
      if (pressed('KeyP') || pressed('Escape')) { scene = 'pause'; return; }
      updatePlay(dt);
    },
    draw() { drawWorld(); drawEdgeVignette(); drawHUD(state); },
  },
  pause: {
    update() { if (pressed('KeyP') || pressed('Escape')) scene = 'play'; },
    draw() { scenes.play.draw(); ctx.fillStyle = 'rgba(0,0,0,0.5)'; ctx.fillRect(0, 0, W, H); text('DURAKLATILDI', W / 2, H / 2 - 20, 56, '#fff', 'center', true); text('P veya Esc: devam', W / 2, H / 2 + 36, 24, '#ccc'); },
  },
  over: {
    update() { if (pressed('KeyR') || pressed('Enter')) { reset(); scene = 'play'; } },
    draw() {
      scenes.play.draw(); ctx.fillStyle = 'rgba(30,0,0,0.6)'; ctx.fillRect(0, 0, W, H);
      text(state.gained || 'YENİLGİ', W / 2, H / 2 - 40, 44, '#ff8a8a', 'center', true);
      text(`Süre ${fmtTime(state.t)}   Kaybedilen uçak ${state.lost}   Düşürülen ${state.kills}   Ele geçirilen ${state.captured}   Yok edilen ${state.destroyed}`, W / 2, H / 2 + 14, 20, '#fff');
      text('R veya Enter veya tıkla: bölümü baştan başlat', W / 2, H / 2 + 60, 24, '#ddd');
    },
  },
  results: {
    update() { if (pressed('Enter') || pressed('KeyR')) { reset(); scene = 'play'; } },
    draw() {
      scenes.play.draw(); ctx.fillStyle = 'rgba(0,20,10,0.6)'; ctx.fillRect(0, 0, W, H);
      text(state.gained || 'ZAFER', W / 2, H / 2 - 40, 44, '#9dffb0', 'center', true);
      text(`Süre ${fmtTime(state.t)}   Kaybedilen uçak ${state.lost}   Düşürülen ${state.kills}   Ele geçirilen ${state.captured}   Yok edilen ${state.destroyed}   Puan ${state.score}`, W / 2, H / 2 + 14, 20, '#fff');
      text('Enter veya tıkla: tekrar oyna', W / 2, H / 2 + 60, 24, '#ddd');
    },
  },
};

// ---- Loop: fixed step, frame time clamped ---------------------------------------------
function step() {
  if (pressed('KeyM')) { setMuted(!isMuted()); hit.delete('KeyM'); }
  scenes[scene].update(STEP); hit.clear();
}
let last: Loose, acc = 0, ALPHA = 1;
function tick() {
  const now = clock.now();
  acc += Math.min(now - last, 0.25); last = now;
  while (acc >= STEP) { step(); acc -= STEP; }
  ALPHA = acc / STEP;
  drawFrame();
}
function drawFrame() { scenes[scene].draw(); }
function frame() { tick(); requestAnimationFrame(frame); }
function timer() { if (document.visibilityState === 'visible' && clock.now() - last > 0.1) tick(); }

install({
  get scene() { return scene; },
  get state() { return state; },
  press(code) { hit.add(code); },
  hold(code, on) { on ? down.add(code) : down.delete(code); },
  get events() { return events; },
  step(n = 1, draw = true, alpha = 1) {
    for (let i = 0; i < n; i++) step();
    if (draw) { ALPHA = alpha; drawFrame(); }
  },
});

reset();
scene = params.get('scene') || 'title';
last = clock.now();
if (params.get('manual') === '1') drawFrame();
else { requestAnimationFrame(frame); setInterval(timer, 50); }
