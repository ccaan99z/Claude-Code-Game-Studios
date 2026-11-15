# Grow record: gok-komuta

Started from commit `35d48c1` (tag `one-shot/gok-komuta`). The one-shot stays untouched in `prototypes/gok-komuta/`.

| Step | Result | Evidence |
|---|---|---|
| 1 Reference | exact yes: the one-shot's two same-seed runs match | `reference.tsv`, `reference-again.tsv`, `reference.png` |
| 2 Copy (still JavaScript) | match yes: the web project plays the same as the one-shot | `copy.tsv`, `copy.png` |
| 3 TypeScript, split by what the code does | match yes: same-seed run matches before and after; `tsc --noEmit` clean | `typescript.tsv`, `typescript.png` (looked at beside `reference.png`: the same frame) |
| 4 Rules under test | Vitest 6 of 6 pass (rng, soft level, hit chance, take-off slots, raid gap); Playwright 2 of 2 pass (boot, scripted run repeats with the same seed). One rule broken once (`raidGap`), the test failed, then restored | `tests/unit/rules.test.ts`, `tests/integration/boot.spec.ts` |
| 5 Record | `engine.name: Web` written; `npm run build`, `test-run.sh web` (`rule web:pass`, 8 of 8) and `npm run smoke` pass | this file |

## Layout

- `src/game/rules.ts`: seeded random, small maths, soft level, hit chance, take-off slots, raid gap (no browser in it)
- `src/config.ts`, `src/screen.ts`, `src/input.ts`, `src/audio.ts`: values, canvas, keys, sound
- `src/main.ts`: the state, the orders, combat, drawing and scenes (still one large file)
- `data/config.json`: every tuning value; `data/config-notes.md`: its notes

## Not assessed

Nothing in the five steps. What the same-seed run does not reach: right-click orders, bombing, troop drops, raids and the win and loss screens. The replay only presses keys, so a person's play covers those.

## Still `Loose`

`src/main.ts` uses the `Loose` alias (`any`) for the planes, points, missiles, effects and the state, and for most function parameters: typing them is still to do. `src/audio.ts` and `src/screen.ts` use it for a few parameters.
