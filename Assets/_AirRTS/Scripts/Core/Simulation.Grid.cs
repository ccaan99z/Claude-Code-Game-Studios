using System.Collections.Generic;
using UnityEngine;

namespace AirRTS.Core
{
    public sealed partial class Simulation
    {
        // Edge buckets also hold objects outside the sandbox. Exact range tests follow.
        sealed class SpatialGrid
        {
            const int Side = 16;
            readonly List<int>[] _cells = new List<int>[Side * Side];
            readonly List<int> _near = new();
            public float Sight, Padding;

            static int Cell(float x) => Mathf.Clamp(Mathf.FloorToInt(x / 500f), 0, Side - 1);

            public void Clear()
            {
                foreach (var cell in _cells) cell?.Clear();
                Sight = Padding = 0;
            }

            public void Add(int index, Vector3 p, float sight, float padding = 0)
            {
                (_cells[Cell(p.x) + Side * Cell(p.z)] ??= new List<int>()).Add(index);
                Sight = Mathf.Max(Sight, sight);
                Padding = Mathf.Max(Padding, padding);
            }

            // Scratch results are consumed immediately before any other query.
            public List<int> Near(Vector3 p, float radius)
            {
                _near.Clear();
                int xmax = Cell(p.x + radius), zmax = Cell(p.z + radius);
                for (int z = Cell(p.z - radius); z <= zmax; z++)
                    for (int x = Cell(p.x - radius); x <= xmax; x++)
                    {
                        var cell = _cells[x + Side * z];
                        if (cell != null) _near.AddRange(cell);
                    }
                return _near;
            }
        }

        readonly SpatialGrid[] _mobile = { new(), new() };
        readonly SpatialGrid[] _fixed = { new(), new() };

        void IndexCombatants()
        {
            foreach (var grid in _mobile) grid.Clear();
            foreach (var grid in _fixed) grid.Clear();
            for (int i = 0; i < _units.Count; i++)
            {
                var u = _units[i];
                _mobile[u.Faction].Add(i, u.Position, u.Def.sightRange);
            }
            for (int i = 0; i < _buildings.Count; i++)
            {
                var b = _buildings[i];
                _fixed[b.Faction].Add(i, b.Position, b.Def.sightRange, b.Area.Half.magnitude);
            }
        }
    }
}
