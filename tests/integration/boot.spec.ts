// Playwright: the single-file build opened from disk, driven through the
// game-state hook (src/hook.ts). npm run smoke runs only the @boot test.
import { expect, test, type Page } from '@playwright/test';
import { pathToFileURL } from 'node:url';
import { resolve } from 'node:path';

const build = (query: string): string => `${pathToFileURL(resolve('dist-single/index.html')).href}?${query}`;

/** Opens the build and collects every page error and console error. */
async function open(page: Page, query: string): Promise<string[]> {
  const errors: string[] = [];
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
  await page.goto(build(query));
  // Until the game installs its hook, window.game is the canvas, so wait for the hook itself.
  await expect.poll(() => page.evaluate(() => typeof window.game?.step)).toBe('function');
  return errors;
}

test('boots to the title screen with no errors @boot', async ({ page }) => {
  const errors = await open(page, 'manual=1');
  expect(await page.evaluate(() => window.game!.scene)).toBe('title');
  const size = await page.locator('#game').boundingBox();
  expect(size && size.width > 0 && size.height > 0).toBe(true);
  expect(errors).toEqual([]);
});

test('a scripted run reaches play with 8 blue planes, and the same seed repeats it exactly', async ({ page }) => {
  // ?manual=1 stops the loop, so only step() moves the game: one mechanism, no fake clock.
  async function run(): Promise<{ scene: string; blue: number; t: number }> {
    await open(page, 'manual=1&seed=7');
    return page.evaluate(() => {
      const g = window.game!;
      g.press('Enter'); g.step();
      g.press('Digit4'); g.step(60); g.press('Digit1'); g.step(120);
      const s = g.state as { t: number; planes: { side: string; dead: boolean }[] };
      return { scene: g.scene, blue: s.planes.filter(p => p.side === 'blue' && !p.dead).length, t: s.t };
    });
  }
  const first = await run();
  expect(first.scene).toBe('play');
  expect(first.blue).toBe(8);
  expect(first.t).toBeGreaterThan(2);
  expect(await run()).toEqual(first);
});

test('a red raid flies escorted: every escort fighter stays near a bomber', async ({ page }, info) => {
  await open(page, 'manual=1&seed=7');
  const res = await page.evaluate(() => {
    type P = { id: number; side: string; type: string; dead: boolean; x: number; y: number; alt: number; escort: number | null; mode: string };
    const g = window.game!;
    g.press('Enter'); g.step();
    g.press('Digit4'); g.step(5); g.press('Digit1'); g.step(5);
    const S = g.state as { t: number; planes: P[] };
    let maxFar = 0, seen = 0, shot = false;
    for (let i = 0; i < 20000 && S.t < 400; i++) {
      g.step(1, false);
      const air = S.planes.filter(p => !p.dead && p.side === 'red' && p.alt > 0.8);
      for (const e of air.filter(p => p.type === 'fighter' && p.escort != null)) {
        const b = S.planes.find(p => p.id === e.escort && !p.dead && p.alt > 0.8 && p.mode === 'bomb');
        if (!b) continue;
        seen++; maxFar = Math.max(maxFar, Math.hypot(e.x - b.x, e.y - b.y));
      }
      if (!shot && seen > 40) { shot = true; g.step(1, true); }
    }
    return { seen, maxFar, t: S.t };
  });
  info.annotations.push({ type: 'escort', description: JSON.stringify(res) });
  expect(res.seen).toBeGreaterThan(0);
  expect(res.maxFar).toBeLessThan(900);
});
