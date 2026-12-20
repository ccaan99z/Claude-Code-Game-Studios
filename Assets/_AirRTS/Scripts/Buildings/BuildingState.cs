using System.Collections.Generic;
using AirRTS.Data;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Buildings
{
    /// <summary>A rectangle on the ground: centre, half size and yaw (degrees, 0 = +Z).</summary>
    public readonly struct Footprint
    {
        public readonly Vector2 Centre;
        public readonly Vector2 Half;
        public readonly float Yaw;

        public Footprint(Vector2 centre, Vector2 size, float yaw)
        {
            Centre = centre;
            Half = size * 0.5f;
            Yaw = yaw;
        }

        /// <summary>The structure's right axis on the ground.</summary>
        public Vector2 Right => new Vector2(Mathf.Cos(Yaw * Mathf.Deg2Rad), -Mathf.Sin(Yaw * Mathf.Deg2Rad));
        /// <summary>The structure's forward axis on the ground.</summary>
        public Vector2 Forward => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));

        /// <summary>World point of a local offset (x right, y forward).</summary>
        public Vector2 ToWorld(Vector2 local) => Centre + Right * local.x + Forward * local.y;

        /// <summary>True when the world point lies inside, grown by <paramref name="margin"/>.</summary>
        public bool Contains(Vector2 p, float margin = 0f)
        {
            Vector2 d = p - Centre;
            return Mathf.Abs(Vector2.Dot(d, Right)) <= Half.x + margin && Mathf.Abs(Vector2.Dot(d, Forward)) <= Half.y + margin;
        }

        /// <summary>Separating-axis test between two rectangles, each grown by half of <paramref name="gap"/>.</summary>
        public bool Overlaps(in Footprint o, float gap = 0f)
        {
            var axes = new[] { Right, Forward, o.Right, o.Forward };
            Vector2 d = o.Centre - Centre;
            foreach (var ax in axes)
            {
                float ra = Half.x * Mathf.Abs(Vector2.Dot(Right, ax)) + Half.y * Mathf.Abs(Vector2.Dot(Forward, ax));
                float rb = o.Half.x * Mathf.Abs(Vector2.Dot(o.Right, ax)) + o.Half.y * Mathf.Abs(Vector2.Dot(o.Forward, ax));
                if (Mathf.Abs(Vector2.Dot(d, ax)) > ra + rb + gap) return false;
            }
            return true;
        }

        /// <summary>Distance from a point to the rectangle's edge (0 inside).</summary>
        public float DistanceTo(Vector2 p)
        {
            Vector2 d = p - Centre;
            float x = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, Right)) - Half.x);
            float y = Mathf.Max(0f, Mathf.Abs(Vector2.Dot(d, Forward)) - Half.y);
            return Mathf.Sqrt(x * x + y * y);
        }
    }

    /// <summary>A planned slot of a faction's main airfield (GDD §5.1, technical plan §6).</summary>
    public sealed class AirfieldSocket
    {
        public readonly int Index;
        public readonly int Faction;
        public readonly string Kind;
        public readonly Footprint Area;
        /// <summary>The structure standing (or being built) here, or None.</summary>
        public UnitId Occupant = UnitId.None;

        public AirfieldSocket(int index, int faction, string kind, Footprint area)
        {
            Index = index; Faction = faction; Kind = kind; Area = area;
        }

        public int TechLevel = 1;
        public bool IsFree => !Occupant.IsValid;
    }

    /// <summary>One production order. Money is paid and capacity reserved when it is queued.</summary>
    public sealed class ProductionItem
    {
        public readonly UnitDefinition Unit;
        public string Reason = "";
        public float Remaining;
        public ProductionItem(UnitDefinition unit) { Unit = unit; Remaining = unit.buildTime; }
        /// <summary>0..1 progress.</summary>
        public float Progress => Unit.buildTime <= 0f ? 1f : 1f - Remaining / Unit.buildTime;
    }

    /// <summary>
    /// Runtime state of one structure: separate from its definition and its GameObject.
    /// Shares the id space with units, so orders and (from P0.4) targeting can name it.
    /// </summary>
    public sealed class BuildingState
    {
        public float UpgradeRemaining;
        public int Stock;
        public int StockCapacity => Def.stockCapacity;
        public readonly UnitId Id;
        public readonly int Faction;
        public readonly BuildingDefinition Def;
        public readonly Footprint Area;
        public readonly float GroundHeight;
        /// <summary>Airfield socket index, or -1 for free placement.</summary>
        public readonly int Socket;

        public float Hp;
        public bool Alive = true;
        /// <summary>True once construction finished; only then it counts for capacity and production.</summary>
        public bool Complete;
        /// <summary>Construction progress 0..1.</summary>
        public float Progress;
        /// <summary>Money paid for the site (refunded on cancel).</summary>
        public int Paid;
        /// <summary>True while someone is working on the site this tick (for the HUD).</summary>
        public bool Working;
        public readonly List<ProductionItem> Queue = new List<ProductionItem>();
        /// <summary>Per faction: has that faction ever seen this structure (fog of war keeps seen structures on the map).</summary>
        public readonly bool[] SeenBy = new bool[2];
        public float Cooldown;
        /// <summary>Seconds until this structure's next radar sweep.</summary>
        public float RadarTimer;

        public BuildingState(UnitId id, int faction, BuildingDefinition def, Footprint area, float groundHeight, int socket)
        {
            Id = id; Faction = faction; Def = def; Area = area; GroundHeight = groundHeight; Socket = socket;
            Hp = def.maxHp;
        }

        public Vector3 Position => new Vector3(Area.Centre.x, GroundHeight, Area.Centre.y);

        /// <summary>Where produced units appear: in front of the structure's left side.</summary>
        public Vector2 Exit(int slot = 0) => Area.ToWorld(new Vector2(-(Area.Half.x + 18f), -Area.Half.y * 0.5f + (slot % 4) * 14f));
    }
}
