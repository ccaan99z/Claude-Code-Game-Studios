# The values' notes

What `prototypes/gok-komuta/config.js` said beside its values, kept here because `data/config.json`
holds no comments. The values themselves are in `data/config.json`.

- `seed`: every gameplay random call reads rng(), seeded from this (or ?seed= in the address)

--- fleets (fixed, both sides) ---
- `fleetTransports`: blue only: carry troops that take a softened point

--- fighter (avcı) ---
- `fighterSpeed`: units/s
- `fighterTurn`: rad/s
--- bomber (bombardıman) ---
- `bomberAmmo`: bombs
--- scout (keşif) ---

--- transport (nakliye) ---
- `dropRange`: troops land when this close to a softened point
- `weakFrac`: bombs soften a point down to this share of its hp
- `takeoffInterval`: s between take-offs from one airfield

--- weapons ---
- `missilesPerPlane`: fighters carry this many air-to-air missiles (bombers, scouts, transports cannot)
- `gunRange`: forward cannon, short range
- `gunArc`: rad, half cone in front
- `gunDpsFighter`: hp/s on a plane in the cone
- `radarLockBonus`: extra missile hit chance inside own radar site range
- `fireRange`: missile launch range
- `fireArc`: rad, half cone in front
- `fireCooldown`: s between missiles
- `missileLife`: s
- `bomberGunDps`: hp/s on fighters near a bomber
- `bombDmg`: per bomb on a point

--- airfields, rearm, points ---
- `rearmTime`: s on the ground to refill ammo
- `healRate`: hp/s while landed
- `repairRate`: hp/s on a point not bombed for 10 s
- `aaRange`: airfield air defence
- `aaDps`: hp/s per enemy plane in range
- `sightRange`: every own plane sees this far

--- enemy raids ---
- `raidFirst`: s until the first raid (2:30)
- `raidInterval`: s between raids at the start
- `raidShrink`: s shorter every raid
- `raidWarning`: s of warning before launch
- `raidBombers0`: bombers in raid 1
- `raidFighters0`: fighters in raid 1
- `raidGrowBombers`: extra bombers per raid
- `defenderReserve`: red fighters kept home to scramble
- `scrambleRange`: blue plane this close to a red point
- `raidStationTime`: s raid fighters loiter at target
- `escortAhead`: px an escort fighter flies ahead of its bomber
- `escortSide`: px escorts fan out sideways from the bomber's line
- `escortGuard`: px around the bomber in which a detected blue plane counts as a threat to it
- `escortLeash`: px an escort may chase a threat away from its bomber before it comes back
- `redLoseContact`: s red keeps chasing a blue plane its radar/scouts no longer detect
- `raidWeakBias`: how strongly red prefers poorly defended points (0 = old random choice)
- `raidDefenseRadius`: px around a point in which blue fighters count as its defence
- `raidIsolationDist`: px to the nearest other blue airfield at which a point counts as fully isolated
- `raidRetakeBias`: extra weight (x) for blue points that were red at the start (a counter-attack)

--- camera / look ---
- `camSpeed`: screen px/s
- `iconScale`: plane silhouette size
