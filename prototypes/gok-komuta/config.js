// PROTOTYPE - NOT FOR PRODUCTION
// Question: Radar menziline göre gör-ve-vur, cephane ve nakliyeyle birlik indirme, 10 dakikada keyifli bir komuta hissi veriyor mu?
// Date: 2026-11-15
// Every tuning value lives here, each with value, min, max and step. The game reads them live
// through tune.<name> (index.html); the tweak panel, an add-on, writes them back here.
// Units: world units (map is 3200 x 2400), seconds, hit points.
window.CONFIG = {
  seed: 1, // every gameplay random call reads rng(), seeded from this (or ?seed= in the address)
  volume: { value: 0.5, min: 0, max: 1, step: 0.05 },

  // --- fleets (fixed, both sides) ---
  fleetFighters: { value: 4, min: 1, max: 8, step: 1 },
  fleetBombers: { value: 2, min: 0, max: 6, step: 1 },
  fleetScouts: { value: 1, min: 0, max: 4, step: 1 },
  fleetTransports: { value: 1, min: 0, max: 4, step: 1 },     // blue only: carry troops that take a softened point

  // --- fighter (avcı) ---
  fighterSpeed: { value: 150, min: 80, max: 300, step: 5 },   // units/s
  fighterTurn: { value: 2.6, min: 0.8, max: 5, step: 0.1 },    // rad/s
  fighterHp: { value: 4, min: 1, max: 12, step: 0.5 },
  // --- bomber (bombardıman) ---
  bomberSpeed: { value: 95, min: 50, max: 220, step: 5 },
  bomberTurn: { value: 1.3, min: 0.5, max: 3, step: 0.1 },
  bomberHp: { value: 6, min: 1, max: 16, step: 0.5 },
  bomberAmmo: { value: 4, min: 1, max: 12, step: 1 },          // bombs
  // --- scout (keşif) ---
  scoutSpeed: { value: 190, min: 100, max: 350, step: 5 },
  scoutTurn: { value: 2.2, min: 0.8, max: 5, step: 0.1 },
  scoutHp: { value: 3, min: 1, max: 10, step: 0.5 },

  // --- transport (nakliye) ---
  transportSpeed: { value: 105, min: 40, max: 200, step: 5 },
  transportTurn: { value: 1.6, min: 0.5, max: 3, step: 0.1 },
  transportHp: { value: 4, min: 1, max: 12, step: 0.5 },
  dropRange: { value: 70, min: 30, max: 150, step: 5 },        // troops land when this close to a softened point
  weakFrac: { value: 0.3, min: 0.1, max: 0.6, step: 0.05 },    // bombs soften a point down to this share of its hp
  takeoffInterval: { value: 4, min: 0.5, max: 15, step: 0.5 }, // s between take-offs from one airfield

  // --- weapons ---
  missilesPerPlane: { value: 2, min: 1, max: 6, step: 1 },     // fighters carry this many air-to-air missiles (bombers, scouts, transports cannot)
  gunRange: { value: 95, min: 40, max: 200, step: 5 },         // forward cannon, short range
  gunArc: { value: 0.35, min: 0.1, max: 0.8, step: 0.05 },     // rad, half cone in front
  gunDpsFighter: { value: 1.1, min: 0, max: 4, step: 0.05 },   // hp/s on a plane in the cone
  gunDpsBomber: { value: 0.2, min: 0, max: 4, step: 0.05 },
  gunDpsScout: { value: 0.25, min: 0, max: 4, step: 0.05 },
  gunDpsTransport: { value: 0.2, min: 0, max: 4, step: 0.05 },
  radarLockBonus: { value: 0.18, min: 0, max: 0.28, step: 0.02 }, // extra missile hit chance inside own radar site range
  fireRange: { value: 230, min: 100, max: 500, step: 10 },     // missile launch range
  fireArc: { value: 0.6, min: 0.2, max: 1.5, step: 0.05 },     // rad, half cone in front
  fireCooldown: { value: 1.3, min: 0.3, max: 4, step: 0.1 },   // s between missiles
  missileSpeed: { value: 380, min: 200, max: 700, step: 10 },
  missileLife: { value: 3.2, min: 1, max: 6, step: 0.1 },      // s
  missileHitChance: { value: 0.72, min: 0.2, max: 1, step: 0.02 },
  missileDmgFighter: { value: 1.5, min: 0.5, max: 6, step: 0.1 },
  missileDmgBomber: { value: 2.5, min: 0.5, max: 6, step: 0.1 },
  missileDmgScout: { value: 3, min: 0.5, max: 6, step: 0.1 },
  bomberGunRange: { value: 130, min: 40, max: 300, step: 10 },
  bomberGunDps: { value: 0.35, min: 0, max: 2, step: 0.05 },   // hp/s on fighters near a bomber
  bombDmg: { value: 30, min: 5, max: 100, step: 1 },           // per bomb on a point
  bombCooldown: { value: 0.45, min: 0.1, max: 2, step: 0.05 },
  bombDropRange: { value: 55, min: 20, max: 120, step: 5 },

  // --- airfields, rearm, points ---
  rearmTime: { value: 10, min: 1, max: 30, step: 1 },           // s on the ground to refill ammo
  healRate: { value: 0.5, min: 0, max: 3, step: 0.1 },         // hp/s while landed
  airfieldHp: { value: 200, min: 50, max: 600, step: 10 },
  radarHp: { value: 100, min: 30, max: 400, step: 10 },
  repairRate: { value: 1.5, min: 0, max: 10, step: 0.5 },      // hp/s on a point not bombed for 10 s
  aaRange: { value: 150, min: 50, max: 300, step: 10 },        // airfield air defence
  aaDps: { value: 0.3, min: 0, max: 2, step: 0.05 },           // hp/s per enemy plane in range
  radarRangeAirfield: { value: 380, min: 150, max: 800, step: 10 },
  radarRangeSite: { value: 650, min: 250, max: 1200, step: 10 },
  radarRangeScout: { value: 900, min: 150, max: 1400, step: 10 },
  sightRange: { value: 210, min: 80, max: 500, step: 10 },     // every own plane sees this far

  // --- enemy raids ---
  raidFirst: { value: 150, min: 30, max: 400, step: 5 },       // s until the first raid (2:30)
  raidInterval: { value: 105, min: 30, max: 240, step: 5 },    // s between raids at the start
  raidShrink: { value: 10, min: 0, max: 40, step: 1 },         // s shorter every raid
  raidMinInterval: { value: 55, min: 20, max: 200, step: 5 },
  raidWarning: { value: 12, min: 3, max: 40, step: 1 },        // s of warning before launch
  raidBombers0: { value: 1, min: 0, max: 3, step: 1 },         // bombers in raid 1
  raidFighters0: { value: 2, min: 0, max: 6, step: 1 },        // fighters in raid 1
  raidGrowBombers: { value: 0.5, min: 0, max: 2, step: 0.25 }, // extra bombers per raid
  raidGrowFighters: { value: 0.75, min: 0, max: 2, step: 0.25 },
  defenderReserve: { value: 2, min: 0, max: 6, step: 1 },      // red fighters kept home to scramble
  scrambleRange: { value: 450, min: 150, max: 900, step: 10 }, // blue plane this close to a red point
  raidStationTime: { value: 30, min: 5, max: 90, step: 5 },    // s raid fighters loiter at target

  // --- camera / look ---
  camSpeed: { value: 620, min: 200, max: 1200, step: 20 },     // screen px/s
  zoomStart: { value: 0.62, min: 0.4, max: 1.3, step: 0.02 },
  iconScale: { value: 1.25, min: 0.6, max: 2.5, step: 0.05 },  // plane silhouette size
};
