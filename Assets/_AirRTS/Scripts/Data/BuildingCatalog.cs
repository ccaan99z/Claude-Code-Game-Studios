using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Data
{
    /// <summary>The structure types of the prototype (GDD §5.2).</summary>
    [CreateAssetMenu(menuName = "AirRTS/Building Catalog", fileName = "BuildingCatalog")]
    public sealed class BuildingCatalog : ScriptableObject
    {
        public List<BuildingDefinition> buildings = new List<BuildingDefinition>();

        /// <summary>The definition with this id, or null.</summary>
        public BuildingDefinition Get(string id)
        {
            foreach (var b in buildings) if (b != null && b.id == id) return b;
            return null;
        }
    }
}
