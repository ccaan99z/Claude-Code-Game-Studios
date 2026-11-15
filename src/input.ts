// Keys: held (down) and pressed this step (hit), as the fixed step reads them.
import { startAudio } from './audio';

export const down = new Set<string>(), hit = new Set<string>();
export const pressed = (code: string) => hit.has(code);
addEventListener('keydown', e => {
  startAudio();
  if (!e.repeat) { down.add(e.code); hit.add(e.code); }
  if (e.code === 'Space' || e.code.startsWith('Arrow')) e.preventDefault();
});
addEventListener('keyup', e => down.delete(e.code));
addEventListener('pointerdown', () => startAudio());
addEventListener('blur', () => down.clear());
/** The pointer: position on the canvas, whether it is over it, and the drag in progress (set by the mouse handlers). */
export const mouse: { x: number; y: number; in: boolean; moved: boolean; drag: { x0: number; y0: number; box: boolean } | null } = { x: 0, y: 0, in: false, moved: false, drag: null };
