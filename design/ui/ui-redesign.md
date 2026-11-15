# Gök Komuta — UI Redesign Spec ("Cam Kokpit / Komuta Konsolu")

Status: design proposal. Companion mockup: `design/ui/mockup.html` (screenshots in `production/qa/evidence/ui-design/`).
All player-facing text stays Turkish.

## 1. Goals

1. **Combat readability first.** In a fight the player needs, in order: what is hitting me (FÜZE!), what my selected squadron is doing (ammo / hp / stance), what orders are valid right now. Everything else is quiet.
2. **Less text, more state.** The static EMİRLER wall is replaced by a contextual hint strip; the status bar becomes compact chips. Numbers are paired with glyphs and colour, never colour alone (shape + label + colour, colour-blind safe).
3. **Modern glass-cockpit look.** Dark translucent glass panels, hairline borders, one accent colour per side, monospace tabular numerals, restrained motion. Original: no icons, fonts or layouts copied from any existing game.
4. **Map stays visible.** HUD hugs screen edges; centre and right-middle stay free. Target HUD coverage < 22 % of the screen at 1280x720.
5. **Extensible.** Slots exist for fuel/bingo, SAM/AWACS/tanker alerts and a deck screen (section 8).

## 2. Layout (reference 1280x720, logical px)

```
+------------------------------------------------------------------+
| [STATUS 12,10]  [RAID chip]      toasts (top-centre)     [MINIMAP 1044,12 224x152] |
|                                                                  |
|   (map, free)                                        (map, free) |
|                                                                  |
|                  [ GOAL line + HINT STRIP, y = H-118 ]           |
| [SQUADRON CARDS x8, x=12, y=H-80, 98x68, gap 6] [SELECTED PANEL x=W-342, w=330, bottom=H-12] |
+------------------------------------------------------------------+
```
- Safe margin 12 px. Anchors are relative to W/H (right = W-12, bottom = H-12). On wider screens the extra width is just free map; cards stay left, selected panel + minimap right. For heights above 900 apply UI scale `s = clamp(H/720, 1, 1.5)` to everything (margins included).
- `MM` (minimap rect in `game/camera`) becomes 224x152 at the top-right; input is already driven by `MM`, `ui.cards`, `ui.buttons`, so no input rewrite.
- The old right-hand button grid (1 AVCI / 2 BOMBA ...) is removed: cards + number keys already do it. Pause and mute become two 28x28 icon buttons at the end of the status bar (P, M).

## 3. Visual system

### Colour tokens (constants in a new `render/theme.ts`)
| Token | Value | Use |
|---|---|---|
| `glass` | rgba(9,17,27,0.74) | panel fill |
| `glassHi` | rgba(18,32,46,0.86) | hover / selected fill |
| `line` | rgba(150,205,235,0.22) | 1 px border |
| `lineHi` | rgba(150,205,235,0.55) | focus border |
| `text` | #E6F1F8 | primary |
| `dim` | #8CA2B3 | labels, secondary |
| `blue` | #4CC9FF | player, accent |
| `red` | #FF5A5F | enemy, danger |
| `neutral` | #9AA7B2 | unknown / neutral points |
| `warn` | #FFB547 | low ammo, RTB, caution |
| `ok` | #7BE495 | healthy, ready, rearm |
| `lime` | #D6FF6A | selection ring (kept: players know it) |

Red is reserved for enemy and imminent danger. Amber is never decoration. Glass alpha stays >= 0.7 so text keeps contrast over any terrain.

### Typography (web-safe, offline)
- Labels/text: `"Segoe UI", system-ui, -apple-system, Roboto, Arial, sans-serif`; 10.5 px caps labels semi-bold with +0.08em tracking.
- Numerals/timers/ammo: `ui-monospace, "Cascadia Mono", Consolas, "Courier New", monospace` (tabular, no jitter).
- Sizes: label 10.5, body 12.5, value 15, chip number 17, alert 26, title 76. Nothing the player must read is below 11 px.
- Canvas: cache `ctx.font` strings, extend `text()` with a font-family param.

### Panels
8 px radius, `glass` fill, 1 px `line` border, 1 px inner top highlight rgba(255,255,255,0.06), soft shadow only on large panels (skip on cards, perf). Section header = 10.5 px caps `dim` text with a 2 px accent tick.

