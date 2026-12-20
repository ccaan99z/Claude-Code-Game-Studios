using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Data
{
    /// <summary>
    /// Match rules shared by both factions (technical plan §3.1 GameRules): starting
    /// money, build areas, queue size and the main base's airfield layout. Values are
    /// prototype placeholders (GDD §4.1: tuned in playtests).
    /// </summary>
    [CreateAssetMenu(menuName = "AirRTS/Game Rules", fileName = "GameRules")]
    public sealed class GameRules : ScriptableObject
    {
        /// <summary>Repeat a building id to require more than one completed structure.</summary>
        [Serializable]
        public sealed class Upgrade
        {
            [Min(0)] public int cost;
            [Min(1)] public float seconds;
            public string[] requires;
        }
        public Upgrade[] upgrades = DefaultUpgrades();
        public static Upgrade[] DefaultUpgrades() => new[] {
            new Upgrade { cost = 3000, seconds = 60, requires = new[] { "control_tower", "ground_factory" } },
            new Upgrade { cost = 6000, seconds = 90, requires = new[] { "radar_station", "logistics_center", "hangar", "hangar" } }
        };
        public int airBonus = 4, groundBonus = 8;
        [Min(1)] public float taxiSpeed = 12, runwayOccupySeconds = 8;

        [Serializable]
        public sealed class SocketDef
        {
            [Range(1,3)] public int techLevel = 1;
            public string kind = "hangar";
            public Vector2 local;
            [Tooltip("Extra yaw on top of the base's facing, degrees.")]
            public float yaw;
            public Vector2 size = new Vector2(50f, 60f);
            [Tooltip("Building id standing here at match start, or empty.")]
            public string startingBuilding = "";
        }

        [Header("Economy")]
        [HideInInspector] public int dataVersion;
        [Min(1)] public int victoryPointTarget = 1000;
        [Tooltip("Uncontested seconds to take ownership directly, including enemy sectors.")]
        [Min(0.1f)] public float captureSeconds = 20;
        [Tooltip("Isolated economy sectors still pay half by default. Zero disables isolated income.")]
        [Range(0, 1)] public float isolatedIncome = 0.5f;
        [Min(0)] public float controlBonus = 0.5f;
        [Min(0)] public int ammoPrice = 2;
        [Min(1)] public float resupplyRange = 80, resupplyRate = 10, reinforceRange = 300;
        [Min(0)] public float reinforcementTimeFactor = 0.5f;
        [Min(0)] public int startingStock = 600;
        [Min(0)] public int startingMoney = 6000;
        [Tooltip("Production orders a structure may hold at once.")]
        [Min(1)] public int maxQueue = 5;

        [Header("Construction")]
        [Tooltip("Inside this radius around its own command building a faction builds with the base's own crews (GDD §5.1).")]
        [Min(0)] public float baseBuildRadius = 700f;
        [Tooltip("Outside the base, sites must be within this distance of an own builder unit.")]
        [Min(0)] public float builderBuildRadius = 400f;
        [Tooltip("A builder works on a site when it is this close to the site's edge.")]
        [Min(1)] public float builderWorkRange = 60f;
        [Tooltip("Largest height difference across a footprint, as a fraction of its longest side.")]
        [Range(0.01f, 1f)] public float maxFootprintSlope = 0.12f;
        [Tooltip("Free space kept between structures, m.")]
        [Min(0)] public float buildingGap = 6f;

        [Header("Sight and radar (P0.4)")]
        [Tooltip("Seconds between visibility updates (technical plan §4.3: not every frame).")]
        [Min(0.05f)] public float visibilityInterval = 0.25f;
        [Tooltip("Seconds between two sweeps of one radar.")]
        [Min(0.5f)] public float radarSweepInterval = 4f;
        [Tooltip("Seconds an anonymous radar ping stays on the map.")]
        [Min(0.5f)] public float radarPingDuration = 6f;

        [Header("Main base layout")]
        public List<SocketDef> baseSockets = new List<SocketDef>();
    }
}
