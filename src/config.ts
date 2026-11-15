// Every tuning value, from data/config.json: each with value, min, max and step.
// The tweak panel is on the dev server only: no build has it.
import data from '../data/config.json';

export interface Knob { value: number; min: number; max: number; step: number }
/** The values and their ranges; the tweak panel writes to window.CONFIG, so it points here too. */
export const CONFIG = data as unknown as Record<string, Knob>;
(window as unknown as { CONFIG: unknown }).CONFIG = CONFIG;
/** The seed (not a knob): data/config.json's top-level seed. */
export const SEED: number = (data as unknown as { seed: number }).seed;
/** Live read: tune.speed is CONFIG.speed.value. */
export const tune = new Proxy({} as Record<string, number>, { get: (_, k: string) => CONFIG[k].value });
if (import.meta.env.DEV) await import('./dev/tune');
