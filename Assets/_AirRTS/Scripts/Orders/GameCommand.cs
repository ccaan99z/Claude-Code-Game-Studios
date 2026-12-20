using System.Collections.Generic;
using AirRTS.Data;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Orders
{
    /// <summary>Kinds of player order (GDD §6.1: move, attack, stop; grouping is client-side).</summary>
    public enum CommandType
    {
        Move = 0, Stop = 1, Attack = 2,
        /// <summary>Place a construction site (P0.3); Units are the builders sent to it.</summary>
        Build = 3,
        /// <summary>Queue a unit at a production structure (TargetEntity).</summary>
        Produce = 4,
        /// <summary>Cancel the queue item QueueIndex of TargetEntity, or the site itself when it is unfinished and QueueIndex is -1.</summary>
        Cancel = 5, BuyAmmo, SetRoute, PauseRoute, ClearRoute, Reinforce, UpgradeTech, TakeOff, Land, SandboxMoney,
    }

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
        public BuildingDefinition Building;
        public UnitDefinition Unit;
        /// <summary>Build: structure yaw in degrees (free placement only).</summary>
        public float Yaw;
        /// <summary>Build: airfield socket index for socket structures, otherwise -1.</summary>
        public int Socket = -1;
        public int QueueIndex = -1;
        public UnitId Destination;
        public int Amount;
        public UnitGroup Group;

        public static GameCommand UpgradeTech(int faction) =>
            new GameCommand { Type = CommandType.UpgradeTech, IssuerFaction = faction };

        public static GameCommand TakeOff(int faction, IEnumerable<UnitId> units)
        {
            var c = Stop(faction, units);
            c.Type = CommandType.TakeOff;
            return c;
        }

        public static GameCommand Land(int faction, IEnumerable<UnitId> units, UnitId field)
        {
            var c = Stop(faction, units);
            c.Type = CommandType.Land;
            c.TargetEntity = field;
            return c;
        }

        public static GameCommand BuyAmmo(int faction, UnitId building, int amount) =>
            new GameCommand { Type = CommandType.BuyAmmo, IssuerFaction = faction, TargetEntity = building, Amount = amount };

        public static GameCommand Reinforce(int faction, UnitGroup group, UnitId building) =>
            new GameCommand { Type = CommandType.Reinforce, IssuerFaction = faction, Group = group, TargetEntity = building };

        public static GameCommand SetRoute(int faction, IEnumerable<UnitId> carriers, UnitId source, UnitId destination, int amount = 0)
        {
            var c = Stop(faction, carriers);
            c.Type = CommandType.SetRoute;
            c.TargetEntity = source;
            c.Destination = destination;
            c.Amount = amount;
            return c;
        }

        public static GameCommand ClearRoute(int faction, IEnumerable<UnitId> carriers)
        {
            var c = Stop(faction, carriers);
            c.Type = CommandType.ClearRoute;
            return c;
        }

        public static GameCommand PauseRoute(int faction, IEnumerable<UnitId> carriers)
        {
            var c = Stop(faction, carriers);
            c.Type = CommandType.PauseRoute;
            return c;
        }

        public static GameCommand Build(int faction, BuildingDefinition building, Vector3 position, float yaw, int socket, IEnumerable<UnitId> builders)
        {
            var c = new GameCommand { Type = CommandType.Build, IssuerFaction = faction, Building = building, TargetPosition = position, Yaw = yaw, Socket = socket };
            if (builders != null) c.Units.AddRange(builders);
            return c;
        }

        public static GameCommand Produce(int faction, UnitId building, UnitDefinition unit) =>
            new GameCommand { Type = CommandType.Produce, IssuerFaction = faction, TargetEntity = building, Unit = unit };

        public static GameCommand Cancel(int faction, UnitId building, int queueIndex) =>
            new GameCommand { Type = CommandType.Cancel, IssuerFaction = faction, TargetEntity = building, QueueIndex = queueIndex };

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
        /// <summary>Build: the new site's id.</summary>
        public readonly UnitId Created;
        public CommandResult(int accepted, int rejected, string reason, UnitId created = default)
        {
            Accepted = accepted; Rejected = rejected; Reason = reason; Created = created;
        }
        public static CommandResult Done(UnitId created = default) => new CommandResult(1, 0, "", created);
        public static CommandResult Refused(string reason) => new CommandResult(0, 1, reason);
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
