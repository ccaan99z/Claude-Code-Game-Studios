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