### Iconography
Own vector glyphs via Path2D on a 16x16 grid, 1.5 px stroke: plane silhouettes (reuse `drawPlane` scaled), BVR missile = long dart (square pips), IR missile = dart with heat cone (round pips), flare = three falling arcs, chaff = dotted cloud, fuel = drop. Keycaps: 18x18 rounded rect, mono letter, `line` border. Shapes differ per ammo type so they are distinguishable without colour.

### Motion
- Panels never slide; only state changes animate: hover/select 120 ms ease-out, toast in 160 ms (8 px rise + fade), out 300 ms.
- Danger pulses at 2.5 Hz max (nothing above 3 Hz); `tune.reducedMotion` swaps pulses for static bright borders.
- Values tween 150 ms (hp bar, pips). Countdowns tick without animation. No HUD screen shake.

## 4. Components

### 4.1 Top status bar (top-left, one glass pill, 38 px)
Chips (tiny label over mono value, hairline separators): `SÜRE 02:46` | `PUAN 1 240` | `FİLO 8/8` (turns amber, then red as planes fall) | `NOKTA 3 · 3` (blue vs red counts) | pause (P) and mute (M) icon buttons.
Beside it a separate **raid chip**: `SONRAKİ BASKIN 01:28` with a draining 3 px bar. At <= 20 s border turns `warn`; once warned: red, `BASKIN GELİYOR 14 sn`, pulsing. Replaces the second 22 px panel.

### 4.2 Minimap (top-right, 224x152)
Keep content (terrain, radar rings, points, planes, ping, view rect). Changes: rounded `line` border; 16 px header `HARİTA` with legend dots (blue/red/neutral) explaining glyphs; planes 20 % larger; enemy contacts = red outlined chevron, last-known at 40 % alpha; incoming missile = small red dot + short trail and the border flashes red during FÜZE!; view rect 1 px white. Click/drag moves camera (existing).

### 4.3 Selected-unit panel (bottom-right, 330 wide, 120-180 tall)
Shown only with a selection; empty selection collapses to one line "Seçim yok — sürükle ya da 1-4".
Single unit: header `AVCI 1` + status chip (`DEVRİYE`, `SALDIRI`, `İNİŞE DÖN`); hp bar with mono `82/100`; rows:
- `BVR` radar missile pips `2/2`; `IR` heat-seeker pips `2/2` (amber at 0).
- `FLARE` and `CHAFF` count chips (`12`, `8`; amber <= 3, red 0).
- `DURUŞ` segmented `UZAK | YAKIN | SAVUN`, active = blue fill, key `T`. UZAK = engage at long range, prefer BVR; YAKIN = close in, IR/gun; SAVUN = stay near base/escort, fire on attackers only.
- `YAKIT` bar placeholder: dim, striped, label `yakında`, amber tick at 25 % (bingo). Slot reserved so fuel later changes no layout.
Type variants: bombers show `BOMBA` pips and no missile rows (rows absent, not greyed — matches the brief); scouts show radar radius; transports `BİRLİK dolu/boş`.
Multi-select: `AVCI ×4`, hp = lowest unit, ammo summed `7/8`, stance `KARIŞIK` if mixed; `T` sets all. Below: mini chips per unit (click = select only that unit).

### 4.4 Squadron cards (bottom-left, 98x68, gap 6)
Top-down icon, `AVCI 1`, status text (11 px) with a 3 px left state bar (colour readable without text), 4 px hp bar, ammo: fighters square BVR pips + round IR pips, bombers bar-pips, transports a troop dot. Badges: stance letter (`U`/`Y`/`S`) on fighters; key hint (`1`..`4`) on the first card of each type. Selected = lime 2 px ring + 3 px lift. Dead = hatch + `DÜŞTÜ`, not clickable. Hit = red border flash 300 ms. Out of ammo: amber `CEPHANE YOK`. Shift+click add/remove (existing). Beyond 8 planes (deck later) cards shrink to 80 px then wrap upward.

### 4.5 Contextual order hints (replace EMİRLER)
One centred strip above the cards, 30 px high, 1-3 chips (keycap/mouse glyph + verb + noun), recomputed per frame from `(selection types, hovered entity, flags)`. Toasts take the slot priority for 3 s.

