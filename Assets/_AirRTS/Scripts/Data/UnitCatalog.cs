using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Data
{
    /// <summary>All unit definitions a match can use. Both factions share it (GDD §6.2).</summary>
    [CreateAssetMenu(menuName = "AirRTS/Unit Catalog", fileName = "UnitCatalog")]
    public sealed class UnitCatalog : ScriptableObject
    {
        public List<UnitDefinition> units = new List<UnitDefinition>();

        /// <summary>The definition with this id, or null.</summary>
        public UnitDefinition Get(string id)
        {
            foreach (var u in units) if (u != null && u.id == id) return u;
            return null;
        }
    }
}
