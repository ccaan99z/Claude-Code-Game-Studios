using System.Collections.Generic;
using AirRTS.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Astra
{
    /// <summary>
    /// Maps Astra's four aircraft types to the GDD unit list (GDD §6.2).
    /// Şahin = air_fighter, Kuzgun = air_recon (user decision 2026-12-20: Pars, Kuzgun
    /// and Akrep are recon craft and one recon unit is enough). Pars and Akrep are
    /// kept as art but not used by the game.
    /// </summary>
    public static class AstraUnitCatalog
    {
        /// <summary>GDD unit id per Astra type index, or null when there is no match yet.</summary>
        public static readonly string[] GddUnitIds = { "air_fighter", null, "air_recon", null };

        /// <summary>The GDD id for an Astra type, or null.</summary>
        public static string GddUnitId(int astraType) =>
            astraType >= 0 && astraType < GddUnitIds.Length ? GddUnitIds[astraType] : null;
    }

    /// <summary>
    /// Brings the Astra aircraft models and effects into the P0.1 sandbox without
    /// taking over its systems: heights come from the sandbox's shared TerrainQuery,
    /// the camera stays the RTS camera, and the strategic symbols are registered with
    /// the existing StrategicViewController. Aircraft circle their start area as a
    /// visual preview; real movement and orders arrive in P0.2.
    /// F1–F6 play the six Astra effects on the lead friendly aircraft.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class AstraSandboxBridge : MonoBehaviour
    {
        /// <summary>One previewed aircraft.</summary>
        public sealed class Aircraft
        {
            public Transform Model;
            public int Type;
            public int Faction;
            public float Angle;
            public float Radius;
            public GameObject Marker;
            /// <summary>Mirrors Astra's Flight.ammo (8 - type). Not wired to combat yet.</summary>
            public int Ammo;
        }

        const int Sahin = 0, Kuzgun = 2;
        static readonly Color Friendly = new Color(.19f, .89f, .94f), Hostile = new Color(1f, .37f, .28f);

        [SerializeField] SandboxBootstrap _bootstrap;
        [Tooltip("Height above the ground under each aircraft, metres.")]
        [SerializeField] float _altitudeAboveGround = 350f;
        [SerializeField] float _orbitRadius = 650f;
        [Tooltip("Fixed-wing aircraft never hover (GDD §6.1): they keep this speed, m/s.")]
        [SerializeField] float _cruiseSpeed = 110f;
        [SerializeField] float _markerSize = 180f;
        [Tooltip("Turn on post-processing on the RTS camera so the Astra Grade volume applies.")]
        [SerializeField] bool _enablePostProcessing = true;

        readonly List<Aircraft> _aircraft = new List<Aircraft>();
        AstraEffectPlayer _effects;
        Material _friendlyMat, _hostileMat;

        /// <summary>The previewed aircraft, friendly first.</summary>
        public IReadOnlyList<Aircraft> AircraftList => _aircraft;

        /// <summary>The effect player the F-keys use.</summary>
        public AstraEffectPlayer Effects => _effects;

        /// <summary>Sets the sandbox this bridge reads from (used by the editor hook).</summary>
        public void Configure(SandboxBootstrap bootstrap) => _bootstrap = bootstrap;

        void Start()
        {
            if (_bootstrap == null || _bootstrap.Terrain == null)
            {
                Debug.LogError("[Astra] AstraSandboxBridge needs an initialised SandboxBootstrap.");
                enabled = false;
                return;
            }

            var fx = new GameObject("Effects");
            fx.transform.SetParent(transform, false);
            _effects = fx.AddComponent<AstraEffectPlayer>();
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            _friendlyMat = new Material(unlit) { name = "Astra Friendly Symbol" };
            _friendlyMat.SetColor("_BaseColor", Friendly);
            _hostileMat = new Material(unlit) { name = "Astra Hostile Symbol" };
            _hostileMat.SetColor("_BaseColor", Hostile);

            // Only types that map to a GDD unit: 3 fighters + 1 recon for A, 1 + 1 for B.
            Spawn(Sahin, 0, 0f);
            Spawn(Sahin, 0, Mathf.PI * 0.5f);
            Spawn(Sahin, 0, Mathf.PI);
            Spawn(Kuzgun, 0, Mathf.PI * 1.5f);
            Spawn(Sahin, 1, 0f);
            Spawn(Kuzgun, 1, Mathf.PI);

            if (_enablePostProcessing && _bootstrap.CameraController != null &&
                _bootstrap.CameraController.TryGetComponent(out Camera cam))
            {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                cam.allowHDR = true;
            }
            UpdateAircraft(0f);
        }

        /// <summary>Spawns one aircraft circling the start area of <paramref name="faction"/>.</summary>
        public Aircraft Spawn(int type, int faction, float startAngle)
        {
            var prefab = Resources.Load<GameObject>("Astra/" + AstraDemo.Types[type]);
            if (prefab == null)
            {
                Debug.LogError($"[Astra] Prefab Resources/Astra/{AstraDemo.Types[type]} missing. Run Tools > Astra > Create Visual Demo.");
                return null;
            }
            var model = Instantiate(prefab, transform);
            model.name = $"{AstraDemo.Types[type]}_{(faction == 0 ? "A" : "B")}";

            var marker = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(marker.GetComponent<Collider>());
            marker.name = model.name + "_Symbol";
            marker.transform.SetParent(transform, false);
            marker.transform.localScale = Vector3.one * _markerSize;
            marker.GetComponent<MeshRenderer>().sharedMaterial = faction == 0 ? _friendlyMat : _hostileMat;
            _bootstrap.StrategicView.RegisterLayerObject(marker, true);

            var a = new Aircraft
            {
                Model = model.transform, Type = type, Faction = faction, Angle = startAngle,
                Radius = _orbitRadius * (1f + 0.12f * (_aircraft.Count % 3)), Marker = marker, Ammo = 8 - type,
            };
            _aircraft.Add(a);
            return a;
        }

        void Update()
        {
            UpdateAircraft(Time.deltaTime);
            var kb = Keyboard.current;
            if (kb == null || _aircraft.Count == 0) return;
            var keys = new[] { kb.f1Key, kb.f2Key, kb.f3Key, kb.f4Key, kb.f5Key, kb.f6Key };
            for (int i = 0; i < keys.Length; i++)
                if (keys[i].wasPressedThisFrame) PlayEffect((AstraEffect)i);
        }

        /// <summary>Plays an effect on the lead friendly aircraft. A missile uses one round if any remain.</summary>
        public void PlayEffect(AstraEffect kind)
        {
            var lead = _aircraft.Find(x => x.Faction == 0);
            if (lead == null) return;
            if (kind == AstraEffect.Missile && lead.Ammo > 0) lead.Ammo--;
            _effects.Preview(kind, lead.Model);
        }

        void UpdateAircraft(float dt)
        {
            var terrain = _bootstrap.Terrain;
            var map = _bootstrap.Map;
            foreach (var a in _aircraft)
            {
                Vector2 c = map.GetStartArea(a.Faction);
                a.Angle += _cruiseSpeed / a.Radius * dt;
                var p = c + new Vector2(Mathf.Cos(a.Angle), Mathf.Sin(a.Angle)) * a.Radius;
                float ground = terrain.GetHeight(p.x, p.y);
                var pos = new Vector3(p.x, ground + _altitudeAboveGround, p.y);
                // Tangent of a counter-clockwise circle, banked into the turn.
                var heading = new Vector3(-Mathf.Sin(a.Angle), 0f, Mathf.Cos(a.Angle));
                a.Model.SetPositionAndRotation(pos, Quaternion.LookRotation(heading) * Quaternion.Euler(0f, 0f, 20f));
                a.Marker.transform.SetPositionAndRotation(new Vector3(p.x, ground + 40f, p.y),
                    Quaternion.Euler(90f, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg + 45f, 0f));
            }
        }

        void OnDestroy()
        {
            if (_friendlyMat) Destroy(_friendlyMat);
            if (_hostileMat) Destroy(_hostileMat);
        }
    }
}
