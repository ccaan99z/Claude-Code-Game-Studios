// The game's entry: boots the first run, hooks the checks in and runs the fixed step and the frame loop.
// The rules are in src/game/, the drawing in src/render/, the scenes in scenes.ts, the input in controls.ts.
import { params, clock, install } from './hook';
import { down, hit, pressed } from './input';
import { isMuted, setMuted } from './audio';
import { events, state } from './game/state';
import { scene, setScene, startRun } from './scene';
import { scenes } from './scenes';
import './controls';

const STEP = 1 / 60;

// ---- Loop: fixed step, frame time clamped ---------------------------------------------
function step() {
  if (pressed('KeyM')) { setMuted(!isMuted()); hit.delete('KeyM'); }
  scenes[scene].update(STEP); hit.clear();
}
let last: number, acc = 0, ALPHA = 1;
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

startRun();
setScene(params.get('scene') || 'title');
last = clock.now();
if (params.get('manual') === '1') drawFrame();
else { requestAnimationFrame(frame); setInterval(timer, 50); }
