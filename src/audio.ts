// Sound through Web Audio: a gain for the volume and the mute, and one tone helper.
import { tune } from './config';
import type { Loose } from './game/types';

let audio: { ac: AudioContext; out: GainNode } | null = null, muted = false;
/** True when the sound is switched off (M). */
export const isMuted = (): boolean => muted;
export function startAudio(): void {
  if (!audio) {
    const ac = window.GAME_AUDIO || new AudioContext();
    const out = ac.createGain(); out.gain.value = muted ? 0 : tune.volume;
    out.connect(ac.destination); audio = { ac, out };
  }
  if (audio.ac.state === 'suspended') audio.ac.resume();
}
export function setMuted(m: boolean): void { muted = m; if (audio) audio.out.gain.value = m ? 0 : tune.volume; }
addEventListener('tune', () => setMuted(muted));
export function tone(freq: Loose, dur: Loose, type: OscillatorType = 'square', vol = 0.3, slide = 0) {
  if (!audio || muted) return;
  const t = audio.ac.currentTime, o = audio.ac.createOscillator(), g = audio.ac.createGain();
  o.type = type; o.frequency.setValueAtTime(freq, t);
  if (slide) o.frequency.exponentialRampToValueAtTime(Math.max(20, freq + slide), t + dur);
  g.gain.setValueAtTime(vol, t); g.gain.exponentialRampToValueAtTime(0.001, t + dur);
  o.connect(g).connect(audio.out); o.start(t); o.stop(t + dur);
}
