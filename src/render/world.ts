// Drawing the world: terrain texture, points, planes, fog of war, missiles and effects, the edge vignette.
import { tune } from '../config';
import { W, H, FONT, ctx, text } from '../screen';
import { clamp } from '../game/rules';
import { coastX } from '../game/terrain';
import { MS, WW, WH, TILT, POINT_DEFS, TNAME, GRID, RIVER_X } from '../game/map';
import { cam, sxOf, syOf, liftPx, iconSc } from '../game/camera';
import { state, isWeak } from '../game/state';
import { radarSupport } from '../game/sim';
import { COL, sideCol, drawPlane } from './sprites';
import type { Loose } from '../game/types';

/** The terrain texture, made once (world space). */
export let terr: Loose = null;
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
/** Makes the terrain texture on first use. */
export function ensureTerrain(): void { if (!terr) buildTerrain(); }

export function drawTerrain() {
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
export function drawPointArt(pt: Loose, px: Loose, py: Loose, z: Loose, owner: Loose, destroyed: Loose, tms: Loose) {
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
export function planeScreen(p: Loose) { return [sxOf(p.x), syOf(p.y) - liftPx(p)]; }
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

export function drawWorld() {
  const S = state; drawTerrain(); drawPoints(S); drawFog(S); drawPlanes(S); drawFx(S);
}
export function drawEdgeVignette() { const g = ctx.createRadialGradient(W / 2, H / 2, H * 0.55, W / 2, H / 2, H * 1.0); g.addColorStop(0, 'rgba(0,0,0,0)'); g.addColorStop(1, 'rgba(0,0,0,0.38)'); ctx.fillStyle = g; ctx.fillRect(0, 0, W, H); }
