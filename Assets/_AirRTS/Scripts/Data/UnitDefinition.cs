using System;
using UnityEngine;

namespace AirRTS.Data
{
    /// <summary>What kind of thing an entity is, for targeting and capacity.</summary>
    public enum UnitCategory { Ground = 0, Air = 1, Building = 2 }

    /// <summary>Which movement model drives a unit.</summary>
    public enum MovementKind { None = 0, Ground = 1, Helicopter = 2, FixedWing = 3 }

    /// <summary>Categories a weapon may engage.</summary>
    [Flags]
    public enum TargetMask { None = 0, Ground = 1, Air = 2, Building = 4 }

    /// <summary>
    /// Design-time definition of one unit type (technical plan §3.1). All numbers are
    /// original, abstract game parameters (GDD §6.2), tunable without code changes.
    /// Runtime values (current HP, ammo, position, orders) live in UnitState.
    /// </summary>
    [CreateAssetMenu(menuName = "AirRTS/Unit Definition", fileName = "Unit_")]
    public sealed class UnitDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string id = "unit";
        public string displayName = "Unit";
        [Tooltip("Visual and category reference from the unit list (not real performance data).")]
        public string reference = "";
        public UnitCategory category = UnitCategory.Ground;
        public MovementKind movementKind = MovementKind.Ground;

        [Header("Durability and ammo")]
        [Min(1)] public float maxHp = 100f;
        [Min(0)] public int ammoCapacity = 20;

        [Header("Economy")]
        [Min(0)] public int price = 100;
        [Min(0)] public int capacityCost = 1;
        [Range(1, 3)] public int techLevel = 1;
        [Tooltip("Seconds a production structure needs for one unit.")]
        [Min(0)] public float buildTime = 20f;
        [Tooltip("Data format version written by the game data builder (lets it fill fields added later).")]
        [HideInInspector] public int dataVersion;
        [Min(0)] public int cargoCapacity;

        [Header("Movement")]
        [Tooltip("Top speed, m/s.")]
        [Min(0)] public float maxSpeed = 12f;
        [Tooltip("Fixed-wing only: the aircraft never flies slower than this while airborne, m/s.")]
        [Min(0)] public float minSpeed = 0f;
        [Tooltip("m/s per second.")]
        [Min(0.1f)] public float acceleration = 6f;
        [Tooltip("Heading change limit, degrees per second.")]
        [Min(1)] public float turnRateDegrees = 90f;
        [Tooltip("Air units: height above the ground while flying, m.")]
        [Min(0)] public float cruiseAltitude = 0f;

        [Header("Combat (used from P0.4)")]
        [Min(0)] public float sightRange = 600f;
        [Min(0)] public float attackRange = 0f;
        [Min(0)] public float damage = 0f;
        [Tooltip("Seconds between shots.")]
        [Min(0.05f)] public float cooldown = 2f;
        public TargetMask targets = TargetMask.None;

        [Header("Roles")]
        [Tooltip("May capture sector control points (GDD §3.2: the M577 command unit in the prototype).")]
        public bool canCapture;
        [Tooltip("Builds structures (P0.3).")]
        public bool canBuild;
        [Tooltip("Carries supply stock (P0.5).")]
        public bool carriesSupply;

        [Header("Presentation")]
        [Tooltip("Rough footprint radius, m. Used for selection and placeholder visuals.")]
        [Min(1)] public float radius = 6f;

        /// <summary>True when the unit has a weapon that can be fired.</summary>
        public bool IsArmed => damage > 0f && attackRange > 0f && targets != TargetMask.None && ammoCapacity > 0;

        /// <summary>True when the unit flies.</summary>
        public bool IsAir => movementKind == MovementKind.Helicopter || movementKind == MovementKind.FixedWing;

        /// <summary>True when this weapon may engage a unit of <paramref name="cat"/>.</summary>
        public bool CanTarget(UnitCategory cat) => (targets & Mask(cat)) != 0;

        /// <summary>The mask bit for a category.</summary>
        public static TargetMask Mask(UnitCategory cat) => cat switch
        {
            UnitCategory.Air => TargetMask.Air,
            UnitCategory.Building => TargetMask.Building,
            _ => TargetMask.Ground,
        };

        /// <summary>Data problems, or an empty string when the definition is usable.</summary>
        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(id)) return "empty id";
            if (movementKind == MovementKind.FixedWing && (minSpeed <= 0f || minSpeed >= maxSpeed))
                return $"{id}: fixed-wing needs 0 < minSpeed < maxSpeed";
            if (IsAir && cruiseAltitude <= 0f) return $"{id}: air unit needs a cruise altitude";
            if (category == UnitCategory.Air != IsAir) return $"{id}: category and movement disagree";
            if (category == UnitCategory.Building && movementKind != MovementKind.None) return $"{id}: buildings do not move";
            if (price <= 0 || capacityCost <= 0 || buildTime <= 0f) return $"{id}: producible units need price, capacity cost and build time";
            if (damage > 0f && (attackRange <= 0f || targets == TargetMask.None)) return $"{id}: weapon without range or targets";
            return "";
        }
    }
}
