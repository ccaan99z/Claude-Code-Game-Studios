using System.Collections.Generic;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Orders
{
    /// <summary>Kinds of player order (GDD §6.1: move, attack, stop; grouping is client-side).</summary>
    public enum CommandType { Move = 0, Stop = 1, Attack = 2 }

    /// <summary>
    /// An order as the input layer sends it (technical plan §3: orders carry positions and
    /// ids). The simulation validates it; the UI never changes unit state directly.
    /// </summary>
    public sealed class GameCommand
    {
        public CommandType Type;
        /// <summary>Faction giving the order. Units of any other faction are refused.</summary>
        public int IssuerFaction;
        public readonly List<UnitId> Units = new List<UnitId>();
        public Vector3 TargetPosition;
        public UnitId TargetEntity;

        public static GameCommand Move(int faction, IEnumerable<UnitId> units, Vector3 position)
        {
            var c = new GameCommand { Type = CommandType.Move, IssuerFaction = faction, TargetPosition = position };
            c.Units.AddRange(units);
            return c;
        }

        public static GameCommand Stop(int faction, IEnumerable<UnitId> units)
        {
            var c = new GameCommand { Type = CommandType.Stop, IssuerFaction = faction };
            c.Units.AddRange(units);
            return c;
        }

        public static GameCommand Attack(int faction, IEnumerable<UnitId> units, UnitId target)
        {
            var c = new GameCommand { Type = CommandType.Attack, IssuerFaction = faction, TargetEntity = target };
            c.Units.AddRange(units);
            return c;
        }
    }

    /// <summary>Outcome of one command.</summary>
    public readonly struct CommandResult
    {
        /// <summary>Units that accepted the order.</summary>
        public readonly int Accepted;
        /// <summary>Units refused, with the last reason.</summary>
        public readonly int Rejected;
        public readonly string Reason;
        public CommandResult(int accepted, int rejected, string reason)
        {
            Accepted = accepted; Rejected = rejected; Reason = reason;
        }
        public bool Ok => Accepted > 0 && Rejected == 0;
    }

    /// <summary>
    /// A player group (technical plan §3.1): the composition it started with is kept apart
    /// from the members still alive, so a group keeps its identity as it takes losses.
    /// </summary>
    public sealed class UnitGroup
    {
        public readonly int GroupId;
        public readonly int Faction;
        /// <summary>How many of each unit type the group was formed with (reinforcement target, P0.5).</summary>
        public readonly Dictionary<string, int> TargetComposition = new Dictionary<string, int>();
        public readonly List<UnitId> Members = new List<UnitId>();

        public UnitGroup(int groupId, int faction) { GroupId = groupId; Faction = faction; }

        /// <summary>True when no member is left.</summary>
        public bool IsEmpty => Members.Count == 0;
    }
}
