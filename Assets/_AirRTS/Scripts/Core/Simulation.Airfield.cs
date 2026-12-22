using System.Collections.Generic;
using AirRTS.Buildings;
using AirRTS.Data;
using AirRTS.Orders;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Core
{
    public sealed partial class Simulation
    {
        readonly Dictionary<BuildingState, AirfieldLayout> _fields = new Dictionary<BuildingState, AirfieldLayout>();
        long _ticket;

        BuildingState MainRunway(int faction) =>
            _buildings.Find(b => b.Complete && b.Faction == faction && b.Def.id == "runway");

        void RegisterFacility(BuildingState b)
        {
            var a = b.Area;
            if (b.Def.id == "runway" || b.Def.id == "forward_airfield" || b.Def.id == "helipad")
            {
                var layout = new AirfieldLayout(b);
                _fields.Add(b, layout);
                if (b.Def.id == "runway")
                {
                    foreach (var other in BuildingsOf(b.Faction))
                        if (other.Complete) AddModule(layout, other);
                }
                else if (b.Def.id == "helipad") layout.Spots.Add(new ParkingSpot(layout, b, a.Centre));
                else for (int i = 0; i < 4; ++i)
                    layout.Spots.Add(new ParkingSpot(layout, b, a.ToWorld(new Vector2(32, -90 + 60 * i))));
            }
            else if (MainRunway(b.Faction) is BuildingState field) AddModule(_fields[field], b);
        }

        void AddModule(AirfieldLayout layout, BuildingState b)
        {
            var a = b.Area;
            if (b.Def.id == "hangar")
            {
                if (Map != null && Map.dedicatedAircraftBays)
                {
                    layout.Spots.Add(new ParkingSpot(layout, b, a.ToWorld(new Vector2(-a.Half.x, 0))));
                    return;
                }
                for (int i = -1; i <= 1; i += 2)
                    layout.Spots.Add(new ParkingSpot(layout, b, a.ToWorld(new Vector2(-a.Half.x, i * 14))));
            }
            else if (b.Def.id == "airbase_parking_spot" || b.Def.id == "airbase_revetment")
                layout.Spots.Add(new ParkingSpot(layout, b, a.Centre));
        }

        // Live aircraft are the reservation ledger. Removal automatically frees all resources.
        ParkingSpot FreeSpot(BuildingState field, BuildingState owner = null)
        {
            if (field == null || !_fields.TryGetValue(field, out var layout)) return null;
            foreach (var spot in layout.Spots)
                if ((owner == null || spot.Owner == owner) && !_units.Exists(u => u.Spot == spot)) return spot;
            return null;
        }

        void LoseFacility(BuildingState b)
        {
            _fields.Remove(b);
            foreach (var layout in _fields.Values) layout.Spots.RemoveAll(s => s.Owner == b);
            foreach (var u in _units)
                if (u.Spot != null && (u.Spot.Owner == b || u.Spot.Layout.Field == b))
                    Fly(u);
        }

        void Fly(UnitState u)
        {
            u.Edge = TaxiEdge.None;
            u.Spot = null;
            u.Flight = FlightState.Airborne;
            u.Speed = Mathf.Max(u.Def.minSpeed, u.Speed);
            u.LoiterCentre = u.Position;
        }

        void Park(UnitState u)
        {
            u.Edge = TaxiEdge.None;
            u.Flight = FlightState.Parked;
            u.Speed = 0;
            SetPosition(u, u.Spot.Position, 0);
            if (u.Order != UnitOrder.Idle) Depart(u);
        }

        void Depart(UnitState u)
        {
            if (u.Flight == FlightState.Approach) Fly(u);
            if (u.Flight != FlightState.Parked) return;
            if (u.Def.movementKind == MovementKind.Helicopter) { Fly(u); return; }
            u.Ticket = ++_ticket;
            u.Leg = 0;
            u.Flight = FlightState.TaxiOut;
        }

        void CancelFlight(UnitState u)
        {
            if (u.Flight == FlightState.Approach) Fly(u);
            else if (u.Flight == FlightState.Holding && u.Edge == TaxiEdge.EntryLink)
            {
                u.Leg = -1;
                u.Flight = FlightState.TaxiIn;
            }
            else if (u.Flight == FlightState.TaxiOut || u.Flight == FlightState.Holding)
            {
                u.Leg = u.Leg == 0 ? 2 : 1;
                u.Flight = FlightState.TaxiIn;
            }
        }

        string FlightCommand(UnitState u, GameCommand cmd)
        {
            if (!u.Def.IsAir) return "not aircraft";
            if (cmd.Type == CommandType.TakeOff)
            {
                if (u.Flight != FlightState.Parked) return "not parked";
                Depart(u);
                return "";
            }
            if (u.Flight != FlightState.Airborne) return "not airborne";
            var b = GetBuilding(cmd.TargetEntity);
            if (b != null && b.Faction != u.Faction) return "not your airfield";
            if (b == null || !b.Complete || !_fields.ContainsKey(b) ||
                (b.Def.id == "helipad") != (u.Def.movementKind == MovementKind.Helicopter))
                return "airfield not ready";
            var spot = FreeSpot(b);
            if (spot == null) return "no parking";
            StopUnit(u);
            u.Route = null;
            u.Spot = spot;
            u.Ticket = ++_ticket;
            u.Leg = 0;
            u.Flight = FlightState.Approach;
            return "";
        }

        // Each spur is private to its reserved spot. The parallel line and its end
        // links are shared. Release the line as soon as the aircraft turns off it.
        bool HasPriority(UnitState u)
        {
            foreach (var v in _units)
            {
                if (v == u || v.Spot?.Layout != u.Spot.Layout || v.Flight == FlightState.Parked) continue;
                if (v.Flight == FlightState.TaxiIn)
                {
                    if (v.Leg < 2) return false;
                    continue;
                }
                if (v.Ticket < u.Ticket && !(v.Flight == FlightState.Takeoff &&
                    u.Flight == FlightState.TaxiOut)) return false;
            }
            return true;
        }

        bool Taxi(UnitState u, TaxiEdge edge, Vector2 target, float dt)
        {
            if (u.Edge != edge && edge != TaxiEdge.Spur)
                foreach (var v in _units)
                    if (v != u && v.Edge == edge && v.Spot?.Layout == u.Spot.Layout)
                    {
                        u.Speed = 0;
                        return false;
                    }

            u.Edge = edge;
            if (!Travel(u, target, Rules?.taxiSpeed ?? 12, dt)) return false;
            u.Edge = TaxiEdge.None;
            u.Speed = 0;
            return true;
        }

        void SetPosition(UnitState u, Vector2 p, float altitude)
        {
            u.Position = new Vector3(p.x, Terrain.GetHeight(p.x, p.y) + altitude, p.y);
        }

        bool Travel(UnitState u, Vector2 target, float speed, float dt, float altitude = 0)
        {
            var delta = target - u.Flat;
            if (delta.sqrMagnitude > 0.001f) u.Heading = Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg;
            u.Speed = speed;
            var p = Vector2.MoveTowards(u.Flat, target, speed * dt);
            SetPosition(u, p, altitude);
            return p == target;
        }

        void StepFlight(UnitState u, float dt)
        {
            if (u.Flight == FlightState.Airborne)
            {
                UnitMovement.Step(u, Terrain, dt);
                return;
            }
            u.PreviousPosition = u.Position;
            if (u.Flight == FlightState.Parked) return;
            var s = u.Spot;
            var a = s.Layout;
            float min = Mathf.Max(1, u.Def.minSpeed);
            switch (u.Flight)
            {
                case FlightState.TaxiOut:
                    if (!HasPriority(u)) return;
                    if (Taxi(u, u.Leg == 0 ? TaxiEdge.Spur : TaxiEdge.Lane,
                        u.Leg == 0 ? s.Junction : a.NearHold, dt) && ++u.Leg == 2)
                    {
                        u.Speed = 0;
                        u.Flight = FlightState.Holding;
                    }
                    break;
                case FlightState.Holding:
                    if (HasPriority(u) && Taxi(u, TaxiEdge.EntryLink, a.Entry, dt))
                    {
                        u.Leg = 0;
                        u.Roll = 0;
                        u.Flight = FlightState.Takeoff;
                    }
                    break;
                case FlightState.Approach:
                    if (u.Def.movementKind == MovementKind.Helicopter)
                    {
                        float height = Mathf.Min(u.Def.cruiseAltitude, Vector2.Distance(u.Flat, s.Position));
                        if (Travel(u, s.Position, u.Def.maxSpeed, dt, height)) Park(u);
                        return;
                    }
                    if (!HasPriority(u)) { UnitMovement.Step(u, Terrain, dt); return; }
                    var final = a.Entry - a.Field.Area.Forward * 600;
                    if (u.Leg == 0 && u.Flat == final) u.Leg = 1;
                    float heightAboveGround = u.Position.y - Terrain.GetHeight(u.Position.x, u.Position.z);
                    float alt = u.Leg == 0 ? Mathf.MoveTowards(heightAboveGround, u.Def.cruiseAltitude, dt * 40) :
                        heightAboveGround * Mathf.Clamp01(1 - min * dt / Mathf.Max(0.01f, Vector2.Distance(u.Flat, a.Entry)));
                    if (Travel(u, u.Leg == 0 ? final : a.Entry, min, dt, alt) && ++u.Leg == 2)
                    {
                        u.Flight = FlightState.Landing;
                        u.Roll = 0;
                    }
                    break;
                case FlightState.Takeoff:
                    Roll(u, a, min, dt, true);
                    break;
                case FlightState.Landing:
                    Roll(u, a, min, dt, false);
                    break;
                case FlightState.TaxiIn:
                    if (u.Leg == -1)
                    {
                        if (Taxi(u, TaxiEdge.EntryLink, a.NearHold, dt)) u.Leg = 1;
                        return;
                    }
                    var next = u.Leg == 0 ? a.FarHold : u.Leg == 1 ? s.Junction : s.Position;
                    var edge = u.Leg == 0 ? TaxiEdge.ExitLink : u.Leg == 1 ? TaxiEdge.Lane : TaxiEdge.Spur;
                    if (Taxi(u, edge, next, dt) && ++u.Leg == 3) Park(u);
                    break;
            }
        }

        void Roll(UnitState u, AirfieldLayout a, float min, float dt, bool departing)
        {
            float length = Vector2.Distance(a.Entry, a.Exit);
            // Arrivals coast to the braking point so they stop at the far taxi link.
            float duration = Mathf.Min(Rules?.runwayOccupySeconds ?? 8, 2 * length / min);
            float distance = min * duration * 0.5f;
            float coast = departing ? 0 : (length - distance) / min;
            u.Roll += dt;
            float t = Mathf.Clamp01((u.Roll - coast) / duration);
            float fraction = departing ? t * t : t * (2 - t);
            u.Heading = a.Field.Area.Yaw;
            u.Speed = min * (departing ? t : 1 - t);
            float along = Mathf.Min(coast, u.Roll) * min + distance * fraction;
            SetPosition(u, a.Entry + a.Field.Area.Forward * along, 0);
            if (t < 1) return;
            if (departing) Fly(u);
            else { u.Leg = 0; u.Flight = FlightState.TaxiIn; }
        }
    }
}