| Selection | Hover | Chips |
|---|---|---|
| none | anything | `Sol tık` Seç · `Sürükle` Kutu seç · `1-4` Tip seç |
| any | ground | `Sağ tık` Git / devriye · `Boşluk` Kamera |
| fighter | enemy plane | `Sağ tık` SALDIR (+ target name, +R tag) · `T` Duruş: YAKIN · `F` Flare |
| fighter | friendly airfield | `Sağ tık` İn + ikmal |
| bomber | enemy point | `Sağ tık` BOMBALA (or "ZAYIF yap" if healthy; "Zayıf: nakliye gönder" if weak) |
| bomber | enemy plane | dimmed `Bombardıman havadaki hedefe saldıramaz` |
| transport | enemy point (weak) | `Sağ tık` Birlik indir · ele geçir |
| transport | enemy point (strong) | dimmed `Önce bombala (ZAYIF yap)` |
| scout | ground | `Sağ tık` Keşfe git |
| any | friendly airfield | `Sağ tık` İn, ikmal · `R` Üsse dön |

Hovered target gets an on-map bracket and name tag matching the chip. Invalid orders show a dimmed explaining chip instead of failing silently. The early tutorial hints (`f.ordered`, `f.a2seen`, ...) become a one-line **AMAÇ** goal chip above the strip, auto-hiding when all flags are set.

### 4.6 Alerts and toasts
Stack at top-centre under the status bar (y = 62), max 3, newest first, 4 s life (6 s danger). Each: 3 px left bar in type colour, glyph, 13 px bold title, 12 px dim detail. Click centres camera on `x,y`.
- **FÜZE!** (highest priority, never queued): red banner `FÜZE!` 26 px with target plane (`AVCI 2`), time to impact `4.2 sn`, bearing arrow to the shooter, label `RADAR FÜZESİ` (chaff counters) or `IR FÜZE` (flares counter). Plus: pulsing red edge vignette (2.5 Hz), threatened card flashes, minimap border red, repeating beep (audio exists). Hint strip switches to `F` Flare · `C` Chaff · `Sağ tık` Kaç.
- **BASKIN**: amber `BASKIN YAKLAŞIYOR 20 sn`, red on arrival, bearing arrow, minimap ping (existing `S.ping`).
- **CEPHANE BİTTİ**: amber `AVCI 3: cephane bitti, üsse dönüyor`.
- **Info** (blue): point captured/destroyed, `+1 DÜŞÜRÜLDÜ`; plane lost (red).

### 4.7 Title screen
Terrain darkened 70 % with slow drift. Left glass sheet: wordmark `GÖK KOMUTA` (76 px, tracked 0.12em, blue underline), one-sentence tagline, primary `BAŞLA` (Enter/click, 220x52 blue fill), ghost buttons `NASIL OYNANIR` (controls overlay), later `FİLO SEÇ`. Controls move to a keycap legend card on the right (Seçim, Emir, Kamera, 1-4, Q, R, T, F, C, P, M). The three yellow paragraphs shrink to one `AMAÇ` line and one `İPUCU` line. Blue fighter vs red bomber sprites flank the wordmark. Footer: version, `M` ses.

### 4.8 Results, game-over, pause
Victory `ZAFER` in `ok`, defeat `YENİLGİ` in `red`; map dimmed 60 %. Centre card (560 wide): headline, reason line (`state.gained`), 2x3 stat grid (SÜRE, PUAN, DÜŞÜRÜLEN, KAYBEDİLEN, ELE GEÇİRİLEN, YOK EDİLEN) with 28 px mono values counting up over 0.8 s (any key skips), optional rank medal (formula is a balance decision), buttons `TEKRAR OYNA` (Enter/R) and `ANA MENÜ` (Esc). Game-over adds a cause line (`Havalimanı kaybedildi`, `Tüm uçaklar düştü`), no rank. Pause: dim 50 %, card `DURAKLATILDI` with `DEVAM (P)`, `YENİDEN BAŞLAT`, `SES (M)`.

## 5. Keyboard / mouse
Existing: LMB select/drag-box, Shift add/remove, RMB order, WASD/arrows/edge pan, wheel zoom, minimap click, `1-4` type, `Q` all, `R` return to base, `Space` camera to selection, `P`/Esc pause, `M` mute.
Proposed: `T` cycle stance (UZAK -> YAKIN -> SAVUN; Shift+T back), `F` flare, `C` chaff, `Tab` cycle plane within selection type (optional), `H` toggle hint strip, `F1` / `?` controls overlay. Control groups (`Ctrl+1..9`) are later. All keycaps in the UI come from one key table (`ui/keys.ts`) so UI text and input never drift.

