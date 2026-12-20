using System.Collections.Generic;
using AirRTS.Data;
using UnityEngine;

namespace AirRTS.Units
{
    /// <summary>
    /// Supplies a model for a unit type. Art packages (for example Astra) register one so
    /// the game code does not depend on them. Return null to let the next provider or the
    /// grey-box fallback handle the type.
    /// </summary>
    public interface IUnitVisualProvider
    {
        GameObject CreateModel(UnitDefinition def, int faction, Transform parent);
    }

    /// <summary>Optional hooks for art packages that want to show combat effects.</summary>
    public interface IUnitEffectProvider
    {
        void OnFired(UnitView attacker, UnitView target);
        void OnDestroyed(UnitView unit);
    }

    /// <summary>Builds unit models: registered providers first, then simple grey-box shapes.</summary>
    public static class UnitVisuals
    {
        static readonly List<IUnitVisualProvider> Providers = new List<IUnitVisualProvider>();
        static readonly List<IUnitEffectProvider> Effects = new List<IUnitEffectProvider>();

        public static readonly Color[] FactionColors =
        {
            new Color(0.25f, 0.5f, 0.95f),
            new Color(0.92f, 0.3f, 0.25f),
        };

        public static void Register(IUnitVisualProvider p) { if (!Providers.Contains(p)) Providers.Insert(0, p); }
        public static void Unregister(IUnitVisualProvider p) => Providers.Remove(p);
        public static void Register(IUnitEffectProvider p) { if (!Effects.Contains(p)) Effects.Add(p); }
        public static void Unregister(IUnitEffectProvider p) => Effects.Remove(p);

        internal static IReadOnlyList<IUnitEffectProvider> EffectProviders => Effects;

        /// <summary>Creates the model of one unit under <paramref name="parent"/>.</summary>
        public static GameObject CreateModel(UnitDefinition def, int faction, Transform parent, Material baseMaterial)
        {
            foreach (var p in Providers)
            {
                var go = p.CreateModel(def, faction, parent);
                if (go != null) return go;
            }
            return GreyBox(def, faction, parent, baseMaterial);
        }

        static GameObject GreyBox(UnitDefinition def, int faction, Transform parent, Material baseMaterial)
        {
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            var team = Tint(baseMaterial, "Team " + faction, FactionColors[faction]);
            var dark = Tint(baseMaterial, "Dark", new Color(0.22f, 0.24f, 0.22f));
            float r = def.radius;

            switch (def.movementKind)
            {
                case MovementKind.Ground:
                    Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.35f, 0), new Vector3(r * 1.1f, r * 0.55f, r * 2f), team);
                    switch (def.id)
                    {
                        case "ground_tank":
                            Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.8f, -r * 0.1f), new Vector3(r * 0.8f, r * 0.4f, r * 0.9f), team);
                            Part(root, PrimitiveType.Cylinder, new Vector3(0, r * 0.8f, r * 0.8f), new Vector3(r * 0.12f, r * 0.6f, r * 0.12f), dark, new Vector3(90, 0, 0));
                            break;
                        case "ground_aa":
                            Part(root, PrimitiveType.Cylinder, new Vector3(-r * 0.2f, r * 0.9f, r * 0.3f), new Vector3(r * 0.1f, r * 0.5f, r * 0.1f), dark, new Vector3(50, 0, 0));
                            Part(root, PrimitiveType.Cylinder, new Vector3(r * 0.2f, r * 0.9f, r * 0.3f), new Vector3(r * 0.1f, r * 0.5f, r * 0.1f), dark, new Vector3(50, 0, 0));
                            break;
                        case "ground_command":
                            Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.8f, -r * 0.3f), new Vector3(r * 0.9f, r * 0.5f, r * 1.1f), team);
                            Part(root, PrimitiveType.Cylinder, new Vector3(r * 0.3f, r * 1.6f, -r * 0.6f), new Vector3(r * 0.04f, r * 0.8f, r * 0.04f), dark);
                            break;
                        case "ground_supply":
                            Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.85f, -r * 0.35f), new Vector3(r * 1.0f, r * 0.6f, r * 1.2f), dark);
                            break;
                        case "ground_builder":
                            Part(root, PrimitiveType.Cube, new Vector3(0, r * 1.0f, 0), new Vector3(r * 0.2f, r * 1.0f, r * 0.2f), Tint(baseMaterial, "Yellow", new Color(0.95f, 0.75f, 0.15f)));
                            break;
                    }
                    break;

                case MovementKind.Helicopter:
                    Part(root, PrimitiveType.Capsule, Vector3.zero, new Vector3(r * 0.5f, r * 0.7f, r * 0.5f), team, new Vector3(90, 0, 0));
                    Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.1f, -r * 1.1f), new Vector3(r * 0.15f, r * 0.15f, r * 1.2f), team);
                    var rotor = Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.45f, 0), new Vector3(r * 2.4f, r * 0.03f, r * 0.15f), dark);
                    rotor.name = "Rotor";
                    break;

                case MovementKind.FixedWing:
                    Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(r * 0.3f, r * 0.25f, r * 1.8f), team);
                    Part(root, PrimitiveType.Cube, new Vector3(0, 0, -r * 0.1f), new Vector3(r * 1.8f, r * 0.05f, r * 0.5f), team);
                    Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.25f, -r * 0.8f), new Vector3(r * 0.05f, r * 0.4f, r * 0.3f), team);
                    break;

                default:
                    Part(root, PrimitiveType.Cube, new Vector3(0, r * 0.5f, 0), new Vector3(r * 2f, r, r * 2f), team);
                    break;
            }
            return root;
        }

        static readonly Dictionary<(Material, string), Material> Tints = new Dictionary<(Material, string), Material>();

        /// <summary>A shared coloured copy of <paramref name="baseMaterial"/> (one per name).</summary>
        public static Material Tint(Material baseMaterial, string name, Color color)
        {
            var key = (baseMaterial, name);
            if (!Tints.TryGetValue(key, out var m) || m == null)
            {
                m = new Material(baseMaterial) { name = name, color = color };
                Tints[key] = m;
            }
            return m;
        }

        static GameObject Part(GameObject root, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
