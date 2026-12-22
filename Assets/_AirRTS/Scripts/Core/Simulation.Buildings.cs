using System;
using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Core
{
    /// <summary>
    /// P0.3 rules: money, capacity, construction sites, airfield sockets and production
    /// queues (technical plan §4). Reservation policy: placing a site or queueing a unit
    /// pays its full price at once and reserves capacity; cancelling refunds both; a
    /// destroyed structure refunds its queued orders.
    /// </summary>
    public sealed partial class Simulation
    {
        /// <summary>Money and capacity per faction.</summary>
        public readonly FactionEconomy[] Economy = new FactionEconomy[FactionCount];

        readonly List<BuildingState> _buildings = new List<BuildingState>();
        readonly Dictionary<int, BuildingState> _buildingById = new Dictionary<int, BuildingState>();
        readonly List<AirfieldSocket> _sockets = new List<AirfieldSocket>();

        public GameRules Rules { get; private set; }
        public BuildingCatalog BuildingCatalog { get; private set; }

        public event Action<BuildingState> BuildingAdded;
        public event Action<BuildingState> BuildingCompleted;
        public event Action<BuildingState> BuildingRemoved;
        /// <summary>A production structure finished a unit.</summary>
        public event Action<BuildingState, UnitState> UnitProduced;

        public IReadOnlyList<BuildingState> Buildings => _buildings;
        public IReadOnlyList<AirfieldSocket> Sockets => _sockets;

        /// <summary>The structure with this id, or null.</summary>
        public BuildingState GetBuilding(UnitId id) => _buildingById.TryGetValue(id.Value, out var b) ? b : null;

        /// <summary>Structures of a faction.</summary>
        public IEnumerable<BuildingState> BuildingsOf(int faction)
        {
            foreach (var b in _buildings) if (b.Faction == faction) yield return b;
        }

        /// <summary>The faction's command building (complete or not), or null.</summary>
        public BuildingState Headquarters(int faction)
        {
            foreach (var b in _buildings) if (b.Faction == faction && b.Def.socketKind == "hq") return b;
            return null;
        }

        /// <summary>
        /// Sets up the economy: starting money, the main base sockets of both factions
        /// (B mirrored through the map centre) and the structures standing at match start.
        /// </summary>
        public void SetupEconomy(GameRules rules, BuildingCatalog catalog)
        {
            Rules = rules;
            BuildingCatalog = catalog;
            for (int f = 0; f < FactionCount; f++) Economy[f].Money = rules.startingMoney;
            if (Map == null) return;
            for (int f = 0; f < FactionCount; f++)
            {
                Vector2 home = Map.GetStartArea(f);
                Vector2 toCentre = Map.Center - home;
                float baseYaw = Mathf.Atan2(toCentre.x, toCentre.y) * Mathf.Rad2Deg;
                var frame = new Footprint(home, Vector2.one, baseYaw);
                foreach (var sd in rules.baseSockets)
                {
                    var area = new Footprint(frame.ToWorld(sd.local), sd.size, baseYaw + sd.yaw);
                    var socket = new AirfieldSocket(_sockets.Count, f, sd.kind, area) { TechLevel = sd.techLevel };
                    _sockets.Add(socket);
                    var def = string.IsNullOrEmpty(sd.startingBuilding) ? null : catalog.Get(sd.startingBuilding);
                    if (def != null) PlaceBuilding(def, f, area, socket.Index, complete: true);
                }
            }
        }

        /// <summary>Creates a structure directly (scenario setup and tests); no money or checks.</summary>
        public BuildingState PlaceBuilding(BuildingDefinition def, int faction, Footprint area, int socket = -1, bool complete = true)
        {
            var b = new BuildingState(new UnitId(_nextId++), faction, def, area, Terrain.GetHeight(area.Centre.x, area.Centre.y), socket);
            _buildings.Add(b);
            _buildingById[b.Id.Value] = b;
            if (socket >= 0) _sockets[socket].Occupant = b.Id;
            BuildingAdded?.Invoke(b);
            if (complete) Finish(b);
            return b;
        }

        void Finish(BuildingState b)
        {
            b.Complete = true;
            if (b.Def.id == "command_center") b.Stock = Mathf.Min(b.StockCapacity, Rules?.startingStock ?? 600);
            b.Progress = 1f;
            RecalculateLimits(b.Faction);
            RegisterFacility(b);
            BuildingCompleted?.Invoke(b);
        }

        /// <summary>Removes a structure (destroyed or cancelled). Queued orders are refunded; the socket is freed.</summary>
        public void RemoveBuilding(BuildingState b)
        {
            if (b == null || !b.Alive) return;
            if (b.Def.id == "command_center" && (b.Complete || b.Hp <= 0) && _hqWinner < 0)
                _hqWinner = 1 - b.Faction;
            b.Alive = false;
            LoseFacility(b);
            foreach (var item in b.Queue) Economy[b.Faction].Refund(item.Unit);
            b.Queue.Clear();
            _buildings.Remove(b);
            _buildingById.Remove(b.Id.Value);
            if (b.Socket >= 0 && _sockets[b.Socket].Occupant == b.Id) _sockets[b.Socket].Occupant = UnitId.None;
            RecalculateLimits(b.Faction);
            BuildingRemoved?.Invoke(b);
        }

        void RecalculateLimits(int faction)
        {
            var e = Economy[faction];
            e.Limit[0] = e.Limit[1] = 0;
            foreach (var b in _buildings)
            {
                if (b.Faction != faction || !b.Complete) continue;
                if (b.Def.socketKind == "hq" && Rules != null && b == Headquarters(faction))
                {
                    e.Limit[(int)CapacityKind.Air] += Rules.airBonus * (e.TechLevel - 1);
                    e.Limit[(int)CapacityKind.Ground] += Rules.groundBonus * (e.TechLevel - 1);
                }
                e.Limit[(int)CapacityKind.Air] += b.Def.airCapacity;
                e.Limit[(int)CapacityKind.Ground] += b.Def.groundCapacity;
            }
        }

        // ---------------------------------------------------------------- placement

        /// <summary>
        /// Checks whether <paramref name="faction"/> may put <paramref name="def"/> here.
        /// Returns "" when allowed, otherwise the reason. For socket structures the
        /// socket decides position and yaw.
        /// </summary>
        public string CheckPlacement(int faction, BuildingDefinition def, Vector2 position, float yaw, int socket, out Footprint area)
        {
            area = default;
            if (def == null) return "no building";
            area = new Footprint(position, def.footprint, yaw);
            if (!def.Buildable) return "cannot be built";
            if (def.placement == PlacementKind.Socket)
            {
                if (socket < 0 || socket >= _sockets.Count) return "needs an airfield slot";
                var s = _sockets[socket];
                if (s.Faction != faction) return "not your airfield";
                if (s.Kind != def.socketKind) return "wrong airfield slot";
                area = s.Area;
                if (s.TechLevel > Economy[faction].TechLevel) return "slot locked";
                if (def.techLevel > Economy[faction].TechLevel) return "tech level too low";
                if (!s.IsFree) return "slot taken";
                area = new Footprint(s.Area.Centre, def.footprint, s.Area.Yaw);
                return "";
            }

            if (def.techLevel > Economy[faction].TechLevel) return "tech level too low";
            float size = Terrain.MapSize;
            float reach = Mathf.Max(area.Half.x, area.Half.y) * 1.42f;
            if (position.x - reach < 0f || position.y - reach < 0f || position.x + reach > size || position.y + reach > size) return "outside the map";

            // Dry and flat enough: sample a 3x3 grid over the footprint.
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = -1; i <= 1; i++)
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 p = area.ToWorld(new Vector2(i * area.Half.x, k * area.Half.y));
                    float h = Terrain.GetHeight(p.x, p.y);
                    lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
                }
            if (lo < Terrain.WaterLevel + 0.5f) return "water";
            if (hi - lo > Rules.maxFootprintSlope * Mathf.Max(def.footprint.x, def.footprint.y)) return "too steep";

            foreach (var b in _buildings)
                if (area.Overlaps(b.Area, Rules.buildingGap)) return "blocked";
            foreach (var s in _sockets)
                if (s.IsFree && area.Overlaps(s.Area, Rules.buildingGap)) return "airfield space";

            if (!InBuildArea(faction, position)) return "outside your build area";
            return "";
        }

        /// <summary>True near the base, an owned control point or a friendly builder.</summary>
        public bool InBuildArea(int faction, Vector2 p)
        {
            if (InBase(faction, p)) return true;
            foreach (var s in Sectors)
                if (s.Owner == faction && Vector2.Distance(s.Def.point, p) <= 2 * s.Def.radius) return true;
            foreach (var u in _units)
                if (u.Faction == faction && u.Def.canBuild && Vector2.Distance(u.Flat, p) <= Rules.builderBuildRadius) return true;
            return false;
        }

        /// <summary>True inside the faction's main base, where its own crews build (GDD §5.1).</summary>
        public bool InBase(int faction, Vector2 p)
        {
            var hq = Headquarters(faction);
            return hq != null && hq.Complete && Vector2.Distance(hq.Area.Centre, p) <= Rules.baseBuildRadius;
        }

        // ---------------------------------------------------------------- commands

        CommandResult ExecuteBuild(GameCommand cmd)
        {
            if (Rules == null) return CommandResult.Refused("no economy");
            int f = cmd.IssuerFaction;
            var def = cmd.Building;
            Vector2 pos = new Vector2(cmd.TargetPosition.x, cmd.TargetPosition.z);
            string why = CheckPlacement(f, def, pos, cmd.Yaw, cmd.Socket, out var area);
            if (why != "") return CommandResult.Refused(why);
            if (def.id == "forward_airfield" && !_units.Exists(u => u.Faction == f && u.Def.canBuild &&
                (cmd.Units.Contains(u.Id) || area.DistanceTo(u.Flat) <= Rules.builderWorkRange)))
                return CommandResult.Refused("builder required");
            var e = Economy[f];
            if (e.Money < def.cost) return CommandResult.Refused("not enough money");
            e.Money -= def.cost;
            var site = PlaceBuilding(def, f, area, def.placement == PlacementKind.Socket ? cmd.Socket : -1, complete: false);
            site.Paid = def.cost;

            // Builders named in the order drive to the nearest edge of the site.
            foreach (var id in cmd.Units)
            {
                var u = Get(id);
                if (u == null || u.Faction != f || !u.Def.canBuild) continue;
                Vector2 dir = (u.Flat - area.Centre);
                if (dir.sqrMagnitude < 1f) dir = Vector2.up;
                dir.Normalize();
                float across = area.Half.x / Mathf.Max(0.0001f, Mathf.Abs(Vector2.Dot(dir, area.Right)));
                float along = area.Half.y / Mathf.Max(0.0001f, Mathf.Abs(Vector2.Dot(dir, area.Forward)));
                float edge = Mathf.Min(across, along) + Rules.builderWorkRange * 0.4f;
                MoveUnit(u, area.Centre + dir * edge);
            }
            return CommandResult.Done(site.Id);
        }

        CommandResult ExecuteProduce(GameCommand cmd)
        {
            var b = GetBuilding(cmd.TargetEntity);
            if (b == null) return CommandResult.Refused("building not found");
            if (b.Faction != cmd.IssuerFaction) return CommandResult.Refused("not your building");
            if (!b.Complete) return CommandResult.Refused("under construction");
            if (b.UpgradeRemaining > 0) return CommandResult.Refused("upgrading");
            if (b.Def.id == "forward_airfield" || !b.Def.CanProduce(cmd.Unit)) return CommandResult.Refused("cannot produce that");
            if (cmd.Unit.techLevel > Economy[b.Faction].TechLevel) return CommandResult.Refused("tech level too low");
            if (b.Queue.Count >= (Rules != null ? Rules.maxQueue : 5)) return CommandResult.Refused("queue full");
            string why = Economy[b.Faction].TryReserve(cmd.Unit);
            if (why != "") return CommandResult.Refused(why);
            b.Queue.Add(new ProductionItem(cmd.Unit));
            return CommandResult.Done(b.Id);
        }

        CommandResult ExecuteCancel(GameCommand cmd)
        {
            var b = GetBuilding(cmd.TargetEntity);
            if (b == null) return CommandResult.Refused("building not found");
            if (b.Faction != cmd.IssuerFaction) return CommandResult.Refused("not your building");
            if (cmd.QueueIndex < 0)
            {
                if (b.Complete) return CommandResult.Refused("already complete");
                Economy[b.Faction].Money += b.Paid;
                b.Paid = 0;
                RemoveBuilding(b);
                return CommandResult.Done(b.Id);
            }
            if (cmd.QueueIndex >= b.Queue.Count) return CommandResult.Refused("no such order");
            Economy[b.Faction].Refund(b.Queue[cmd.QueueIndex].Unit);
            b.Queue.RemoveAt(cmd.QueueIndex);
            return CommandResult.Done(b.Id);
        }

        // ---------------------------------------------------------------- tick

        void TickBuildings(float dt)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                var b = _buildings[i];
                if (!b.Complete)
                {
                    b.Working = HasCrew(b);
                    if (!b.Working) continue;
                    b.Progress += dt / Mathf.Max(0.01f, b.Def.buildTime);
                    if (b.Progress >= 1f) Finish(b);
                    continue;
                }
                if (b.UpgradeRemaining > 0)
                {
                    b.UpgradeRemaining = Mathf.Max(0, b.UpgradeRemaining - dt);
                    if (b.UpgradeRemaining <= 0.001f)
                    {
                        b.UpgradeRemaining = 0;
                        Economy[b.Faction].TechLevel++;
                        RecalculateLimits(b.Faction);
                    }
                    continue;
                }
                if (b.Queue.Count == 0) continue;
                var item = b.Queue[0];
                item.Remaining -= dt;
                if (item.Remaining > 0f) continue;
                ParkingSpot spot = null;
                bool dedicated = Map != null && Map.dedicatedAircraftBays;
                bool pad = dedicated && b.Def.id == "helipad" && item.Unit.movementKind == MovementKind.Helicopter;
                if (pad || item.Unit.movementKind == MovementKind.FixedWing)
                {
                    spot = pad ? FreeSpot(b) : FreeSpot(MainRunway(b.Faction), dedicated && b.Def.id == "hangar" ? b : null);
                    if (spot == null) { item.Remaining = 0; item.Reason = "no parking"; continue; }
                }
                b.Queue.RemoveAt(0);
                Economy[b.Faction].Commit(item.Unit);
                Vector2 exit = b.Exit(CountNear(b.Exit(), 20f));
                float heading = b.Area.Yaw - 90f;
                var u = SpawnAt(item.Unit, b.Faction, spot?.Position ?? exit, heading, spot);
                UnitProduced?.Invoke(b, u);
            }
        }

        int CountNear(Vector2 p, float r)
        {
            int n = 0;
            foreach (var u in _units) if (Vector2.Distance(u.Flat, p) < r) n++;
            return n;
        }

        /// <summary>
        /// Who works on a site: socket structures and sites inside the main base are built
        /// by the base's own crews; elsewhere an own builder must stand next to the site.
        /// </summary>
        public bool HasCrew(BuildingState b)
        {
            if (b.Def.id != "forward_airfield" && (b.Socket >= 0 || InBase(b.Faction, b.Area.Centre))) return true;
            foreach (var u in _units)
                if (u.Faction == b.Faction && u.Def.canBuild && b.Area.DistanceTo(u.Flat) <= Rules.builderWorkRange) return true;
            return false;
        }
    }
}
