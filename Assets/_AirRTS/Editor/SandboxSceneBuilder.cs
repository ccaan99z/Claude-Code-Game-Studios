using System.Collections.Generic;
using System.IO;
using AirRTS.Audio;
using AirRTS.Buildings;
using AirRTS.CameraSystem;
using AirRTS.Core;
using AirRTS.InputControl;
using AirRTS.UI;
using AirRTS.Units;
using AirRTS.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirRTS.EditorTools
{
    /// <summary>
    /// Rebuilds the P0.1 sandbox from data, so the scene is reproducible instead of
    /// hand-placed: map and camera assets, four terrain tiles, water, grey-box start
    /// areas, the strategic topography layer and the camera rig.
    /// Menu: AirRTS ▸ P0.1 ▸ Build Sandbox Scene. Batch: -executeMethod
    /// AirRTS.EditorTools.SandboxSceneBuilder.BuildSandbox
    /// </summary>
    public static class SandboxSceneBuilder
    {
        public const string Root = "Assets/_AirRTS";
        public const string MapPath = Root + "/Data/Maps/Map_Sandbox8km.asset";
        public const string CameraSettingsPath = Root + "/Data/Rules/CameraSettings_Default.asset";
        public const string GeneratedDir = Root + "/Art/Terrain/Generated";
        public const string PlaceholderDir = Root + "/Art/Placeholder";
        public const string CodexUnitDir = "Assets/Art/Codex/Units";
        public const string ScenePath = Root + "/Scenes/Sandbox_8km.unity";

        /// <summary>
        /// Raised after the sandbox is assembled and before it is saved, so optional
        /// packages (for example the Astra visuals) can add their objects without this
        /// builder depending on them.
        /// </summary>
        public static event System.Action<SandboxBootstrap> BeforeSave;

        private static readonly Color FactionAColor = new Color(0.22f, 0.45f, 0.85f);
        private static readonly Color FactionBColor = new Color(0.85f, 0.25f, 0.22f);

        /// <summary>Builds and saves the sandbox scene.</summary>
        [MenuItem("AirRTS/P0.1/Build Sandbox Scene")]
        public static void BuildSandbox()
        {
            EnsureFolder(Root + "/Data/Maps");
            EnsureFolder(Root + "/Data/Rules");
            EnsureFolder(GeneratedDir);
            EnsureFolder(PlaceholderDir);
            EnsureFolder(Root + "/Scenes");

            var map = LoadOrCreate<MapDefinition>(MapPath);
            var cameraSettings = LoadOrCreate<CameraSettings>(CameraSettingsPath);
            if (!map.HasValidResolution())
                throw new System.InvalidOperationException($"heightmapResolutionPerTile {map.heightmapResolutionPerTile} is not 2^n+1.");

            HeightField field = HeightmapGenerator.Generate(map);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();

            // Terrain tiles.
            TerrainLayer[] layers = CreateTerrainLayers();
            TerrainData[] tileData = TerrainBuilder.CreateTileData(map, field, layers);
            for (int i = 0; i < tileData.Length; i++)
                tileData[i] = SaveAsset(tileData[i], $"{GeneratedDir}/{tileData[i].name}.asset");
            var terrainRoot = new GameObject("Terrain").transform;
            Material terrainMat = CreateMaterial("Universal Render Pipeline/Terrain/Lit", Color.white, $"{GeneratedDir}/TerrainLit.mat");
            Terrain[] terrains = TerrainBuilder.PlaceTiles(map, tileData, terrainMat, terrainRoot);

            // Normal-view extras: water and grey-box start areas.
            var normalOnly = new List<GameObject>();
            normalOnly.Add(CreateWater(map));
            // Base structures are simulation entities from P0.3 (GameSession creates their views).
            normalOnly.Add(CreateFordMarkers(map, field));

            // Strategic-only layer.
            var strategicOnly = new List<GameObject> { CreateStrategicLayer(map, field) };

            // Camera rig.
            var camGo = new GameObject("RTS Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
            var controller = camGo.AddComponent<RTSCameraController>();
            var strategicView = camGo.AddComponent<StrategicViewController>();
            strategicView.Configure(terrains, normalOnly.ToArray(), strategicOnly.ToArray());
            cam.fieldOfView = cameraSettings.ActiveFieldOfView;

            var bootstrap = new GameObject("SandboxBootstrap").AddComponent<SandboxBootstrap>();
            bootstrap.Configure(map, cameraSettings, terrains, controller, strategicView);

            // Pose the camera in the saved scene so the editor view matches play start.
            var query = new TerrainQuery(field, map.waterLevel);
            controller.Initialize(cameraSettings, query);
            controller.JumpTo(map.startAreaA);
            strategicView.Initialize(controller);
            foreach (var go in strategicOnly) go.SetActive(false);

            // Match: simulation, units, selection and HUD (P0.2).
            var catalog = GameDataBuilder.Build();
            Material unitMat = CreateMaterial("Universal Render Pipeline/Lit", Color.white, $"{PlaceholderDir}/UnitLit.mat");
            Material symbolMat = CreateMaterial("Universal Render Pipeline/Unlit", Color.white, $"{PlaceholderDir}/SymbolUnlit.mat");
            var gameGo = new GameObject("GameSession");
            // Codex ground/helicopter models (Assets/Art/Codex/Units/<unit id>.prefab) where present.
            var models = new List<PrefabUnitVisualProvider.Entry>();
            foreach (var u in catalog.units)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{CodexUnitDir}/{u.id}.prefab");
                if (prefab != null) models.Add(new PrefabUnitVisualProvider.Entry { unitId = u.id, prefab = prefab });
            }
            if (models.Count > 0) gameGo.AddComponent<PrefabUnitVisualProvider>().Configure(models);
            var session = gameGo.AddComponent<GameSession>();
            session.Configure(bootstrap, catalog, GameDataBuilder.Scenario, unitMat, symbolMat);
            session.ConfigureEconomy(GameDataBuilder.Rules, GameDataBuilder.Buildings);
            // Reload the map asset: the data builders above refresh the asset database, which can drop the earlier reference.
            session.ConfigureSectors(GameDataBuilder.BuildSectors(AssetDatabase.LoadAssetAtPath<MapDefinition>(MapPath), query));
            var selection = gameGo.AddComponent<SelectionController>();
            selection.Configure(session, cam);
            gameGo.AddComponent<BuildPlacementController>().Configure(session, selection, symbolMat);
            var hud = gameGo.AddComponent<GameHud>();
            hud.Configure(session, selection);
            const string theme = "Assets/Art/Codex/UI/HUD/";
            hud.ConfigureTheme(AssetDatabase.LoadAssetAtPath<Sprite>(theme + "panel_main.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(theme + "minimap_frame.png"));
            var cards = new List<Sprite>();
            void AddCard(string id)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Codex/UI/Icons/Cards/{id}.png");
                if (sprite) cards.Add(sprite);
            }
            foreach (var unit in catalog.units) AddCard(unit.id);
            var buildings = new List<PrefabBuildingVisualProvider.Entry>();
            foreach (var def in GameDataBuilder.Buildings.buildings)
            {
                AddCard(def.id);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Codex/Buildings/{def.id}.prefab");
                if (prefab) buildings.Add(new PrefabBuildingVisualProvider.Entry { buildingId = def.id, prefab = prefab });
            }
            gameGo.AddComponent<PrefabBuildingVisualProvider>().Configure(buildings);
            hud.ConfigureCards(cards);

            AudioClip Clip(string id) => AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/Codex/{id}.wav");
            new GameObject("GameAudio").AddComponent<GameAudio>().Configure(session, selection, hud, new GameAudio.Clips
            {
                fire_cannon = Clip("fire_cannon"),
                fire_mg = Clip("fire_mg"),
                fire_aa = Clip("fire_aa"),
                missile_launch = Clip("missile_launch"),
                explosion_small = Clip("explosion_small"),
                explosion_large = Clip("explosion_large"),
                ui_click = Clip("ui_click"),
                ui_confirm = Clip("ui_confirm"),
                ui_error = Clip("ui_error"),
            });

            BeforeSave?.Invoke(bootstrap);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[AirRTS] Sandbox built: {ScenePath} ({map.GridResolution}x{map.GridResolution} samples, {terrains.Length} tiles).");
        }

        /// <summary>
        /// Renders evidence screenshots of the sandbox (near, tactical, strategic) to
        /// production/qa/evidence/. Batch: -executeMethod AirRTS.EditorTools.SandboxSceneBuilder.CaptureEvidence
        /// </summary>
        [MenuItem("AirRTS/P0.1/Capture Evidence Screenshots")]
        public static void CaptureEvidence()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var bootstrap = Object.FindAnyObjectByType<SandboxBootstrap>();
            var map = bootstrap.Map;
            var controller = bootstrap.CameraController;
            var strategicView = bootstrap.StrategicView;
            var settings = AssetDatabase.LoadAssetAtPath<CameraSettings>(CameraSettingsPath);
            var query = new TerrainQuery(HeightmapGenerator.Generate(map), map.waterLevel);
            controller.Initialize(settings, query);
            strategicView.Initialize(controller);

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "production", "qa", "evidence"));
            Directory.CreateDirectory(dir);
            var cam = controller.GetComponent<Camera>();

            controller.JumpTo(map.startAreaA);
            controller.SetHeightImmediate(60f);
            Shoot(cam, Path.Combine(dir, "p0.1_near_baseA.png"));
            controller.SetHeightImmediate(1200f);
            Shoot(cam, Path.Combine(dir, "p0.1_tactical_baseA.png"));
            controller.JumpTo(map.Center);
            controller.SetHeightImmediate(2000f);
            Shoot(cam, Path.Combine(dir, "p0.1_tactical_river.png"));
            controller.SetHeightImmediate(settings.strategicMaxHeight);
            Shoot(cam, Path.Combine(dir, "p0.1_strategic_full.png"));
            Debug.Log($"[AirRTS] Evidence written to {dir} (strategic={controller.IsStrategic}).");
        }

        private static void Shoot(Camera cam, string path)
        {
            const int w = 1600, h = 900;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }

        private static void CreateLight()
        {
            var go = new GameObject("Sun");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.3f;
            light.shadows = LightShadows.Soft;
            go.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.70f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.47f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.21f);
        }

        private static TerrainLayer[] CreateTerrainLayers()
        {
            return new[]
            {
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Art/Codex/Terrain/grass.terrainlayer")
                    ?? CreateLayer("Grass", new Color(0.33f, 0.40f, 0.22f), 0.10f, 1),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Art/Codex/Terrain/rock.terrainlayer")
                    ?? CreateLayer("Rock", new Color(0.42f, 0.40f, 0.37f), 0.16f, 2),
                AssetDatabase.LoadAssetAtPath<TerrainLayer>("Assets/Art/Codex/Terrain/sand_mud.terrainlayer")
                    ?? CreateLayer("Mud", new Color(0.36f, 0.31f, 0.24f), 0.08f, 3),
            };
        }

        private static TerrainLayer CreateLayer(string name, Color baseColor, float variation, int seed)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = $"Tex_{name}", wrapMode = TextureWrapMode.Repeat };
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Tileable noise: sample on a torus-like wrap using the lattice period.
                    float n = HeightmapGenerator.Fbm(seed * 31, x / 16f, y / 16f, 3, 0.5f);
                    px[y * size + x] = baseColor * (1f - variation + n * variation * 2f);
                }
            tex.SetPixels(px);
            tex.Apply(true);
            tex = SaveAsset(tex, $"{GeneratedDir}/Tex_{name}.asset");

            var layer = new TerrainLayer { name = $"Layer_{name}", diffuseTexture = tex, tileSize = new Vector2(24f, 24f) };
            return SaveAsset(layer, $"{GeneratedDir}/Layer_{name}.terrainlayer");
        }

        private static GameObject CreateWater(MapDefinition map)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "Water";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = new Vector3(map.mapSizeMeters * 0.5f, map.waterLevel, map.mapSizeMeters * 0.5f);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(map.mapSizeMeters, map.mapSizeMeters, 1f);
            var mat = CreateMaterial("Universal Render Pipeline/Lit", new Color(0.12f, 0.24f, 0.32f), $"{PlaceholderDir}/Water.mat");
            mat.SetFloat("_Smoothness", 0.85f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject CreateStrategicLayer(MapDefinition map, HeightField field)
        {
            var style = new TopographyStyle();
            var root = new GameObject("StrategicLayer");

            Texture2D topo = StrategicTopography.BakeTexture(field, map.waterLevel, style);
            string texPath = $"{GeneratedDir}/StrategicTopography.png";
            File.WriteAllBytes(Path.GetFullPath(texPath), topo.EncodeToPNG());
            Object.DestroyImmediate(topo);
            AssetDatabase.ImportAsset(texPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(texPath);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = style.textureSize;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            var topoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

            Mesh mesh = SaveAsset(StrategicTopography.BuildMesh(field, style.meshResolution), $"{GeneratedDir}/StrategicTopographyMesh.asset");
            var mat = CreateMaterial("Universal Render Pipeline/Unlit", Color.white, $"{GeneratedDir}/StrategicTopography.mat");
            mat.SetTexture("_BaseMap", topoTex);

            var surface = new GameObject("Topography");
            surface.transform.SetParent(root.transform, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = surface.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Simple base symbols, drawn just above the topography.
            for (int f = 0; f < 2; f++)
            {
                Vector2 c = map.GetStartArea(f);
                var symbolMat = CreateMaterial("Universal Render Pipeline/Unlit", f == 0 ? FactionAColor : FactionBColor,
                    $"{PlaceholderDir}/Symbol_{(f == 0 ? "A" : "B")}.mat");
                var sym = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                sym.name = f == 0 ? "BaseSymbol_A" : "BaseSymbol_B";
                Object.DestroyImmediate(sym.GetComponent<Collider>());
                sym.transform.SetParent(root.transform, false);
                sym.transform.position = new Vector3(c.x, field.SampleMeters(c.x, c.y) + 15f, c.y);
                sym.transform.localScale = new Vector3(260f, 2f, 260f);
                sym.GetComponent<MeshRenderer>().sharedMaterial = symbolMat;
            }
            return root;
        }

        /// <summary>Stone markers on both banks of every ford, so crossings are easy to spot.</summary>
        private static GameObject CreateFordMarkers(MapDefinition map, HeightField field)
        {
            var root = new GameObject("Fords");
            Material mat = CreateMaterial("Universal Render Pipeline/Lit", new Color(0.62f, 0.6f, 0.55f), $"{PlaceholderDir}/Ford.mat");
            for (int i = 0; i < map.FordCount; i++)
            {
                map.GetFordBanks(i, out Vector2 lo, out Vector2 hi);
                foreach (var p in new[] { lo, hi })
                {
                    Vector2 side = (hi - lo).normalized;
                    Vector2 perp = new Vector2(-side.y, side.x) * (map.fordWidth * 0.5f);
                    foreach (var q in new[] { p + perp, p - perp })
                        Box(root.transform, $"FordPost_{i}", new Vector3(q.x, field.SampleMeters(q.x, q.y) + 4f, q.y), new Vector3(6f, 8f, 6f), mat);
                }
            }
            return root;
        }

        private static void Box(Transform parent, string name, Vector3 localPos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static Material CreateMaterial(string shaderName, Color color, string path)
        {
            var shader = Shader.Find(shaderName);
            if (shader == null)
                throw new System.InvalidOperationException($"Shader '{shaderName}' not found. Is URP the active pipeline?");
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && existing.shader == shader)
            {
                existing.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            var mat = new Material(shader) { name = Path.GetFileNameWithoutExtension(path) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            return SaveAsset(mat, path);
        }

        private static T SaveAsset<T>(T asset, string path) where T : Object
        {
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
