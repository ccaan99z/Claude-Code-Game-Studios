using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Data
{
    public enum SectorKind { Base, Economy, Logistics, Victory, Airbase }

    [System.Serializable]
    public sealed class SectorDefinition
    {
        public string id, displayName;
        public SectorKind kind;
        public Vector2 point;
        public float radius = 160;
        public int perMinute;
        public int home = -1;
        public List<string> neighbours = new List<string>();
    }

    public sealed class SectorMap : ScriptableObject
    {
        public List<SectorDefinition> sectors = new List<SectorDefinition>();
    }
}
