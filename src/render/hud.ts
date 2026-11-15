// Drawing the interface: panels and buttons, the minimap, the roster cards, hints and the selection box.
import { tune } from '../config';
import { W, H, ctx, text } from '../screen';
import { isMuted } from '../audio';
import { mouse } from '../input';
import { clamp, fmtTime } from '../game/rules';
import { WW, WH, TNAME, tp } from '../game/map';
import { MM, toWorld } from '../game/camera';
import { alive } from '../game/state';
import { COL, sideCol, drawPlane } from './sprites';
import { terr } from './world';
import type { Loose } from '../game/types';

/** The clickable cards and buttons of the frame just drawn; the mouse handlers read them. */
export let ui: Loose = { cards: [], buttons: [] };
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
export function drawHUD(S: Loose) {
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
