using System;
using System.Collections.Generic;
using AirRTS.Data;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>
    /// Supplies unit models from prefabs listed by unit id (for example the Codex ground
    /// and helicopter models). Materials whose name starts with <see cref="_teamMaterial"/>
    /// are replaced by a copy in the faction colour. Types without an entry fall through
    /// to the next provider or the grey box.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class PrefabUnitVisualProvider : MonoBehaviour, IUnitVisualProvider
    {
        [Serializable]
        public sealed class Entry
        {
            public string unitId;
            public GameObject prefab;
        }

        [SerializeField] List<Entry> _entries = new List<Entry>();
        [SerializeField] string _teamMaterial = "TeamColor";

        readonly Dictionary<(Material, int), Material> _team = new Dictionary<(Material, int), Material>();

        public IReadOnlyList<Entry> Entries => _entries;

        /// <summary>Sets the prefab list (scene builder).</summary>
        public void Configure(IEnumerable<Entry> entries)
        {
            _entries.Clear();
            _entries.AddRange(entries);
        }

        void Awake() => UnitVisuals.Register(this);

        void OnDestroy()
        {
            UnitVisuals.Unregister(this);
            foreach (var m in _team.Values) if (m) Destroy(m);
        }

        public GameObject CreateModel(UnitDefinition def, int faction, Transform parent)
        {
            GameObject prefab = null;
            foreach (var e in _entries) if (e.unitId == def.id) { prefab = e.prefab; break; }
            if (prefab == null) return null;
            var go = Instantiate(prefab, parent);
            go.name = "Model";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith(_teamMaterial)) continue;
                    if (!_team.TryGetValue((mats[i], faction), out var m))
                    {
                        m = new Material(mats[i]) { name = _teamMaterial + " " + faction, color = UnitVisuals.FactionColors[faction] };
                        _team[(mats[i], faction)] = m;
                    }
                    mats[i] = m;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return go;
        }
    }
}
