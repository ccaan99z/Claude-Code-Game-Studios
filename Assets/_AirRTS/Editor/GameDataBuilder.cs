using AirRTS.Data;
using AirRTS.Core;
using AirRTS.World;
using AirRTS.Units;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace AirRTS.EditorTools
{
    /// <summary>
    /// Creates the prototype's design data: the 10 unit definitions of GDD §6.2, the unit
    /// catalog and the sandbox scenario. Existing assets are kept as they are, so values a
    /// designer tuned in the Inspector survive a rebuild; delete an asset to regenerate it.
    /// All numbers are original abstract game values, not real vehicle data.
    /// </summary>
    public static class GameDataBuilder
    {
        public const string UnitDir = SandboxSceneBuilder.Root + "/Data/UnitDefinitions";
        public const string CatalogPath = UnitDir + "/UnitCatalog.asset";
        public const string ScenarioPath = SandboxSceneBuilder.Root + "/Data/Rules/SandboxScenario.asset";
        public const string BuildingDir = SandboxSceneBuilder.Root + "/Data/BuildingDefinitions";
        public const string BuildingCatalogPath = BuildingDir + "/BuildingCatalog.asset";
        public const string RulesPath = SandboxSceneBuilder.Root + "/Data/Rules/GameRules.asset";
        /// <summary>Version 2 (P0.3) added UnitDefinition.buildTime; version 3 adopted the balance table's build times.</summary>
        const int DataVersion = 5;

        [MenuItem("AirRTS/Data/Create Missing Game Data")]
        public static UnitCatalog Build()
        {
            EnsureFolder(UnitDir);
            var catalog = LoadOrCreate<UnitCatalog>(CatalogPath, out _);
            catalog.units.Clear();

            Add(catalog, "air_fighter", "Avcı uçağı", "F-16C / Astra Şahin", d =>
            {
                Air(d, MovementKind.FixedWing, hp: 120, ammo: 6, max: 160, min: 70, accel: 30, turn: 28, alt: 450);
                Weapon(d, sight: 1500, range: 900, damage: 45, cooldown: 4, TargetMask.Air);
                Cost(d, 900, 2, 2, 60); d.radius = 8;
            });
            Add(catalog, "air_attack_helo", "Saldırı helikopteri", "AH-1W", d =>
            {
                Air(d, MovementKind.Helicopter, hp: 160, ammo: 16, max: 60, min: 0, accel: 14, turn: 70, alt: 60);
                Weapon(d, sight: 1100, range: 700, damage: 30, cooldown: 3, TargetMask.Ground | TargetMask.Building);
                Cost(d, 650, 2, 2, 45); d.radius = 7;
            });
            Add(catalog, "air_transport_helo", "Nakliye helikopteri", "Nakliye helikopteri", d =>
            {
                Air(d, MovementKind.Helicopter, hp: 140, ammo: 0, max: 55, min: 0, accel: 12, turn: 55, alt: 80);
                d.sightRange = 800; d.carriesSupply = true;
                Cost(d, 400, 2, 1, 30); d.radius = 9;
            });
            Add(catalog, "air_recon", "Keşif uçağı", "Astra Kuzgun", d =>
            {
                Air(d, MovementKind.FixedWing, hp: 80, ammo: 0, max: 140, min: 60, accel: 25, turn: 24, alt: 600);
                d.sightRange = 2600;
                Cost(d, 500, 1, 1, 35); d.radius = 8;
            });
            Add(catalog, "ground_command", "Komuta aracı", "M577", d =>
            {
                Ground(d, hp: 120, ammo: 0, speed: 18, accel: 5, turn: 70);
                d.sightRange = 900; d.canCapture = true;
                Cost(d, 300, 1, 1, 25); d.radius = 5;
            });
            Add(catalog, "ground_supply", "İkmal kamyonu", "M35", d =>
            {
                Ground(d, hp: 80, ammo: 0, speed: 20, accel: 6, turn: 80);
                d.sightRange = 600; d.carriesSupply = true;
                Cost(d, 150, 1, 1, 12); d.radius = 4.5f;
            });
            Add(catalog, "ground_builder", "İnşaat aracı", "İnşaat aracı", d =>
            {
                Ground(d, hp: 120, ammo: 0, speed: 14, accel: 4, turn: 60);
                d.sightRange = 600; d.canBuild = true;
                Cost(d, 250, 1, 1, 20); d.radius = 5;
            });
            Add(catalog, "ground_apc", "Zırhlı personel taşıyıcı", "M113A2T", d =>
            {
                Ground(d, hp: 140, ammo: 40, speed: 20, accel: 6, turn: 75);
                Weapon(d, sight: 800, range: 500, damage: 8, cooldown: 1, TargetMask.Ground);
                Cost(d, 250, 1, 1, 18); d.radius = 4.5f;
            });
            Add(catalog, "ground_tank", "Tank", "M60A3", d =>
            {
                Ground(d, hp: 300, ammo: 30, speed: 16, accel: 4, turn: 45);
                Weapon(d, sight: 900, range: 1000, damage: 40, cooldown: 4, TargetMask.Ground | TargetMask.Building);
                Cost(d, 500, 2, 1, 36); d.radius = 5;
            });
            Add(catalog, "ground_aa", "Uçaksavar", "M42A1 Duster", d =>
            {
                Ground(d, hp: 150, ammo: 60, speed: 16, accel: 5, turn: 60);
                Weapon(d, sight: 1200, range: 1400, damage: 18, cooldown: 1, TargetMask.Air);
                Cost(d, 350, 1, 1, 25); d.radius = 4.5f;
            });
            EditorUtility.SetDirty(catalog);

            var scenario = LoadOrCreate<SandboxScenario>(ScenarioPath, out bool created);
            if (created || scenario.startingForces.Count == 0)
            {
                scenario.startingForces.Clear();
                // Offsets in metres from the start-area centre, towards the map centre is (+,+).
                Entry(scenario, catalog, "ground_command", 1, new Vector2(260, 120), Vector2.zero);
                Entry(scenario, catalog, "ground_builder", 1, new Vector2(200, -60), Vector2.zero);
                Entry(scenario, catalog, "ground_supply", 1, new Vector2(150, -120), Vector2.zero);
                Entry(scenario, catalog, "ground_tank", 3, new Vector2(320, 220), new Vector2(30, -30));
                Entry(scenario, catalog, "ground_apc", 2, new Vector2(260, 280), new Vector2(30, -30));
                Entry(scenario, catalog, "ground_aa", 1, new Vector2(120, 200), Vector2.zero);
                Entry(scenario, catalog, "air_attack_helo", 2, new Vector2(-120, 160), new Vector2(40, 0));
                Entry(scenario, catalog, "air_transport_helo", 1, new Vector2(-160, 80), Vector2.zero);
                Entry(scenario, catalog, "air_fighter", 2, new Vector2(0, 0), new Vector2(0, 220));
                Entry(scenario, catalog, "air_recon", 1, new Vector2(-300, -300), Vector2.zero);
                EditorUtility.SetDirty(scenario);
            }
            BuildBuildings(catalog);
            BuildRules();
            AssetDatabase.SaveAssets();
            return catalog;
        }

        /// <summary>The building catalog (created by <see cref="Build"/>).</summary>
        public static BuildingCatalog Buildings => AssetDatabase.LoadAssetAtPath<BuildingCatalog>(BuildingCatalogPath);
        /// <summary>The match rules (created by <see cref="Build"/>).</summary>
        public static GameRules Rules => AssetDatabase.LoadAssetAtPath<GameRules>(RulesPath);

        static void BuildBuildings(UnitCatalog units)
        {
            EnsureFolder(BuildingDir);
            var catalog = LoadOrCreate<BuildingCatalog>(BuildingCatalogPath, out _);
            catalog.buildings.Clear();
            // GDD §5.2 prototype list. cost 0 = placed by the scenario only.
            B(catalog, "command_center", "Ana komuta binası", "Merkez", 0, 60, 2500, PlacementKind.Socket, "hq", 40, 40, 24, 8, 16, units, "ground_builder");
            B(catalog, "runway", "Pist", "Havacılık", 0, 90, 3000, PlacementKind.Socket, "runway", 110, 720, 0.6f, 0, 0, units);
            B(catalog, "hangar", "Hangar", "Havacılık", 800, 40, 900, PlacementKind.Socket, "hangar", 50, 60, 18, 6, 0, units, "air_fighter", "air_recon");
            B(catalog, "helipad", "Helikopter pisti", "Havacılık", 400, 20, 500, PlacementKind.Socket, "helipad", 30, 30, 1, 0, 0, units, "air_attack_helo", "air_transport_helo");
            B(catalog, "control_tower", "Kontrol kulesi", "Havacılık", 600, 30, 600, PlacementKind.Socket, "tower", 12, 12, 30, 0, 0, units);
            B(catalog, "ground_factory", "Kara aracı fabrikası", "Üretim", 1500, 45, 1500, PlacementKind.Free, "", 60, 50, 16, 0, 0, units,
              "ground_command", "ground_supply", "ground_apc", "ground_tank", "ground_aa");
            B(catalog, "ammo_depot", "Mühimmat deposu", "Lojistik", 600, 25, 700, PlacementKind.Free, "", 30, 30, 8, 0, 0, units);
            B(catalog, "logistics_center", "Lojistik merkezi", "Lojistik", 900, 35, 1000, PlacementKind.Free, "", 50, 40, 12, 0, 10, units);
            B(catalog, "radar_station", "Radar istasyonu", "Savunma", 700, 30, 500, PlacementKind.Free, "", 20, 20, 25, 0, 0, units);
            B(catalog, "aa_site", "Hava savunma tesisi", "Savunma", 800, 30, 800, PlacementKind.Free, "", 25, 25, 6, 0, 0, units);
            B(catalog, "sector_control", "Stratejik nokta kontrol binası", "Bölge kontrolü", 500, 30, 800, PlacementKind.Free, "", 25, 25, 14, 0, 0, units);
            B(catalog, "airbase_parking_spot", "Uçak park yeri", "Havacılık", 300, 15, 300, PlacementKind.Socket, "parking", 32, 32, 1, 0, 0, units);
            B(catalog, "airbase_revetment", "Korumalı park", "Havacılık", 500, 25, 500, PlacementKind.Socket, "revetment", 32, 32, 4, 0, 0, units);
            B(catalog, "forward_airfield", "Küçük havalimanı", "İleri üs", 2500, 90, 2000, PlacementKind.Free, "", 80, 400, 0.6f, 0, 0, units);
            B(catalog, "logistics_outpost", "Lojistik karakolu", "İleri üs", 600, 30, 600, PlacementKind.Free, "", 30, 30, 8, 0, 0, units);
            EditorUtility.SetDirty(catalog);
        }

        static void B(BuildingCatalog catalog, string id, string name, string category, int cost, float time, float hp,
                      PlacementKind placement, string socket, float w, float l, float height, int air, int ground,
                      UnitCatalog units, params string[] produces)
        {
            var d = LoadOrCreate<BuildingDefinition>($"{BuildingDir}/Building_{id}.asset", out bool created);
            if (created)
            {
                d.id = id; d.displayName = name; d.category = category;
                d.cost = cost; d.buildTime = time; d.maxHp = hp;
                d.placement = placement; d.socketKind = socket;
                d.footprint = new Vector2(w, l); d.height = height;
                d.airCapacity = air; d.groundCapacity = ground;
                d.techLevel = id == "airbase_revetment" ? 3 : id == "forward_airfield" || id == "airbase_parking_spot" ? 2 : 1;
                d.produces.Clear();
                foreach (var p in produces) d.produces.Add(units.Get(p));
                EditorUtility.SetDirty(d);
            }
            if (created || d.dataVersion < 2)
            {
                // v2 (P0.4): sight, radar and defence weapons.
                d.sightRange = id switch { "command_center" => 1000f, "control_tower" => 1200f, "radar_station" => 800f, "aa_site" => 1200f, _ => 600f };
                d.radarRange = id switch { "command_center" => 1800f, "radar_station" => 4000f, _ => 0f };
                if (id == "aa_site") { d.attackRange = 1600f; d.damage = 20f; d.cooldown = 1f; d.targets = TargetMask.Air; }
                d.dataVersion = 2;
                EditorUtility.SetDirty(d);
            }
            if (created || d.dataVersion < 3)
            {
                d.stockCapacity = id switch
                {
                    "command_center" => 2000, "ammo_depot" => 1500, "logistics_center" => 1000,
                    "logistics_outpost" => 600, "forward_airfield" => 800, "helipad" => 200,
                    "runway" => 800, _ => 0
                };
                d.dataVersion = 3;
                EditorUtility.SetDirty(d);
            }
            catalog.buildings.Add(d);
        }

        public static SectorMap BuildSectors(MapDefinition map, ITerrainQuery terrain)
        {
            const string folder = SandboxSceneBuilder.Root + "/Data/Sectors";
            EnsureFolder(folder);
            var asset = LoadOrCreate<SectorMap>(folder + "/SectorMap.asset", out bool created);
            if (!created && asset.sectors.Count > 0) return asset;
            var sim = new Simulation(terrain, map);
            sim.SetupEconomy(Rules, Buildings);
            if (sim.Headquarters(0) == null || sim.Headquarters(1) == null)
                throw new System.InvalidOperationException("Sector build: base headquarters missing (map or rules not loaded).");
            var sectors = new System.Collections.Generic.List<SectorDefinition>();
            var path = new System.Collections.Generic.List<Vector3>();
            bool Valid(Vector2 p)
            {
                float h = terrain.GetHeight(p.x, p.y);
                if (h <= terrain.WaterLevel + 2) return false;
                foreach (var offset in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
                {
                    var sample = p + 20 * offset;
                    if (Mathf.Abs(h - terrain.GetHeight(sample.x, sample.y)) > 4) return false;
                }
                return GroundPathing.Plan(terrain, sim.Fords, map.startAreaA, p, path)
                    || GroundPathing.Plan(terrain, sim.Fords, map.GetStartArea(1), p, path);
            }

            void Pair(string id, string name, SectorKind kind, Vector2 point, int rate = 0)
            {
                bool home = kind == SectorKind.Base;
                if (!home)
                {
                    for (int i = 0; ; i++)
                    {
                        if (i > 900) throw new System.InvalidOperationException("No dry sector pair for " + id);
                        var p = point + 20 * Mathf.Sqrt(i) * new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f));
                        if (!Valid(p) || !Valid(map.Center * 2 - p)) continue;
                        if (id == "mine" && !GroundPathing.IsDry(terrain, map.startAreaA + new Vector2(260, 120), p)) continue;
                        point = p;
                        break;
                    }
                }
                for (int f = 0; f < 2; f++)
                    sectors.Add(new SectorDefinition {
                        id = id + f, displayName = name + (f == 0 ? " A" : " B"), kind = kind,
                        point = home ? sim.Headquarters(f).Area.Centre : f == 0 ? point : map.Center * 2 - point,
                        home = home ? f : -1, perMinute = rate
                    });
            }
            Pair("base", "Ana üs", SectorKind.Base, default);
            Pair("mine", "Maden", SectorKind.Economy, new Vector2(2450, 2150), 240);
            Pair("plant", "Sanayi", SectorKind.Economy, new Vector2(1250, 4350), 180);
            Pair("hub", "Lojistik", SectorKind.Logistics, new Vector2(2850, 3700));
            Pair("hill", "Zafer", SectorKind.Victory, new Vector2(4100, 2950), 10);
            Pair("strip", "Hava üssü", SectorKind.Airbase, new Vector2(2100, 5650));
            void Link(SectorDefinition a, SectorDefinition b)
            {
                if (!a.neighbours.Contains(b.id)) a.neighbours.Add(b.id);
                if (!b.neighbours.Contains(a.id)) b.neighbours.Add(a.id);
            }
            foreach (var a in sectors)
                foreach (var b in sectors.Where(x => x != a).OrderBy(x => (x.point - a.point).sqrMagnitude).Take(3))
                    Link(a, b);
            // Guarantee a connected backbone even after terrain adjustments.
            for (int i = 2; i < sectors.Count; i++) Link(sectors[i], sectors[i - 2]);
            Link(sectors[8], sectors[9]);
            asset.sectors = sectors;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        static void BuildRules()
        {
            var rules = LoadOrCreate<GameRules>(RulesPath, out bool created);
            if (created || rules.dataVersion < 1)
            {
                rules.captureSeconds = 20;
                rules.isolatedIncome = rules.controlBonus = rules.reinforcementTimeFactor = 0.5f;
                rules.ammoPrice = 2;
                rules.startingStock = 600;
                rules.resupplyRange = 80;
                rules.resupplyRate = 10;
                rules.reinforceRange = 300;
                rules.dataVersion = 1;
                EditorUtility.SetDirty(rules);
            }
            if (rules.dataVersion < 3)
            {
                rules.victoryPointTarget = 1000;
                if (rules.dataVersion == 2) rules.dataVersion = 3;
                EditorUtility.SetDirty(rules);
            }
            if (!created && rules.dataVersion >= 2 && rules.baseSockets.Count > 0) return;
            if (rules.dataVersion < 2)
            {
                rules.upgrades = GameRules.DefaultUpgrades();
                rules.airBonus = 4;
                rules.groundBonus = 8;
                rules.runwayOccupySeconds = 8;
                rules.taxiSpeed = 12;
            }
            if (rules.baseSockets.Count == 0)
            {
                // Local frame: x right, y towards the map centre. The runway runs along y.
                Socket(rules, "hq", new Vector2(-160, 160), new Vector2(40, 40), "command_center");
                Socket(rules, "runway", new Vector2(32, 0), new Vector2(110, 720), "runway");
                Socket(rules, "tower", new Vector2(130, 270), new Vector2(12, 12), "control_tower");
                for (int i = 0; i < 4; i++)
                    Socket(rules, "hangar", new Vector2(150, -230 + i * 80), new Vector2(50, 60), i == 0 ? "hangar" : "");
                Socket(rules, "helipad", new Vector2(-120, -130), new Vector2(30, 30), "helipad");
                Socket(rules, "helipad", new Vector2(-120, -60), new Vector2(30, 30), "");
            }
            Socket(rules, "parking", new Vector2(150, 100), new Vector2(32, 32), "");
            Socket(rules, "revetment", new Vector2(150, 165), new Vector2(32, 32), "");
            int hangars = 0;
            foreach (var s in rules.baseSockets)
            {
                if (s.kind == "hangar") s.techLevel = Mathf.Clamp(++hangars - 1, 1, 3);
                if (s.kind == "helipad" && string.IsNullOrEmpty(s.startingBuilding)) s.techLevel = 2;
                if (s.kind == "parking") s.techLevel = 2;
                if (s.kind == "revetment") s.techLevel = 3;
            }
            rules.dataVersion = 3;
            EditorUtility.SetDirty(rules);
        }

        static void Socket(GameRules r, string kind, Vector2 local, Vector2 size, string starting) =>
            r.baseSockets.Add(new GameRules.SocketDef { kind = kind, local = local, size = size, startingBuilding = starting });

        /// <summary>The scenario asset (created by <see cref="Build"/>).</summary>
        public static SandboxScenario Scenario => AssetDatabase.LoadAssetAtPath<SandboxScenario>(ScenarioPath);

        static void Add(UnitCatalog catalog, string id, string name, string reference, System.Action<UnitDefinition> setup)
        {
            var d = LoadOrCreate<UnitDefinition>($"{UnitDir}/Unit_{id}.asset", out bool created);
            if (created)
            {
                d.id = id;
                d.displayName = name;
                d.reference = reference;
                setup(d);
                d.cargoCapacity = id == "ground_supply" ? 300 : id == "air_transport_helo" ? 200 : 0;
                d.dataVersion = DataVersion;
                EditorUtility.SetDirty(d);
            }
            else if (d.dataVersion < DataVersion)
            {
                // Fill only the fields added since the asset was made; tuned values stay.
                var fresh = ScriptableObject.CreateInstance<UnitDefinition>();
                setup(fresh);
                // v2 added buildTime; v3 took the build times of design/balance/birim_dengesi.csv.
                if (d.dataVersion < 3) d.buildTime = fresh.buildTime;
                if (id == "air_fighter" || id == "air_attack_helo") d.techLevel = fresh.techLevel;
                if (d.dataVersion < 4)
                    d.cargoCapacity = id == "ground_supply" ? 300 : id == "air_transport_helo" ? 200 : 0;
                d.dataVersion = DataVersion;
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(d);
            }
            catalog.units.Add(d);
        }

        static void Air(UnitDefinition d, MovementKind kind, float hp, int ammo, float max, float min, float accel, float turn, float alt)
        {
            d.category = UnitCategory.Air; d.movementKind = kind;
            d.maxHp = hp; d.ammoCapacity = ammo;
            d.maxSpeed = max; d.minSpeed = min; d.acceleration = accel; d.turnRateDegrees = turn; d.cruiseAltitude = alt;
        }

        static void Ground(UnitDefinition d, float hp, int ammo, float speed, float accel, float turn)
        {
            d.category = UnitCategory.Ground; d.movementKind = MovementKind.Ground;
            d.maxHp = hp; d.ammoCapacity = ammo;
            d.maxSpeed = speed; d.minSpeed = 0; d.acceleration = accel; d.turnRateDegrees = turn; d.cruiseAltitude = 0;
        }

        static void Weapon(UnitDefinition d, float sight, float range, float damage, float cooldown, TargetMask targets)
        {
            d.sightRange = sight; d.attackRange = range; d.damage = damage; d.cooldown = cooldown; d.targets = targets;
        }

        static void Cost(UnitDefinition d, int price, int capacity, int tech, float buildTime)
        {
            d.price = price; d.capacityCost = capacity; d.techLevel = tech; d.buildTime = buildTime;
        }

        static void Entry(SandboxScenario s, UnitCatalog c, string id, int count, Vector2 offset, Vector2 spacing) =>
            s.startingForces.Add(new SandboxScenario.Entry { unit = c.Get(id), count = count, offset = offset, spacing = spacing });

        static T LoadOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            created = a == null;
            if (created)
            {
                a = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(a, path);
            }
            return a;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
