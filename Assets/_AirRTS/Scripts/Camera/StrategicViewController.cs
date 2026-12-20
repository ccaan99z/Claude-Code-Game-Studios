using UnityEngine;

namespace AirRTS.CameraSystem
{
    /// <summary>
    /// Swaps what is drawn between the normal 3D view and the strategic topographic
    /// view. Nothing in the simulation restarts: only renderers are switched, and both
    /// layers sit in the same world coordinates.
    /// </summary>
    public sealed class StrategicViewController : MonoBehaviour
    {
        [SerializeField] private RTSCameraController _camera;
        [Tooltip("Detailed terrain tiles, hidden in strategic view.")]
        [SerializeField] private Terrain[] _terrains = new Terrain[0];
        [Tooltip("Objects shown only in the normal view (water, detailed placeholder buildings).")]
        [SerializeField] private GameObject[] _normalOnly = new GameObject[0];
        [Tooltip("Objects shown only in the strategic view (topography mesh, symbols).")]
        [SerializeField] private GameObject[] _strategicOnly = new GameObject[0];
        [SerializeField] private Color _normalBackground = new Color(0.55f, 0.66f, 0.78f);
        [SerializeField] private Color _strategicBackground = new Color(0.02f, 0.03f, 0.04f);

        /// <summary>True when the strategic layer is currently displayed.</summary>
        public bool ShowingStrategic { get; private set; }

        /// <summary>Wires the controller to a camera and applies its current view.</summary>
        public void Initialize(RTSCameraController cameraController)
        {
            if (_camera != null) _camera.StrategicChanged -= Apply;
            _camera = cameraController;
            _camera.StrategicChanged += Apply;
            Apply(_camera.IsStrategic);
        }

        /// <summary>Sets the layers the controller toggles. Used by the scene builder and tests.</summary>
        public void Configure(Terrain[] terrains, GameObject[] normalOnly, GameObject[] strategicOnly)
        {
            _terrains = terrains ?? new Terrain[0];
            _normalOnly = normalOnly ?? new GameObject[0];
            _strategicOnly = strategicOnly ?? new GameObject[0];
        }

        /// <summary>
        /// Adds an object to the strategic-only (true) or normal-only (false) layer and
        /// sets its visibility for the current view. Used by optional visual packages.
        /// </summary>
        public void RegisterLayerObject(GameObject go, bool strategicOnly)
        {
            if (go == null) return;
            if (strategicOnly) _strategicOnly = Append(_strategicOnly, go);
            else _normalOnly = Append(_normalOnly, go);
            go.SetActive(strategicOnly == ShowingStrategic);
        }

        private static GameObject[] Append(GameObject[] list, GameObject go)
        {
            var result = new GameObject[list.Length + 1];
            list.CopyTo(result, 0);
            result[list.Length] = go;
            return result;
        }

        private void OnDestroy()
        {
            if (_camera != null) _camera.StrategicChanged -= Apply;
        }

        /// <summary>Shows the strategic (true) or normal (false) layer.</summary>
        public void Apply(bool strategic)
        {
            ShowingStrategic = strategic;
            foreach (var t in _terrains)
            {
                if (t == null) continue;
                t.drawHeightmap = !strategic;
                t.drawTreesAndFoliage = !strategic;
            }
            foreach (var go in _normalOnly) if (go != null) go.SetActive(!strategic);
            foreach (var go in _strategicOnly) if (go != null) go.SetActive(strategic);

            if (_camera != null && _camera.TryGetComponent(out Camera cam))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = strategic ? _strategicBackground : _normalBackground;
            }
        }
    }
}
