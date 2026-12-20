using System;
using System.Collections.Generic;
using AirRTS.Data;
using UnityEngine;

namespace AirRTS.Core
{
    public sealed class SectorState
    {
        public readonly SectorDefinition Def;
        public int Owner { get; internal set; }
        public int Claimant { get; internal set; } = -1;
        public int CaptureTicks { get; internal set; }
        public readonly int[] KnownOwner = { -1, -1 };
        public SectorState(SectorDefinition def) { Def = def; Owner = def.home; }
    }

    public sealed partial class Simulation
    {
        readonly List<SectorState> _sectors = new List<SectorState>();
        public IReadOnlyList<SectorState> Sectors => _sectors;
        public readonly HashSet<SectorState>[] Connected = { new HashSet<SectorState>(), new HashSet<SectorState>() };
        public readonly int[] VictoryPoints = new int[FactionCount];
        readonly double[] _moneyCarry = new double[FactionCount], _vpCarry = new double[FactionCount];
        public event Action<SectorState, int> SectorCaptured;

        public void ConfigureSectors(SectorMap map)
        {
            _sectors.Clear();
            if (map != null)
                foreach (var d in map.sectors) _sectors.Add(new SectorState(d));
            Reconnect();
        }

        public SectorState SectorAt(Vector2 p)
        {
            SectorState best = null;
            float distance = float.PositiveInfinity;
            foreach (var s in _sectors)
            {
                float d = (p - s.Def.point).sqrMagnitude;
                if (d < distance) { best = s; distance = d; }
            }
            return best;
        }

        void Reconnect()
        {
            for (int f = 0; f < FactionCount; f++)
            {
                var network = Connected[f];
                network.Clear();
                var queue = new Queue<SectorState>();
                foreach (var s in _sectors)
                    if (s.Def.home == f && s.Owner == f && network.Add(s)) queue.Enqueue(s);
                while (queue.Count > 0)
                {
                    var here = queue.Dequeue();
                    foreach (var s in _sectors)
                        if (s.Owner == f && here.Def.neighbours.Contains(s.Def.id) && network.Add(s)) queue.Enqueue(s);
                }
            }
        }

        float Yield(int f, SectorKind kind)
        {
            float total = 0;
            foreach (var s in _sectors)
            {
                if (s.Owner != f || s.Def.kind != kind) continue;
                float rate = s.Def.perMinute;
                if (kind == SectorKind.Economy && !Connected[f].Contains(s)) rate *= Rules.isolatedIncome;
                foreach (var b in _buildings)
                    if (b.Complete && b.Faction == f && b.Def.id == "sector_control" &&
                        Vector2.Distance(b.Area.Centre, s.Def.point) <= s.Def.radius)
                    {
                        rate *= 1 + Rules.controlBonus;
                        break;
                    }
                total += rate;
            }
            return total;
        }

        public float IncomePerMinute(int f) => Yield(f, SectorKind.Economy);

        // Carry in rounds of sixty rate-seconds to avoid repeated division rounding.
        static int Payout(ref double carry, float rate)
        {
            carry += rate;
            int whole = (int)(carry / 60);
            carry -= whole * 60;
            return whole;
        }

        void TickSectors()
        {
            if (Rules == null || _sectors.Count == 0) return;
            foreach (var s in _sectors)
            {
                if (s.Def.home >= 0 && Headquarters(s.Def.home) != null) continue;
                int ground = 0, claimant = -1;
                foreach (var u in _units)
                {
                    if (u.Def.IsAir || Vector2.Distance(u.Flat, s.Def.point) > s.Def.radius) continue;
                    ground |= 1 << u.Faction;
                    if (u.Def.canCapture && u.Faction != s.Owner) claimant = u.Faction;
                }
                if (ground == 3) continue;
                if (claimant != s.Claimant) { s.Claimant = claimant; s.CaptureTicks = 0; }
                if (claimant < 0 || ++s.CaptureTicks * TickSeconds < Rules.captureSeconds) continue;
                if (s.Owner >= 0) s.KnownOwner[s.Owner] = -1;
                s.Owner = claimant;
                s.KnownOwner[claimant] = claimant;
                s.Claimant = -1;
                s.CaptureTicks = 0;
                Reconnect();
                SectorCaptured?.Invoke(s, claimant);
            }

            int seconds = (int)((TickCount + 1) * (double)TickSeconds) - (int)(TickCount * (double)TickSeconds);
            for (; seconds > 0; seconds--)
                for (int f = 0; f < FactionCount; f++)
                {
                    Economy[f].Money += Payout(ref _moneyCarry[f], IncomePerMinute(f));
                    VictoryPoints[f] += Payout(ref _vpCarry[f], Yield(f, SectorKind.Victory));
                }
        }
    }
}
