using System.Collections.Generic;
using AirRTS.Data;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Core
{
    /// <summary>
    /// Runs the match in a scene: owns the <see cref="Simulation"/>, spawns the scenario's
    /// starting forces for both factions and keeps one <see cref="UnitView"/> per unit.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] SandboxBootstrap _bootstrap;
        [SerializeField] UnitCatalog _catalog;
        [SerializeField] SandboxScenario _scenario;
        [Tooltip("Lit material the grey-box unit models are tinted from.")]
        [SerializeField] Material _unitMaterial;
        [Tooltip("Unlit material for strategic symbols and selection rings.")]
        [SerializeField] Material _symbolMaterial;
        [SerializeField] float _symbolSize = 140f;
        [Tooltip("Simulation speed multiplier (sandbox testing).")]
        [SerializeField] float _timeScale = 1f;

        readonly Dictionary<int, UnitView> _views = new Dictionary<int, UnitView>();
        Transform _viewRoot;

        public Simulation Sim { get; private set; }
        public SandboxBootstrap Bootstrap => _bootstrap;
        public UnitCatalog Catalog => _catalog;
        public float TimeScale { get => _timeScale; set => _timeScale = Mathf.Clamp(value, 0f, 8f); }

        /// <summary>Raised after the starting forces exist.</summary>
        public event System.Action Started;

        /// <summary>Sets the references the scene builder serialises.</summary>
        public void Configure(SandboxBootstrap bootstrap, UnitCatalog catalog, SandboxScenario scenario, Material unitMaterial, Material symbolMaterial)
        {
            _bootstrap = bootstrap;
            _catalog = catalog;
            _scenario = scenario;
            _unitMaterial = unitMaterial;
            _symbolMaterial = symbolMaterial;
        }

        void Awake()
        {
            Sim = new Simulation(_bootstrap.Terrain, _bootstrap.Map);
            _viewRoot = new GameObject("Units").transform;
            Sim.UnitSpawned += CreateView;
            Sim.UnitRemoved += RemoveView;
        }

        void Start()
        {
            if (_scenario != null) SpawnScenario(_scenario);
            Started?.Invoke();
        }

        /// <summary>Spawns the scenario for both factions (B mirrored through the map centre).</summary>
        public void SpawnScenario(SandboxScenario scenario)
        {
            var map = _bootstrap.Map;
            for (int f = 0; f < Simulation.FactionCount; f++)
            {
                Vector2 home = map.GetStartArea(f);
                float sign = f == 0 ? 1f : -1f;
                // Face the map centre.
                Vector2 toCentre = map.Center - home;
                float heading = Mathf.Atan2(toCentre.x, toCentre.y) * Mathf.Rad2Deg;
                foreach (var e in scenario.startingForces)
                {
                    if (e.unit == null) continue;
                    for (int i = 0; i < e.count; i++)
                    {
                        Vector2 p = home + sign * (e.offset + e.spacing * i);
                        Sim.Spawn(e.unit, f, p, heading);
                    }
                }
            }
        }

        void Update()
        {
            Sim.Advance(Time.deltaTime * _timeScale);
            bool strategic = _bootstrap.StrategicView != null && _bootstrap.StrategicView.ShowingStrategic;
            float a = Sim.Interpolation;
            foreach (var v in _views.Values) v.Sync(a, strategic);
        }

        /// <summary>The view of a unit, or null.</summary>
        public UnitView ViewOf(UnitId id) => _views.TryGetValue(id.Value, out var v) ? v : null;

        /// <summary>All unit views.</summary>
        public IEnumerable<UnitView> Views => _views.Values;

        void CreateView(UnitState u)
        {
            var go = new GameObject();
            go.transform.SetParent(_viewRoot, false);
            var view = go.AddComponent<UnitView>();
            view.Initialize(u, _unitMaterial, _symbolMaterial, _symbolSize);
            _views[u.Id.Value] = view;
        }

        void RemoveView(UnitState u)
        {
            if (!_views.TryGetValue(u.Id.Value, out var v)) return;
            _views.Remove(u.Id.Value);
            foreach (var p in UnitVisuals.EffectProviders) p.OnDestroyed(v);
            if (v != null) Destroy(v.gameObject);
        }
    }
}