## 6. Data contract
Existing: `S.t`, `S.score`, plane `type,num,mode,hp,ammo,troops`, `S.raid.nextAt/warned`, `S.sel`, `S.flags`.
New (gameplay agents): `bvr`, `ir` (split of `msl`), `flares`, `chaff`, `stance: 'far'|'near'|'defend'`, `fuel/fuelMax` (render nothing while undefined), `S.toasts[]` `{kind,text,sub?,x?,y?,ttl,prio}` replacing single `S.alert`, `S.threats[]` `{targetId, kind:'bvr'|'ir', eta, bearing}`.
Hints = pure function `hintsFor(selection, hovered, flags) -> {key,label,enabled}[]`, unit-testable in `tests/`.

## 7. Canvas vs DOM
All in-game HUD is doable in Canvas 2D (rounded rects, Path2D icons, mono text, tweens). Keeping it on canvas means one render loop, one coordinate system, the existing `ui.cards/ui.buttons` hit tables, and no DOM/canvas event conflicts. Costs: manual layout, no focus/tab order, DPR scaling needed for crisp 11 px text.
DOM is easier for: title, results, pause, controls overlay and the future deck screen (real buttons, focus, lists, scrolling, CSS transitions).
**Recommendation (hybrid):** HUD on canvas; menu scenes as a DOM overlay `<div id="ui">` above the canvas shown/hidden by `setScene`, reusing `mockup.html` CSS nearly verbatim. If zero DOM is preferred, a `drawCard/drawButton/drawKeycap` kit makes the menus feasible on canvas; the cost is layout code and no focus handling.
Canvas details: back the canvas at `W*dpr` and `ctx.scale(dpr,dpr)`; pre-render static chrome offscreen keyed by size; no per-card `shadowBlur`.

## 8. Roadmap slots
- Fuel/bingo: `YAKIT` row + card amber tick + toast `BİNGO: AVCI 2` + auto-RTB.
- SAM: red threat ring on map/minimap, `SAM TEHDİDİ` alert, hint `Sağ tık` = bombala.
- Airfield damage: point hp mini-bar, toast `HAVALİMANI HASARLI`.
- AWACS / tanker: same card layout; AWACS wide cyan radar ring; tanker hint `Sağ tık` = yakıt ikmali.
- Deck selection: DOM screen, available aircraft cards | 8-slot deck with budget bar, same card chrome, `BAŞLA` / `GERİ`.

## 9. Implementation plan
1. **Theme kit** — new `src/render/theme.ts` (~80 lines): tokens, fonts, `roundRect`, `glassPanel`, `keycap`, `chip`, `pips`, `bar`; move `panel()`/`button()` in `hud.ts` onto it. Visual only.
2. **Status bar, raid chip, minimap restyle** — `hud.ts`, MM rect in `game/camera.ts`; remove right button panel; pause/mute icon buttons into `ui.buttons`.
3. **Squadron cards v2** — `hud.ts`; badges, hatch, state bar, BVR/IR pips (fallback to `msl`).
4. **Selected-unit panel** — `hud.ts`; rows by type, stance segments (`ui.buttons`), fuel placeholder; keys `T/F/C` in `controls.ts`. Blocked on new plane fields.
5. **Hint engine** — new `src/ui/hints.ts` + tests; hovered-entity detection in `controls.ts` (reuse `planeScreen`, point picking from `issueCommand`); delete EMİRLER block; tutorial flags -> goal chip.
6. **Toasts + FÜZE!** — `game/state.ts` (`toasts`, `threats`), `hud.ts` draw, vignette in `render/world.ts` `drawEdgeVignette`, missile/sim code pushes toasts; replace `S.alert` writers.
7. **Menu scenes** — `scenes.ts`, new `src/ui/menus.ts` + overlay markup/CSS in `index.html`: title, results, over, pause.
8. **Polish** — reduced-motion flag, DPR sharpness, 1920x1080 scale check, screenshots of every screen into `production/qa/evidence/`.
Files: `src/render/hud.ts` (93 -> ~400 lines; split into `hud/status.ts`, `cards.ts`, `panel.ts`, `hints.ts`), `src/scenes.ts`, `src/controls.ts`, `src/render/world.ts`, `src/game/state.ts`, `src/config`/`data` (toast timings, stance names), `index.html`.
Size: about 3-4 focused days for one UI programmer (steps 1-5 ~2 days, toasts 0.5, menus 1, polish 0.5). Steps 4 and 6 depend on the missile/countermeasure/stance fields; the rest can start now with placeholders.
