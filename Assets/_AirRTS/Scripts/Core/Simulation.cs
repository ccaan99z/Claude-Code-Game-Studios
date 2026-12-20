using System;
using System.Collections.Generic;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using AirRTS.World;
using UnityEngine;

namespace AirRTS.Core
{
    /// <summary>
    /// The match simulation as plain C# (technical plan §2: rules apart from views).
    /// Advances in fixed ticks so results do not depend on frame rate. Views and input
    /// read it and send <see cref="GameCommand"/>s; nothing else writes unit state.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Number of factions in the prototype (A and B share the unit list).</summary>
        public const int FactionCount = 2;

        public readonly ITerrainQuery Terrain;
        public readonly MapDefinition Map;
        public readonly IReadOnlyList<FordCrossing> Fords;
        public readonly float TickSeconds;

        readonly List<UnitState> _units = new List<UnitState>();
        readonly Dictionary<int, UnitState> _byId = new Dictionary<int, UnitState>();
        readonly List<UnitGroup> _groups = new List<UnitGroup>();
        int _nextId = 1, _nextGroup = 1;
        float _accumulator;

        /// <summary>Seconds of simulated time.</summary>
        public float Time { get; private set; }
        /// <summary>Ticks run so far.</summary>
        public long TickCount { get; private set; }

        public event Action<UnitState> UnitSpawned;
        public event Action<UnitState> UnitRemoved;

        public Simulation(ITerrainQuery terrain, MapDefinition map, float tickSeconds = 0.05f)
        {
            Terrain = terrain;
            Map = map;
            Fords = map != null ? FordCrossing.FromMap(map) : new List<FordCrossing>();
            TickSeconds = tickSeconds;
            for (int f = 0; f < FactionCount; f++) Economy[f] = new FactionEconomy();
        }

        /// <summary>All living units.</summary>
        public IReadOnlyList<UnitState> Units => _units;
        /// <summary>All groups, including empty ones until they are cleaned up.</summary>
        public IReadOnlyList<UnitGroup> Groups => _groups;

        /// <summary>The living unit with this id, or null.</summary>
        public UnitState Get(UnitId id) => _byId.TryGetValue(id.Value, out var u) ? u : null;

        /// <summary>Creates a unit of <paramref name="def"/> for <paramref name="faction"/> at a ground position.</summary>
        public UnitState Spawn(UnitDefinition def, int faction, Vector2 position, float heading = 0f) =>
            SpawnAt(def, faction, position, heading, null);

