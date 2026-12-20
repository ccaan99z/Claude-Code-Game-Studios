using System.Collections.Generic;
using AirRTS.Buildings;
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
        [SerializeField] GameRules _rules;
        [SerializeField] BuildingCatalog _buildingCatalog;
        [Tooltip("Lit material the grey-box unit models are tinted from.")]
        [SerializeField] Material _unitMaterial;
        [Tooltip("Unlit material for strategic symbols and selection rings.")]
        [SerializeField] Material _symbolMaterial;
        [SerializeField] float _symbolSize = 140f;
        [Tooltip("Simulation speed multiplier (sandbox testing).")]
        [SerializeField] float _timeScale = 1f;

        readonly Dictionary<int, UnitView> _views = new Dictionary<int, UnitView>();
        readonly Dictionary<int, BuildingView> _buildingViews = new Dictionary<int, BuildingView>();
        Transform _viewRoot, _buildingRoot;

        public Simulation Sim { get; private set; }
        public SandboxBootstrap Bootstrap => _bootstrap;
        public UnitCatalog Catalog => _catalog;
        public BuildingCatalog BuildingCatalog => _buildingCatalog;
        public float TimeScale { get => _timeScale; set => _timeScale = Mathf.Clamp(value, 0f, 8f); }
        /// <summary>Faction whose sight the views show (fog of war); the controlled faction.</summary>
        public int ViewerFaction { get; set; }
        /// <summary>Shows every unit regardless of fog (sandbox debugging).</summary>
        public bool RevealAll { get; set; }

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

        [SerializeField] SectorMap _sectorMap;
        public void ConfigureSectors(SectorMap map) => _sectorMap = map;

        public void ConfigureEconomy(GameRules rules, BuildingCatalog buildings)
        {
            _rules = rules;
            _buildingCatalog = buildings;
        }

        void Awake()
        {
            Sim = new Simulation(_bootstrap.Terrain, _bootstrap.Map);
            _viewRoot = new GameObject("Units").transform;
            _buildingRoot = new GameObject("Buildings").transform;
            Sim.UnitSpawned += CreateView;
            Sim.UnitRemoved += RemoveView;
            Sim.BuildingAdded += CreateBuildingView;
            Sim.BuildingRemoved += RemoveBuildingView;
            Sim.Fired += OnFired;
            _pings = new RadarPingLayer(_symbolMaterial);
            _tracers = new ShotTracerLayer(_symbolMaterial);
        }

        ShotTracerLayer _tracers;

        RadarPingLayer _pings;
        /// <summary>Radar pings drawn for the viewer (tests).</summary>
        public int RadarPingsShown => _pings != null ? _pings.ActiveCount : 0;
        /// <summary>Shot lines currently drawn (tests).</summary>
        public int TracersShown => _tracers != null ? _tracers.ActiveCount : 0;

        void OnFired(UnitId attacker, UnitId target)
        {
            // A shot line, shown when the viewer sees the shooter or the target.
            int viewer = ViewerFaction;
            bool seen = RevealAll || Sim.IsVisible(viewer, attacker) || Sim.IsVisible(viewer, target);
            if (seen && Sim.TryGetTarget(attacker, out Vector3 from, out _, out int af) && Sim.TryGetTarget(target, out Vector3 to, out _, out _))
                _tracers.Add(from, to, af);
            var a = ViewOf(attacker);
            if (a == null || a.Hidden) return;
            foreach (var p in UnitVisuals.EffectProviders) p.OnFired(a, ViewOf(target));
        }

        void Start()
        {
            if (_rules != null && _buildingCatalog != null) Sim.SetupEconomy(_rules, _buildingCatalog);
            Sim.ConfigureSectors(_sectorMap);
            if (_sectorMap != null) gameObject.AddComponent<SectorMarkers>().Initialize(this, _symbolMaterial);
            if (_scenario != null) SpawnScenario(_scenario);
            Sim.RefreshVisibility();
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

        public double LastTickMs { get; private set; }

        void Update()
        {
            long tick = Sim.TickCount;
            long start = System.Diagnostics.Stopwatch.GetTimestamp();
            Sim.Advance(Time.deltaTime * _timeScale);
            long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
            if (Sim.TickCount > tick)
                LastTickMs = elapsed * 1000d / System.Diagnostics.Stopwatch.Frequency / (Sim.TickCount - tick);
            bool strategic = _bootstrap.StrategicView != null && _bootstrap.StrategicView.ShowingStrategic;
            float a = Sim.Interpolation;
            int viewer = ViewerFaction;
            foreach (var v in _views.Values)
            {
                v.SetHidden(!RevealAll && v.State.Faction != viewer && !Sim.IsVisible(viewer, v.State.Id));
                v.Sync(a, strategic);
            }
            foreach (var b in _buildingViews.Values)
            {
                // Structures once seen stay on the map (classic fog of war).
                b.SetHidden(!RevealAll && b.State.Faction != viewer && !b.State.SeenBy[viewer]);
                b.Sync(strategic);
            }
            _pings.Sync(Sim, viewer, strategic);
            _tracers.Tick(Time.deltaTime);
        }

        /// <summary>The view of a structure, or null.</summary>
        public BuildingView BuildingViewOf(UnitId id) => _buildingViews.TryGetValue(id.Value, out var v) ? v : null;

        /// <summary>All structure views.</summary>
        public IEnumerable<BuildingView> BuildingViews => _buildingViews.Values;

        void CreateBuildingView(BuildingState b)
        {
            var go = new GameObject();
            go.transform.SetParent(_buildingRoot, false);
            var view = go.AddComponent<BuildingView>();
            view.Initialize(b, _unitMaterial, _symbolMaterial, _symbolSize);
            _buildingViews[b.Id.Value] = view;
        }

        void RemoveBuildingView(BuildingState b)
        {
            if (!_buildingViews.TryGetValue(b.Id.Value, out var v)) return;
            _buildingViews.Remove(b.Id.Value);
            if (v != null) Destroy(v.gameObject);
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
