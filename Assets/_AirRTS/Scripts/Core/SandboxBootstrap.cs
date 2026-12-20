using AirRTS.CameraSystem;
using AirRTS.World;
using UnityEngine;

namespace AirRTS.Core
{
    /// <summary>
    /// Scene entry point for the P0.1 sandbox. Builds the shared terrain query from the
    /// tiles in the scene and hands it to the camera and the view controller.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class SandboxBootstrap : MonoBehaviour
    {
        [SerializeField] private MapDefinition _map;
        [SerializeField] private CameraSettings _cameraSettings;
        [Tooltip("Terrain tiles, z-major: index = tileZ * tilesPerSide + tileX.")]
        [SerializeField] private Terrain[] _tiles = new Terrain[0];
        [SerializeField] private RTSCameraController _camera;
        [SerializeField] private StrategicViewController _strategicView;
        [Tooltip("Faction whose start area the camera opens on (0 = A, 1 = B).")]
        [SerializeField] private int _startFaction;

        /// <summary>The terrain query every system in this scene shares.</summary>
        public ITerrainQuery Terrain { get; private set; }

        /// <summary>The map this scene was built from.</summary>
        public MapDefinition Map => _map;

        /// <summary>The scene's camera controller.</summary>
        public RTSCameraController CameraController => _camera;

        /// <summary>The scene's strategic view controller.</summary>
        public StrategicViewController StrategicView => _strategicView;

        /// <summary>Sets the references the scene builder serialises.</summary>
        public void Configure(MapDefinition map, CameraSettings settings, Terrain[] tiles,
            RTSCameraController cameraController, StrategicViewController strategicView)
        {
            _map = map;
            _cameraSettings = settings;
            _tiles = tiles;
            _camera = cameraController;
            _strategicView = strategicView;
        }

        private void Awake()
        {
            Terrain = TerrainQuery.FromTerrains(_tiles, _map);
            _camera.Initialize(_cameraSettings, Terrain);
            _camera.JumpTo(_map.GetStartArea(_startFaction));
            _strategicView.Initialize(_camera);
        }
    }
}
