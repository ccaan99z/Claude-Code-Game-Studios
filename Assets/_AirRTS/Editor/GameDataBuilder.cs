using AirRTS.Data;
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
                Cost(d, 900, 2, 1); d.radius = 8;
            });
            Add(catalog, "air_attack_helo", "Saldırı helikopteri", "AH-1W", d =>
            {
                Air(d, MovementKind.Helicopter, hp: 160, ammo: 16, max: 60, min: 0, accel: 14, turn: 70, alt: 60);
                Weapon(d, sight: 1100, range: 700, damage: 30, cooldown: 3, TargetMask.Ground | TargetMask.Building);
                Cost(d, 650, 2, 1); d.radius = 7;
            });
            Add(catalog, "air_transport_helo", "Nakliye helikopteri", "Nakliye helikopteri", d =>
            {
                Air(d, MovementKind.Helicopter, hp: 140, ammo: 0, max: 55, min: 0, accel: 12, turn: 55, alt: 80);
                d.sightRange = 800; d.carriesSupply = true;
                Cost(d, 400, 2, 1); d.radius = 9;
            });
            Add(catalog, "air_recon", "Keşif uçağı", "Astra Kuzgun", d =>
            {
                Air(d, MovementKind.FixedWing, hp: 80, ammo: 0, max: 140, min: 60, accel: 25, turn: 24, alt: 600);
                d.sightRange = 2600;
                Cost(d, 500, 1, 1); d.radius = 8;
            });
            Add(catalog, "ground_command", "Komuta aracı", "M577", d =>
            {
                Ground(d, hp: 120, ammo: 0, speed: 18, accel: 5, turn: 70);
                d.sightRange = 900; d.canCapture = true;
                Cost(d, 300, 1, 1); d.radius = 5;
            });
            Add(catalog, "ground_supply", "İkmal kamyonu", "M35", d =>
            {
                Ground(d, hp: 80, ammo: 0, speed: 20, accel: 6, turn: 80);
                d.sightRange = 600; d.carriesSupply = true;
                Cost(d, 150, 1, 1); d.radius = 4.5f;
            });
            Add(catalog, "ground_builder", "İnşaat aracı", "İnşaat aracı", d =>
            {
                Ground(d, hp: 120, ammo: 0, speed: 14, accel: 4, turn: 60);
                d.sightRange = 600; d.canBuild = true;
                Cost(d, 250, 1, 1); d.radius = 5;
            });
            Add(catalog, "ground_apc", "Zırhlı personel taşıyıcı", "M113A2T", d =>
            {
                Ground(d, hp: 140, ammo: 40, speed: 20, accel: 6, turn: 75);
                Weapon(d, sight: 800, range: 500, damage: 8, cooldown: 1, TargetMask.Ground);
                Cost(d, 250, 1, 1); d.radius = 4.5f;
            });
            Add(catalog, "ground_tank", "Tank", "M60A3", d =>
            {
                Ground(d, hp: 300, ammo: 30, speed: 16, accel: 4, turn: 45);
                Weapon(d, sight: 900, range: 1000, damage: 40, cooldown: 4, TargetMask.Ground | TargetMask.Building);
                Cost(d, 500, 2, 1); d.radius = 5;
            });
            Add(catalog, "ground_aa", "Uçaksavar", "M42A1 Duster", d =>
            {
                Ground(d, hp: 150, ammo: 60, speed: 16, accel: 5, turn: 60);
                Weapon(d, sight: 1200, range: 1400, damage: 18, cooldown: 1, TargetMask.Air);
                Cost(d, 350, 1, 1); d.radius = 4.5f;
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
            AssetDatabase.SaveAssets();
            return catalog;
        }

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

        static void Cost(UnitDefinition d, int price, int capacity, int tech)
        {
            d.price = price; d.capacityCost = capacity; d.techLevel = tech;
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
