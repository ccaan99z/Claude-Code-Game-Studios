using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Data
{
    /// <summary>Where a structure may stand.</summary>
    public enum PlacementKind
    {
        /// <summary>Only on a matching airfield socket of the main base (GDD §5.1: planned airfield layout).</summary>
        Socket = 0,
        /// <summary>Anywhere suitable: dry, flat enough, free, inside own build area (GDD §5.1: support structures).</summary>
        Free = 1,
    }

    /// <summary>
    /// Design-time definition of one structure type (technical plan §3.1, GDD §5.2).
    /// Original abstract values, tunable without code changes. Runtime state (HP,
    /// progress, queue) lives in BuildingState.
    /// </summary>
    [CreateAssetMenu(menuName = "AirRTS/Building Definition", fileName = "Building_")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string id = "building";
        public string displayName = "Building";
        [Tooltip("GDD §5.2 category, for the HUD.")]
        public string category = "";

        [Header("Construction")]
        [Tooltip("Money paid when the site is placed (refunded if the site is cancelled). 0 = cannot be built by players.")]
        [Min(0)] public int cost = 500;
        [Tooltip("Seconds of work to finish.")]
        [Min(1)] public float buildTime = 30f;
        [Min(1)] public float maxHp = 500f;
        [Range(1, 3)] public int techLevel = 1;
        public PlacementKind placement = PlacementKind.Free;
        [Tooltip("Socket placement: the socket kind this structure fits (hq, runway, hangar, helipad, tower).")]
        public string socketKind = "";
        [Tooltip("Footprint in metres: x across, y along the structure's forward axis.")]
        public Vector2 footprint = new Vector2(30f, 30f);
        [Tooltip("Height of the grey-box model, m.")]
        [Min(0.2f)] public float height = 10f;

        [Header("Effects")]
        [Tooltip("Air army capacity this structure adds when complete (GDD §4.3: hangars).")]
        [Min(0)] public int airCapacity;
        [Tooltip("Ground army capacity this structure adds when complete (GDD §4.3: logistics).")]
        [Min(0)] public int groundCapacity;
        [Min(0)] public float sightRange = 600f;
        [Tooltip("Radar coverage radius, m (0 = no radar). Radar shows only anonymous pings (GDD §7).")]
        [Min(0)] public float radarRange;

        [Header("Weapon (defence structures)")]
        [Min(0)] public float attackRange;
        [Min(0)] public float damage;
        [Min(0.05f)] public float cooldown = 2f;
        public TargetMask targets = TargetMask.None;
        [Tooltip("Data format version written by the game data builder.")]
        [HideInInspector] public int dataVersion;
        [Min(0)] public int stockCapacity;
        [Tooltip("Unit types this structure can produce.")]
        public List<UnitDefinition> produces = new List<UnitDefinition>();

        /// <summary>True when the structure has a weapon (structures do not run out of ammo in the prototype).</summary>
        public bool IsArmed => damage > 0f && attackRange > 0f && targets != TargetMask.None;

        /// <summary>True when players may place it.</summary>
        public bool Buildable => cost > 0;

        /// <summary>True when it can produce <paramref name="unit"/>.</summary>
        public bool CanProduce(UnitDefinition unit) => unit != null && produces.Contains(unit);

        /// <summary>Data problems, or an empty string when the definition is usable.</summary>
        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(id)) return "empty id";
            if (footprint.x <= 0f || footprint.y <= 0f) return $"{id}: footprint must be positive";
            if (placement == PlacementKind.Socket && string.IsNullOrEmpty(socketKind)) return $"{id}: socket placement needs a socket kind";
            if (placement == PlacementKind.Free && !string.IsNullOrEmpty(socketKind)) return $"{id}: free placement has no socket kind";
            foreach (var u in produces) if (u == null) return $"{id}: empty produced unit";
            return "";
        }
    }
}
