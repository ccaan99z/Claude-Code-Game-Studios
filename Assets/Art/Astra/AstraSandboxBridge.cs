using System.Collections.Generic;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.InputControl;
using AirRTS.Units;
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

        /// <summary>The Astra type index for a GDD unit id, or -1.</summary>
        public static int AstraType(string gddUnitId) =>
            string.IsNullOrEmpty(gddUnitId) ? -1 : System.Array.IndexOf(GddUnitIds, gddUnitId);
    }

    /// <summary>
    /// Art layer for the game's units: supplies the Astra models for the unit types in
    /// <see cref="AstraUnitCatalog"/> (with the Stripe material tinted in the faction
    /// colour) and plays Astra effects when units fire or are destroyed. It owns no units
    /// and changes no game state. F1–F6 preview the six effects on the first selected
    /// unit (or the first own aircraft).
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class AstraSandboxBridge : MonoBehaviour, IUnitVisualProvider, IUnitEffectProvider
    {
        [SerializeField] SandboxBootstrap _bootstrap;
        [Tooltip("Turn on post-processing on the RTS camera so the Astra Grade volume applies.")]
        [SerializeField] bool _enablePostProcessing = true;

        AstraEffectPlayer _effects;
        GameSession _session;
        SelectionController _selection;
        readonly Dictionary<(Material, int), Material> _stripes = new Dictionary<(Material, int), Material>();

        /// <summary>The effect player the F-keys and combat events use.</summary>
        public AstraEffectPlayer Effects => _effects;

        /// <summary>Sets the sandbox this bridge belongs to (used by the editor hook).</summary>
        public void Configure(SandboxBootstrap bootstrap) => _bootstrap = bootstrap;

        void Awake()
        {
            // Runs before GameSession (order -50) spawns the starting forces.
            UnitVisuals.Register((IUnitVisualProvider)this);
            UnitVisuals.Register((IUnitEffectProvider)this);
            var fx = new GameObject("Effects");
            fx.transform.SetParent(transform, false);
            _effects = fx.AddComponent<AstraEffectPlayer>();
        }

        void Start()
        {
            _session = FindAnyObjectByType<GameSession>();
            _selection = FindAnyObjectByType<SelectionController>();
            if (_enablePostProcessing && _bootstrap != null && _bootstrap.CameraController != null &&
                _bootstrap.CameraController.TryGetComponent(out Camera cam))
            {
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                cam.allowHDR = true;
            }
        }

        void OnDestroy()
        {
            UnitVisuals.Unregister((IUnitVisualProvider)this);
            UnitVisuals.Unregister((IUnitEffectProvider)this);
            foreach (var m in _stripes.Values) if (m) Destroy(m);
        }

        /// <inheritdoc/>
        public GameObject CreateModel(UnitDefinition def, int faction, Transform parent)
        {
            int type = AstraUnitCatalog.AstraType(def.id);
            if (type < 0) return null;
            var prefab = Resources.Load<GameObject>("Astra/" + AstraDemo.Types[type]);
            if (prefab == null)
            {
                Debug.LogError($"[Astra] Prefab Resources/Astra/{AstraDemo.Types[type]} missing. Run Tools > Astra > Create Visual Demo.");
                return null;
            }
            var go = Instantiate(prefab, parent);
            go.name = "Model";
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            TintStripes(go, faction);
            return go;
        }

        void TintStripes(GameObject go, int faction)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("Stripe")) continue;
                    var key = (mats[i], faction);
                    if (!_stripes.TryGetValue(key, out var team))
                    {
                        team = new Material(mats[i]) { name = "Stripe " + faction };
                        team.color = UnitVisuals.FactionColors[faction];
                        _stripes[key] = team;
                    }
                    mats[i] = team;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <inheritdoc/>
        public void OnFired(UnitView attacker, UnitView target)
        {
            if (attacker == null || attacker.Hidden) return;
            var kind = attacker.State.Def.movementKind == MovementKind.FixedWing ? AstraEffect.Missile : AstraEffect.Tracer;
            _effects.Preview(kind, attacker.transform);
        }

        /// <inheritdoc/>
        public void OnDestroyed(UnitView unit)
        {
            if (unit == null || unit.Hidden) return;
            _effects.Preview(unit.State.Def.IsAir ? AstraEffect.CrashSmoke : AstraEffect.Explosion, unit.transform);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var keys = new[] { kb.f1Key, kb.f2Key, kb.f3Key, kb.f4Key, kb.f5Key, kb.f6Key };
            for (int i = 0; i < keys.Length; i++)
                if (keys[i].wasPressedThisFrame) PlayEffect((AstraEffect)i);
        }

        /// <summary>Plays an effect on the first selected unit, or on the first own aircraft.</summary>
        public void PlayEffect(AstraEffect kind)
        {
            var view = PreviewTarget();
            if (view != null) _effects.Preview(kind, view.transform);
        }

        UnitView PreviewTarget()
        {
            if (_session == null) return null;
            if (_selection != null)
                foreach (var u in _selection.SelectedUnits) return _session.ViewOf(u.Id);
            int f = _selection != null ? _selection.ControlledFaction : 0;
            foreach (var v in _session.Views)
                if (v.State.Faction == f && v.State.Def.IsAir) return v;
            return null;
        }
    }
}
