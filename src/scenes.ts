// The scenes: what each one updates and draws, and the play scene's step.
import { W, H, ctx, clear, text } from './screen';
import { pressed } from './input';
import { fmtTime } from './game/rules';
import { TYPES, SIDE_NAME } from './game/map';
import { setCam } from './game/camera';
import { state } from './game/state';
import { drawPointArt, drawTerrain, drawWorld, drawEdgeVignette } from './render/world';
import { drawHUD } from './render/hud';
import { drawPlane } from './render/sprites';
import { playControls } from './controls';
import { stepSim } from './game/sim';
import { setScene, startPlay } from './scene';
import type { Loose } from './game/types';

const TITLE = 'GÖK KOMUTA';
const CONTROLS = [
  'Sol tık / sürükle: uçak seç     Sağ tık: emir (zemin = git, düşman = saldır, dost havalimanı = in)',
  'WASD / oklar / ekran kenarı: kaydır     Tekerlek: yakınlaştır     Mini harita: tıkla',
  '1 Avcı   2 Bombardıman   3 Keşif   4 Nakliye   Q Hepsi   R Üsse dön   Boşluk: kamerayı seçime götür   P: duraklat   M: ses',
];

/** Advances the play scene one step: the clock, the player's controls, then the simulation. */
function updatePlay(dt: number): void {
  state.t += dt;
  playControls(dt);
  const next = stepSim(dt);
  if (next) setScene(next);
}

export const scenes: Loose = {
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
      const z = 0.9; setCam({ x: 0, y: 0, z });
      const pa = { kind: 'air', ang: 0 }, pr = { kind: 'radar', ang: 0 };
      drawPointArt(pa, 880, 190, 0.8, 'blue', false, state.t); text('HAVALİMANI (DOST)', 880, 330, 15, '#fff', 'center', true);
      drawPointArt(pr, 1170, 190, 1.2, 'red', false, state.t); text('RADAR SİTESİ (DÜŞMAN)', 1170, 330, 15, '#fff', 'center', true);
      drawPointArt(pa, 880, 440, 0.8, 'red', true, state.t); text('HAVALİMANI (YIKIK)', 880, 580, 15, '#fff', 'center', true);
      setCam(state.cam);
    },
  },
  title: {
    update() { if (pressed('Enter') || pressed('Space')) startPlay(); },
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
      if (pressed('KeyP') || pressed('Escape')) { setScene('pause'); return; }
      updatePlay(dt);
    },
    draw() { drawWorld(); drawEdgeVignette(); drawHUD(state); },
  },
  pause: {
    update() { if (pressed('KeyP') || pressed('Escape')) setScene('play'); },
    draw() { scenes.play.draw(); ctx.fillStyle = 'rgba(0,0,0,0.5)'; ctx.fillRect(0, 0, W, H); text('DURAKLATILDI', W / 2, H / 2 - 20, 56, '#fff', 'center', true); text('P veya Esc: devam', W / 2, H / 2 + 36, 24, '#ccc'); },
  },
  over: {
    update() { if (pressed('KeyR') || pressed('Enter')) startPlay(); },
    draw() {
      scenes.play.draw(); ctx.fillStyle = 'rgba(30,0,0,0.6)'; ctx.fillRect(0, 0, W, H);
      text(state.gained || 'YENİLGİ', W / 2, H / 2 - 40, 44, '#ff8a8a', 'center', true);
      text(`Süre ${fmtTime(state.t)}   Kaybedilen uçak ${state.lost}   Düşürülen ${state.kills}   Ele geçirilen ${state.captured}   Yok edilen ${state.destroyed}`, W / 2, H / 2 + 14, 20, '#fff');
      text('R veya Enter veya tıkla: bölümü baştan başlat', W / 2, H / 2 + 60, 24, '#ddd');
    },
  },
  results: {
    update() { if (pressed('Enter') || pressed('KeyR')) startPlay(); },
    draw() {
      scenes.play.draw(); ctx.fillStyle = 'rgba(0,20,10,0.6)'; ctx.fillRect(0, 0, W, H);
      text(state.gained || 'ZAFER', W / 2, H / 2 - 40, 44, '#9dffb0', 'center', true);
      text(`Süre ${fmtTime(state.t)}   Kaybedilen uçak ${state.lost}   Düşürülen ${state.kills}   Ele geçirilen ${state.captured}   Yok edilen ${state.destroyed}   Puan ${state.score}`, W / 2, H / 2 + 14, 20, '#fff');
      text('Enter veya tıkla: tekrar oyna', W / 2, H / 2 + 60, 24, '#ddd');
    },
  },
};
