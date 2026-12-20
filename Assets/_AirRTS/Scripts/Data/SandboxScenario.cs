using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Data
{
    /// <summary>
    /// Starting forces of the sandbox match. Faction A's offsets are relative to its start
    /// area; faction B gets the point mirror, so both sides start equal (GDD §3.1).
    /// </summary>
    [CreateAssetMenu(menuName = "AirRTS/Sandbox Scenario", fileName = "SandboxScenario")]
    public sealed class SandboxScenario : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public UnitDefinition unit;
            [Min(1)] public int count;
            [Tooltip("Offset of the first unit from the start-area centre, metres (faction A).")]
            public Vector2 offset;
            [Tooltip("Step between further units of this entry, metres.")]
            public Vector2 spacing;
        }

        public List<Entry> startingForces = new List<Entry>();
    }
}
