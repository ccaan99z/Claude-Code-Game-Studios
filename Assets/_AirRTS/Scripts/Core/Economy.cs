using AirRTS.Data;

namespace AirRTS.Core
{
    /// <summary>Army capacity category (GDD §4.3: air and ground are separate).</summary>
    public enum CapacityKind { Air = 0, Ground = 1 }

    /// <summary>
    /// One faction's money and capacity ledger (technical plan §4: CapacityLedger).
    /// Used = living units; Reserved = queued production; Limit = completed structures.
    /// A falling limit never removes living units, it only blocks new production.
    /// </summary>
    public sealed class FactionEconomy
    {
        public int TechLevel { get; internal set; } = 1;
        public int Money;
        public readonly int[] Used = new int[2];
        public readonly int[] Reserved = new int[2];
        public readonly int[] Limit = new int[2];

        public static CapacityKind KindOf(UnitDefinition def) => def.category == UnitCategory.Air ? CapacityKind.Air : CapacityKind.Ground;

        /// <summary>Capacity still free for new orders.</summary>
        public int Free(CapacityKind k) => Limit[(int)k] - Used[(int)k] - Reserved[(int)k];

        /// <summary>
        /// Pays for a unit and reserves its capacity, both or neither (no double reservation).
        /// Returns "" on success, otherwise the reason.
        /// </summary>
        public string TryReserve(UnitDefinition def)
        {
            if (Money < def.price) return "not enough money";
            var k = KindOf(def);
            if (Free(k) < def.capacityCost) return k == CapacityKind.Air ? "air capacity full" : "ground capacity full";
            Money -= def.price;
            Reserved[(int)k] += def.capacityCost;
            return "";
        }

        /// <summary>Returns the money and the reservation of a cancelled order.</summary>
        public void Refund(UnitDefinition def)
        {
            Money += def.price;
            Reserved[(int)KindOf(def)] -= def.capacityCost;
        }

        /// <summary>Turns a reservation into a living unit's use.</summary>
        public void Commit(UnitDefinition def)
        {
            var k = (int)KindOf(def);
            Reserved[k] -= def.capacityCost;
        }
    }
}
