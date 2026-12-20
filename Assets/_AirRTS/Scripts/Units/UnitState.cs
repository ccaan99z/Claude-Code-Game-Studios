using System;
using System.Collections.Generic;
using AirRTS.Data;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>Stable id of a simulated entity (the plan's EntityId; renamed because UnityEngine.EntityId exists). 0 is "none".</summary>
    [Serializable]
    public readonly struct UnitId : IEquatable<UnitId>
    {
        public readonly int Value;
        public UnitId(int value) { Value = value; }
        public static readonly UnitId None = new UnitId(0);
        public bool IsValid => Value != 0;
        public bool Equals(UnitId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is UnitId o && Equals(o);
        public override int GetHashCode() => Value;
        public static bool operator ==(UnitId a, UnitId b) => a.Value == b.Value;
        public static bool operator !=(UnitId a, UnitId b) => a.Value != b.Value;
        public override string ToString() => "#" + Value;
    }

    /// <summary>What a unit is currently doing.</summary>
    public enum FlightState { Airborne, Parked, TaxiOut, Holding, Takeoff, Approach, Landing, TaxiIn }

    public enum UnitOrder { Idle = 0, Move = 1, Attack = 2 }

    /// <summary>
    /// Runtime state of one unit (technical plan §3.1): separate from its definition and
    /// from any GameObject. Views read it; only the simulation writes it.
    /// </summary>
    public sealed class UnitState
    {
        public readonly UnitId Id;
        public readonly int Faction;
        public readonly UnitDefinition Def;

        public FlightState Flight { get; internal set; }
        internal AirRTS.Buildings.ParkingSpot Spot;
        internal AirRTS.Buildings.TaxiEdge Edge;
        internal long Ticket;
        internal int Leg;
        internal float Roll;
        public float Hp;
        public int Ammo;
        public int Cargo;
        internal float Refill;
        public AirRTS.Core.SupplyRoute Route { get; internal set; }
        public Vector3 Position;
        /// <summary>Position at the previous tick, for view interpolation.</summary>
        public Vector3 PreviousPosition;
        /// <summary>Heading in degrees, 0 = +Z, clockwise.</summary>
        public float Heading;
        public float Speed;
        public bool Alive = true;

        public UnitOrder Order = UnitOrder.Idle;
        /// <summary>Remaining waypoints of the current move (ground routes may pass a ford).</summary>
        public readonly List<Vector3> Path = new List<Vector3>();
        /// <summary>Fixed-wing aircraft circle this point when they have nothing else to do.</summary>
        public Vector3 LoiterCentre;
        public UnitId AttackTarget;
        public float Cooldown;
        /// <summary>Seconds until an attacking unit re-plans its approach to a moving target.</summary>
        public float RepathTimer;
        /// <summary>Last reason a move could not be carried out, for the HUD; empty when fine.</summary>
        public string Blocked = "";

        public UnitState(UnitId id, int faction, UnitDefinition def, Vector3 position, float heading)
        {
            Id = id;
            Faction = faction;
            Def = def;
            Hp = def.maxHp;
            Ammo = def.ammoCapacity;
            Position = PreviousPosition = position;
            Heading = heading;
            LoiterCentre = position;
            if (def.movementKind == MovementKind.FixedWing) Speed = def.minSpeed;
        }

        /// <summary>Unit vector of the current heading on the XZ plane.</summary>
        public Vector3 Forward => Quaternion.Euler(0f, Heading, 0f) * Vector3.forward;

        /// <summary>Position on the XZ plane.</summary>
        public Vector2 Flat => new Vector2(Position.x, Position.z);
    }
}
