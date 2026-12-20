using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Buildings
{
    internal enum TaxiEdge { None, Spur, Lane, EntryLink, ExitLink }

    public sealed class AirfieldLayout
    {
        public readonly BuildingState Field;
        public readonly Vector2 Entry, Exit, NearHold, FarHold;
        public readonly List<ParkingSpot> Spots = new List<ParkingSpot>();

        public AirfieldLayout(BuildingState field)
        {
            Field = field;
            var a = field.Area;
            float lane = field.Def.id == "forward_airfield" ? 16 : a.Half.x + 16;
            Entry = a.Centre - a.Forward * a.Half.y;
            Exit = a.Centre + a.Forward * a.Half.y;
            NearHold = Entry + a.Right * lane;
            FarHold = Exit + a.Right * lane;
        }
    }

    public sealed class ParkingSpot
    {
        public readonly AirfieldLayout Layout;
        public readonly BuildingState Owner;
        public readonly Vector2 Position, Junction;

        public ParkingSpot(AirfieldLayout layout, BuildingState owner, Vector2 position)
        {
            Layout = layout;
            Owner = owner;
            Position = position;
            var axis = layout.Field.Area.Forward;
            Junction = layout.NearHold + axis * Vector2.Dot(position - layout.NearHold, axis);
        }
    }
}
