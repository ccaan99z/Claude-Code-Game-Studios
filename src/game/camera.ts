// The camera and the minimap rectangle: the world-to-screen projection used by drawing, orders and input.
import { tune } from '../config';
import { W, H } from '../screen';
import { clamp } from './rules';
import { WW, WH, TILT } from './map';
import type { Loose } from './types';

export let cam: Loose;
/** Replaces the camera (a new game, or a scene that draws with its own). */
export function setCam(c: Loose): void { cam = c; }
export const sxOf = (wx: Loose) => (wx - cam.x) * cam.z + W / 2;
export const syOf = (wy: Loose) => (wy - cam.y) * cam.z * TILT + H / 2;
export const toWorld = (px: Loose, py: Loose) => ({ x: (px - W / 2) / cam.z + cam.x, y: (py - H / 2) / (cam.z * TILT) + cam.y });
export function clampCam() {
  const hw = W / 2 / cam.z, hh = H / 2 / (cam.z * TILT);
  cam.x = WW <= hw * 2 ? WW / 2 : clamp(cam.x, hw, WW - hw);
  cam.y = WH <= hh * 2 ? WH / 2 : clamp(cam.y, hh, WH - hh);
}
export const iconSc = () => tune.iconScale * (0.55 + cam.z * 0.8);
export const liftPx = (p: Loose) => p.alt * (8 + 26 * tune[p.type + 'Height']) * (0.6 + cam.z * 0.6);
export const MM = { x: W - 250, y: 10, w: 240, h: 180 };