        UnitState SpawnAt(UnitDefinition def, int faction, Vector2 position, float heading, AirRTS.Buildings.ParkingSpot spot)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (faction < 0 || faction >= FactionCount) throw new ArgumentOutOfRangeException(nameof(faction));
            float ground = Terrain.GetHeight(position.x, position.y);
            float y = ground + (def.IsAir ? def.cruiseAltitude : 0f);
            var u = new UnitState(new UnitId(_nextId++), faction, def, new Vector3(position.x, y, position.y), heading);
            if (spot != null)
            {
                u.Spot = spot;
                Park(u);
                u.PreviousPosition = u.Position;
            }
            _units.Add(u);
            _byId[u.Id.Value] = u;
            Economy[faction].Used[(int)FactionEconomy.KindOf(def)] += def.capacityCost;
            UnitSpawned?.Invoke(u);
            return u;
        }

        /// <summary>Removes a unit (destroyed or despawned) and drops it from its groups.</summary>
        public void Remove(UnitState u)
        {
            if (u == null || !u.Alive) return;
            u.Alive = false;
            u.Cargo = 0;
            u.Route = null;
            _units.Remove(u);
            _byId.Remove(u.Id.Value);
            foreach (var g in _groups) g.Members.Remove(u.Id);
            Economy[u.Faction].Used[(int)FactionEconomy.KindOf(u.Def)] -= u.Def.capacityCost;
            UnitRemoved?.Invoke(u);
        }

        /// <summary>Runs as many fixed ticks as fit in <paramref name="deltaSeconds"/>.</summary>
        public void Advance(float deltaSeconds)
        {
            _accumulator += Mathf.Min(deltaSeconds, 0.25f); // avoid a spiral after a hitch
            while (_accumulator >= TickSeconds)
            {
                _accumulator -= TickSeconds;
                Tick();
            }
        }

        /// <summary>Fraction of a tick left over, for view interpolation (0..1).</summary>
        public float Interpolation => Mathf.Clamp01(_accumulator / TickSeconds);

        /// <summary>One fixed step.</summary>
        public void Tick()
        {
            float dt = TickSeconds;
            for (int i = 0; i < _units.Count; i++) StepFlight(_units[i], dt);
            TickBuildings(dt);
            TickCombat(dt);
            TickSectors();
            if (Rules != null) TickSupply(dt);
            Time += dt;
            TickCount++;
            ResolveVictory();
        }

        /// <summary>
        /// Validates and applies a command. Units the issuer does not own, or that are dead,
        /// are refused (technical plan §10: "Yanlış fraksiyon emri reddedilir").
        /// </summary>
        public CommandResult Execute(GameCommand cmd)
        {
            if (cmd == null) return new CommandResult(0, 0, "no command");
            switch (cmd.Type)
            {
                case CommandType.SandboxMoney:
                    if ((uint)cmd.IssuerFaction >= FactionCount) return CommandResult.Refused("invalid faction");
                    Economy[cmd.IssuerFaction].Money += 5000;
                    return new CommandResult(1, 0, "");
                case CommandType.UpgradeTech: return UpgradeTech(cmd.IssuerFaction);
                case CommandType.Reinforce: return Reinforce(cmd);
                case CommandType.BuyAmmo:
                case CommandType.SetRoute:
                case CommandType.ClearRoute:
                case CommandType.PauseRoute: return SupplyCommand(cmd);
                case CommandType.Build: return ExecuteBuild(cmd);
                case CommandType.Produce: return ExecuteProduce(cmd);
                case CommandType.Cancel: return ExecuteCancel(cmd);
            }
            var units = new List<UnitState>();
            int rejected = 0;
            string reason = "";
            foreach (var id in cmd.Units)
            {
                var u = Get(id);
                if (u == null) { rejected++; reason = "unit not found"; continue; }
                if (u.Faction != cmd.IssuerFaction) { rejected++; reason = "not your unit"; continue; }
                if (u.Def.movementKind == MovementKind.None && cmd.Type == CommandType.Move) { rejected++; reason = "cannot move"; continue; }
                if (cmd.Type == CommandType.Stop || cmd.Type == CommandType.Move) u.Route = null;
                units.Add(u);
            }

            int accepted = 0;
            switch (cmd.Type)
            {
                case CommandType.TakeOff:
                case CommandType.Land:
                    foreach (var u in units)
                    {
                        string error = FlightCommand(u, cmd);
                        if (error == "") accepted++;
                        else { rejected++; reason = error; }
                    }
                    break;
                case CommandType.Stop:
                    foreach (var u in units) { CancelFlight(u); StopUnit(u); accepted++; }
                    break;
                case CommandType.Move:
                    for (int i = 0; i < units.Count; i++)
                    {
                        Vector2 slot = FormationSlot(cmd.TargetPosition, units, i);
                        if (MoveUnit(units[i], slot)) accepted++;
                        else { rejected++; reason = units[i].Blocked; }
                    }
                    break;
                case CommandType.Attack:
                    return ExecuteAttack(cmd, units, ref rejected, ref reason);
                default:
                    rejected += units.Count;
                    reason = "order not available yet";
                    break;
            }
            return new CommandResult(accepted, rejected, reason);
        }

        /// <summary>Orders one unit to a ground point. False when no route exists.</summary>
        public bool MoveUnit(UnitState u, Vector2 target)
        {
            float size = Map != null ? Map.mapSizeMeters : Terrain.MapSize;
            target = new Vector2(Mathf.Clamp(target.x, 0f, size), Mathf.Clamp(target.y, 0f, size));
            u.Blocked = "";
            u.AttackTarget = UnitId.None;
            if (u.Def.movementKind == MovementKind.Ground)
            {
                if (!GroundPathing.Plan(Terrain, Fords, u.Flat, target, u.Path))
                {
                    u.Blocked = "no ground route";
                    return false;
                }
            }
            else
            {
                u.Path.Clear();
                u.Path.Add(new Vector3(target.x, Terrain.GetHeight(target.x, target.y), target.y));
            }
            Depart(u);
            u.Order = UnitOrder.Move;
            return true;
        }

        /// <summary>
        /// Cancels the current order. Ground units and helicopters stop where they are;
        /// fixed-wing aircraft cannot stop in the air, so they circle their position.
        /// </summary>
        public void StopUnit(UnitState u)
        {
            u.Path.Clear();
            u.Order = UnitOrder.Idle;
            u.AttackTarget = UnitId.None;
            u.LoiterCentre = u.Position;
        }

        /// <summary>
        /// Spreads several units around one target so they do not stack: a square grid,
        /// spaced by the largest footprint in the selection (wider for aircraft).
        /// </summary>
        public static Vector2 FormationSlot(Vector3 centre, IReadOnlyList<UnitState> units, int index)
        {
            if (units.Count <= 1) return new Vector2(centre.x, centre.z);
            float spacing = 0f;
            foreach (var u in units)
                spacing = Mathf.Max(spacing, u.Def.radius * (u.Def.movementKind == MovementKind.FixedWing ? 12f : 4f));
            int side = Mathf.CeilToInt(Mathf.Sqrt(units.Count));
            int row = index / side, col = index % side;
            float off = (side - 1) * 0.5f;
            return new Vector2(centre.x + (col - off) * spacing, centre.z + (row - off) * spacing);
        }

        /// <summary>Creates a group of the given units for their owner. Units of other factions are skipped.</summary>
        public UnitGroup CreateGroup(int faction, IEnumerable<UnitId> members)
        {
            var g = new UnitGroup(_nextGroup++, faction);
            foreach (var id in members)
            {
                var u = Get(id);
                if (u == null || u.Faction != faction || g.Members.Contains(id)) continue;
                // A unit belongs to one group at a time.
                foreach (var other in _groups) other.Members.Remove(id);
                g.Members.Add(id);
                g.TargetComposition.TryGetValue(u.Def.id, out int n);
                g.TargetComposition[u.Def.id] = n + 1;
            }
            _groups.RemoveAll(x => x.IsEmpty && !_jobs.ContainsKey(x));
            if (!g.IsEmpty) _groups.Add(g);
            return g;
        }

        /// <summary>Units of a faction.</summary>
        public IEnumerable<UnitState> UnitsOf(int faction)
        {
            foreach (var u in _units) if (u.Faction == faction) yield return u;
        }
    }
}
