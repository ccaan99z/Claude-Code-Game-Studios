using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Core
{
    public sealed class SupplyRoute
    {
        public readonly UnitId Source, Destination;
        public readonly int Amount;
        public string Reason { get; internal set; } = "";
        public bool Paused => Reason != "";
        public SupplyRoute(GameCommand c)
        {
            Source = c.TargetEntity;
            Destination = c.Destination;
            Amount = c.Amount;
        }
    }

    public sealed partial class Simulation
    {
        static string CheckStore(BuildingState b, int faction)
        {
            if (b == null) return "building not found";
            if (b.Faction != faction) return "not your building";
            if (!b.Complete) return "under construction";
            return b.StockCapacity > 0 ? "" : "no stock here";
        }

        CommandResult SupplyCommand(GameCommand c)
        {
            if (Rules == null) return CommandResult.Refused("no economy");
            int f = c.IssuerFaction;
            if (c.Type == CommandType.BuyAmmo || c.Type == CommandType.SetRoute)
            {
                var b = GetBuilding(c.TargetEntity);
                string error = CheckStore(b, f);
                if (error != "") return CommandResult.Refused(error);
                if (c.Amount < 0) return CommandResult.Refused("invalid amount");
                if (c.Type == CommandType.BuyAmmo)
                {
                    if (c.Amount == 0) return CommandResult.Refused("invalid amount");
                    if (c.Amount > b.StockCapacity - b.Stock) return CommandResult.Refused("stock full");
                    long cost = (long)c.Amount * Rules.ammoPrice;
                    if (cost > Economy[f].Money) return CommandResult.Refused("not enough money");
                    Economy[f].Money -= (int)cost;
                    b.Stock += c.Amount;
                    return CommandResult.Done();
                }
                error = CheckStore(GetBuilding(c.Destination), f);
                if (error != "") return CommandResult.Refused(error);
                if (c.Destination == b.Id) return CommandResult.Refused("same building");
            }

            var carriers = new List<UnitState>();
            foreach (var id in c.Units)
            {
                var u = Get(id);
                if (u == null) return CommandResult.Refused("unit not found");
                if (u.Faction != f) return CommandResult.Refused("not your unit");
                if (u.Def.cargoCapacity <= 0) return CommandResult.Refused("not a carrier");
                if (c.Type == CommandType.PauseRoute && u.Route == null) return CommandResult.Refused("no route");
                if (!carriers.Contains(u)) carriers.Add(u);
            }
            if (carriers.Count == 0) return CommandResult.Refused("not a carrier");
            foreach (var u in carriers)
            {
                StopUnit(u);
                u.Blocked = "";
                if (c.Type == CommandType.PauseRoute) u.Route.Reason = u.Route.Paused ? "" : "paused";
                else u.Route = c.Type == CommandType.SetRoute ? new SupplyRoute(c) : null;
            }
            return new CommandResult(carriers.Count, 0, "");
        }

        void TickRoute(UnitState u)
        {
            var r = u.Route;
            var source = GetBuilding(r.Source);
            var dest = GetBuilding(r.Destination);
            if (source == null || dest == null)
            {
                StopUnit(u);
                r.Reason = "route lost";
                return;
            }
            if (r.Paused) return;
            var site = u.Cargo > 0 ? dest : source;
            if (site.Area.DistanceTo(u.Flat) > UnitMovement.ArriveDistance)
            {
                if (u.Blocked == "water" || (u.Path.Count == 0 && !MoveUnit(u, site.Area.Centre))) r.Reason = "no ground route";
                return;
            }

            StopUnit(u);
            if (site == source)
            {
                int limit = r.Amount == 0 ? u.Def.cargoCapacity : Mathf.Min(r.Amount, u.Def.cargoCapacity);
                u.Cargo = Mathf.Min(limit, source.Stock);
                source.Stock -= u.Cargo;
                if (u.Cargo == 0) r.Reason = "source empty";
            }
            else
            {
                int delivered = Mathf.Min(u.Cargo, dest.StockCapacity - dest.Stock);
                dest.Stock += delivered;
                u.Cargo -= delivered;
                if (dest.Stock == dest.StockCapacity) r.Reason = "destination full";
            }
        }

        static bool CanRefill(UnitState u, BuildingState b)
        {
            if (!u.Def.IsAir) return true;
            switch (b.Def.id)
            {
                case "runway": case "hangar": case "forward_airfield": return true;
                case "helipad": case "logistics_center": return u.Def.movementKind == MovementKind.Helicopter;
                default: return false;
            }
        }

        void Refill(UnitState u, float dt)
        {
            if (u.Def.movementKind == MovementKind.FixedWing && u.Flight != FlightState.Parked) return;
            if (u.Ammo >= u.Def.ammoCapacity) { u.Refill = 0; return; }
            BuildingState store = null;
            UnitState truck = null;
            foreach (var b in _buildings)
                if (b.Faction == u.Faction && b.Complete && b.Stock > 0 && CanRefill(u, b)
                    && b.Area.DistanceTo(u.Flat) <= Rules.resupplyRange) { store = b; break; }
            // Mobile cargo can also feed aircraft parked at a compatible empty facility.
            if (store == null && (!u.Def.IsAir || _buildings.Exists(b => b.Faction == u.Faction &&
                b.Complete && CanRefill(u, b) && b.Area.DistanceTo(u.Flat) <= Rules.resupplyRange)))
                foreach (var v in _units)
                    if (v != u && v.Faction == u.Faction && v.Cargo > 0 &&
                        Vector2.Distance(u.Flat, v.Flat) <= Rules.resupplyRange) { truck = v; break; }
            if (store == null && truck == null) { u.Refill = 0; return; }
            u.Refill += Rules.resupplyRate * dt;
            int budget = Mathf.FloorToInt(u.Refill + 0.00001f);
            u.Refill -= budget;
            int rounds = Mathf.Min(budget, u.Def.ammoCapacity - u.Ammo);
            rounds = Mathf.Min(rounds, store != null ? store.Stock : truck.Cargo);
            if (store != null) store.Stock -= rounds;
            else
            {
                truck.Cargo -= rounds;
                if (truck.Cargo == 0 && truck.Route != null) StopUnit(truck);
            }
            u.Ammo += rounds;
        }

        void TickSupply(float dt)
        {
            foreach (var u in _units)
            {
                if (u.Route != null) TickRoute(u);
                Refill(u, dt);
            }
            TickReinforcements();
        }

        sealed class Job
        {
            public BuildingState Site;
            public List<UnitDefinition> Missing;
            public int Ticks;
        }
        readonly Dictionary<UnitGroup, Job> _jobs = new Dictionary<UnitGroup, Job>();
        readonly List<UnitGroup> _finished = new List<UnitGroup>();

        public string ReinforcementStatus(UnitGroup g)
        {
            if (!_jobs.TryGetValue(g, out var job)) return "";
            if (!Connected[g.Faction].Contains(SectorAt(job.Site.Area.Centre))) return "not connected";
            return job.Ticks <= 0 ? "no parking" : "reinforcing";
        }

        public string CheckReinforcement(int f, UnitGroup g, BuildingState b, out int cost, List<UnitDefinition> missing = null)
        {
            cost = 0;
            if (Rules == null) return "no economy";
            if (g == null || g.Faction != f || !_groups.Contains(g)) return "not your group";
            if (_jobs.ContainsKey(g)) return "reinforcing";
            if (b == null) return "building not found";
            if (b.Faction != f) return "not your building";
            if (!b.Complete) return "under construction";
            if (b.Def.id == "forward_airfield") return "forward base cannot reinforce";
            if (b.UpgradeRemaining > 0) return "upgrading";
            if (!Connected[f].Contains(SectorAt(b.Area.Centre))) return "not connected";
            foreach (var id in g.Members)
                if (b.Area.DistanceTo(Get(id).Flat) > Rules.reinforceRange) return "too far";
            foreach (var pair in g.TargetComposition)
            {
                int count = pair.Value;
                foreach (var id in g.Members) if (Get(id).Def.id == pair.Key) count--;
                if (count <= 0) continue;
                var def = b.Def.produces.Find(d => d != null && d.id == pair.Key);
                if (def == null) return "cannot produce that";
                if (def.techLevel > Economy[f].TechLevel) return "tech level too low";
                cost += count * def.price;
                for (int i = 0; i < count; i++) missing?.Add(def);
            }
            return cost == 0 ? "nothing missing" : "";
        }

        CommandResult Reinforce(GameCommand c)
        {
            var site = GetBuilding(c.TargetEntity);
            var missing = new List<UnitDefinition>();
            string error = CheckReinforcement(c.IssuerFaction, c.Group, site, out _, missing);
            if (error != "") return CommandResult.Refused(error);
            var economy = Economy[c.IssuerFaction];
            float seconds = 0;
            for (int i = 0; i < missing.Count; i++)
            {
                error = economy.TryReserve(missing[i]);
                if (error != "")
                {
                    for (int j = 0; j < i; j++) economy.Refund(missing[j]);
                    return CommandResult.Refused(error);
                }
                seconds += missing[i].buildTime;
            }
            _jobs.Add(c.Group, new Job { Site = site, Missing = missing,
                Ticks = Mathf.CeilToInt(seconds * Rules.reinforcementTimeFactor / TickSeconds) });
            return CommandResult.Done();
        }

        void TickReinforcements()
        {
            if (_jobs.Count == 0) return;
            _finished.Clear();
            foreach (var pair in _jobs)
            {
                var job = pair.Value;
                if (GetBuilding(job.Site.Id) == null ||
                    (Connected[pair.Key.Faction].Contains(SectorAt(job.Site.Area.Centre)) && --job.Ticks <= 0))
                    _finished.Add(pair.Key);
            }
            foreach (var group in _finished)
            {
                var job = _jobs[group];
                var b = job.Site;
                var economy = Economy[group.Faction];
                while (job.Missing.Count > 0)
                {
                    var def = job.Missing[0];
                    bool lost = GetBuilding(b.Id) == null;
                    ParkingSpot spot = null;
                    if (!lost && def.movementKind == MovementKind.FixedWing)
                    {
                        spot = FreeSpot(MainRunway(group.Faction));
                        if (spot == null) break;
                    }
                    job.Missing.RemoveAt(0);
                    if (lost) { economy.Refund(def); continue; }
                    economy.Commit(def);
                    var unit = SpawnAt(def, group.Faction, spot?.Position ?? b.Exit(CountNear(b.Exit(), 20f)), b.Area.Yaw - 90f, spot);
                    group.Members.Add(unit.Id);
                    UnitProduced?.Invoke(b, unit);
                }
                if (job.Missing.Count == 0) _jobs.Remove(group);
            }
        }
    }
}
