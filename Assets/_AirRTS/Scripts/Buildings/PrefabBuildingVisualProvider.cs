using System;
using System.Collections.Generic;
using AirRTS.Data;
using UnityEngine;

using AirRTS.Units;

namespace AirRTS.Buildings
{
    public interface IBuildingVisualProvider
    {
        GameObject CreateModel(BuildingDefinition def, int faction, Transform parent);
    }

    public static class BuildingVisuals
    {
        static readonly List<IBuildingVisualProvider> Providers = new();
        public static void Register(IBuildingVisualProvider p)
        {
            if (!Providers.Contains(p)) Providers.Insert(0, p);
        }
        public static void Unregister(IBuildingVisualProvider p) => Providers.Remove(p);

        public static GameObject CreateModel(BuildingState state, Transform parent)
        {
            foreach (var provider in Providers)
            {
                var model = provider.CreateModel(state.Def, state.Faction, parent);
                if (model != null) return model;
            }
            return null;
        }
    }

    [DefaultExecutionOrder(-60)]
    public sealed class PrefabBuildingVisualProvider : MonoBehaviour, IBuildingVisualProvider
    {
        [Serializable]
        public sealed class Entry
        {
            public string buildingId;
            public GameObject prefab;
        }

        [SerializeField] List<Entry> _entries = new List<Entry>();

        readonly Dictionary<(Material, int), Material> _team = new Dictionary<(Material, int), Material>();

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>Sets the prefab list (scene builder).</summary>
        public void Configure(IEnumerable<Entry> entries)
        {
            _entries.Clear();
            _entries.AddRange(entries);
        }

        void Awake() => BuildingVisuals.Register(this);

        void OnDestroy()
        {
            BuildingVisuals.Unregister(this);
            foreach (var m in _team.Values) if (m) Destroy(m);
        }

        public GameObject CreateModel(BuildingDefinition def, int faction, Transform parent)
        {
            GameObject prefab = null;
            foreach (var e in _entries) if (e.buildingId == def.id) { prefab = e.prefab; break; }
            if (prefab == null) return null;
            // Measure before parenting so yaw cannot inflate the footprint.
            var go = Instantiate(prefab, Vector3.zero, Quaternion.identity);
            go.name = "Model";
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                bounds.Encapsulate(r.bounds);
                if (r.name != "TeamColor" || !r.sharedMaterial) continue;
                var source = r.sharedMaterial;
                if (!_team.TryGetValue((source, faction), out var tint))
                {
                    tint = new Material(source) { name = $"TeamColor {faction}", color = UnitVisuals.FactionColors[faction] };
                    _team.Add((source, faction), tint);
                }
                r.sharedMaterial = tint;
            }
            if (bounds.size.x > 0 && bounds.size.z > 0)
                go.transform.localScale = Vector3.Scale(go.transform.localScale,
                    new Vector3(def.footprint.x / bounds.size.x, 1, def.footprint.y / bounds.size.z));
            go.transform.SetParent(parent, false);
            return go;
        }
    }
}
