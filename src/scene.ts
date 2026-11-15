// The current scene name and how a new run starts. The game state itself lives in src/game/state.ts.
import { SEED } from './config';
import { seedFrom } from './hook';
import { reset } from './game/state';
import { ensureTerrain } from './render/world';

/** The current scene: 'title', 'play', 'pause', 'over', 'results' or 'figures'. */
export let scene: string;
export function setScene(s: string): void { scene = s; }
/** Resets the game from the seed (?seed= or data/config.json's) and makes the terrain texture the first time. */
export function startRun(): void { reset(seedFrom(SEED)); ensureTerrain(); }
/** Starts a fresh run and goes to play. */
export function startPlay(): void { startRun(); scene = 'play'; }
