using System.Collections.Generic;
using AirRTS.World;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>A ford: a shallow crossing with a bank point on each side of the river.</summary>
    public readonly struct FordCrossing
    {
        public readonly Vector2 BankLow, Centre, BankHigh;
        public FordCrossing(Vector2 bankLow, Vector2 centre, Vector2 bankHigh)
        {
            BankLow = bankLow; Centre = centre; BankHigh = bankHigh;
        }

        /// <summary>The fords of a map definition.</summary>
        public static List<FordCrossing> FromMap(MapDefinition map)
        {
            var list = new List<FordCrossing>();
            for (int i = 0; i < map.FordCount; i++)
            {
                map.GetFordBanks(i, out var lo, out var hi);
                list.Add(new FordCrossing(lo, map.GetFord(i), hi));
            }
            return list;
        }
    }

    /// <summary>
    /// Coarse ground routes (technical plan §5: "kaba rota + yerel hareket"). A straight
    /// line is used when it stays out of deep water; otherwise the route goes over the
    /// ford with the shortest total distance. Roads and slopes come later.
    /// </summary>
    public static class GroundPathing
    {
        const float SampleStep = 20f;

        /// <summary>True when the straight segment never dips below the water level.</summary>
        public static bool IsDry(ITerrainQuery terrain, Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(len / SampleStep));
            for (int i = 0; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                if (terrain.GetHeight(p.x, p.y) < terrain.WaterLevel) return false;
            }
            return true;
        }

        /// <summary>
        /// Fills <paramref name="path"/> with waypoints from <paramref name="from"/> to
        /// <paramref name="to"/>. Returns false (path empty) when the destination is in
        /// water or no ford connects the two points.
        /// </summary>
        public static bool Plan(ITerrainQuery terrain, IReadOnlyList<FordCrossing> fords, Vector2 from, Vector2 to, List<Vector3> path)
        {
            path.Clear();
            if (terrain.GetHeight(to.x, to.y) < terrain.WaterLevel) return false;
            if (IsDry(terrain, from, to)) { Add(terrain, path, to); return true; }

            float best = float.MaxValue;
            int bestFord = -1;
            bool lowFirst = true;
            for (int i = 0; i < fords.Count; i++)
            {
                var f = fords[i];
                for (int k = 0; k < 2; k++)
                {
                    Vector2 a = k == 0 ? f.BankLow : f.BankHigh;
                    Vector2 b = k == 0 ? f.BankHigh : f.BankLow;
                    if (!IsDry(terrain, from, a) || !IsDry(terrain, b, to)) continue;
                    float d = Vector2.Distance(from, a) + Vector2.Distance(a, b) + Vector2.Distance(b, to);
                    if (d < best) { best = d; bestFord = i; lowFirst = k == 0; }
                }
            }
            // Irregular shores can block a diagonal approach to a ford.
            // Extend the approach along its axis only over verified dry ground.
            if (bestFord < 0)
            {
                foreach (var crossing in fords)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        var entry = k == 0 ? crossing.BankLow : crossing.BankHigh;
                        var exit = k == 0 ? crossing.BankHigh : crossing.BankLow;
                        if (!Approach(terrain, from, entry, crossing.Centre, out var a) ||
                            !Approach(terrain, to, exit, crossing.Centre, out var b)) continue;
                        if (a != entry) Add(terrain, path, a);
                        Add(terrain, path, entry);
                        Add(terrain, path, crossing.Centre);
                        Add(terrain, path, exit);
                        if (b != exit) Add(terrain, path, b);
                        Add(terrain, path, to);
                        return true;
                    }
                }
                return false;
            }
            var ford = fords[bestFord];
            Add(terrain, path, lowFirst ? ford.BankLow : ford.BankHigh);
            Add(terrain, path, ford.Centre);
            Add(terrain, path, lowFirst ? ford.BankHigh : ford.BankLow);
            Add(terrain, path, to);
            return true;
        }

        // Allow for a vehicle turning before reaching the exact waypoint.
        static bool ClearApproach(ITerrainQuery terrain, Vector2 point, Vector2 via)
        {
            var delta = via - point;
            var offset = new Vector2(-delta.y, delta.x).normalized * UnitMovement.ArriveDistance;
            int count = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 2f));
            for (int i = 0; i <= count; i++)
            {
                var p = point + delta * (i / (float)count);
                if (terrain.GetHeight(p.x, p.y) < terrain.WaterLevel ||
                    terrain.GetHeight(p.x + offset.x, p.y + offset.y) < terrain.WaterLevel ||
                    terrain.GetHeight(p.x - offset.x, p.y - offset.y) < terrain.WaterLevel) return false;
            }
            return true;
        }

        static bool Approach(ITerrainQuery terrain, Vector2 point, Vector2 bank, Vector2 centre, out Vector2 via)
        {
            via = bank;
            var step = (bank - centre).normalized * SampleStep;
            for (int i = 0; i <= 32; i++)
            {
                if (IsDry(terrain, point, via) && ClearApproach(terrain, point, via)) return true;
                var next = via + step;
                if (next.x < 0 || next.y < 0 || next.x > terrain.MapSize || next.y > terrain.MapSize ||
                    !IsDry(terrain, via, next)) break;
                via = next;
            }
            return false;
        }

        static void Add(ITerrainQuery terrain, List<Vector3> path, Vector2 p) =>
            path.Add(new Vector3(p.x, terrain.GetHeight(p.x, p.y), p.y));
    }
}
