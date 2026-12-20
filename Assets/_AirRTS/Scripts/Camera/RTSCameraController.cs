using System;
using AirRTS.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirRTS.CameraSystem
{
    /// <summary>One frame of camera input, independent of the input device.</summary>
    public struct CameraInput
    {
        /// <summary>Pan direction in screen space: x right, y forward. Length up to 1.</summary>
        public Vector2 Pan;
        /// <summary>Wheel notches this frame, positive zooms in.</summary>
        public float ZoomNotches;
        /// <summary>Continuous zoom axis (keys), positive zooms in, per second.</summary>
        public float ZoomAxis;
        /// <summary>Yaw change in degrees this frame.</summary>
        public float YawDelta;
        /// <summary>Toggle between strategic and normal view this frame.</summary>
        public bool ToggleStrategic;
    }

    /// <summary>
    /// RTS camera: WASD/arrow and edge-scroll panning, wheel and R/F zoom, Q/E and
    /// middle-mouse yaw, height-dependent pitch and pan speed, ground clearance and
    /// map bounds. One camera serves every view; switching to the strategic view keeps
    /// the focus point, so the same place stays under the cursor (technical plan §4.2).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RTSCameraController : MonoBehaviour
    {
        [SerializeField] private CameraSettings _settings;
        [SerializeField] private Vector2 _focus = new Vector2(1600f, 1600f);
        [SerializeField] private float _height = 400f;
        [SerializeField] private float _yaw = 45f;
        [Tooltip("Read keyboard and mouse each frame. Off in automated tests.")]
        [SerializeField] private bool _readDeviceInput = true;

        private ITerrainQuery _terrain;
        private Camera _camera;
        private float _targetHeight;
        private StrategicViewState _strategic;

        /// <summary>Raised when the strategic view turns on (true) or off (false).</summary>
        public event Action<bool> StrategicChanged;

        /// <summary>Ground point the camera looks at, world XZ.</summary>
        public Vector2 Focus => _focus;

        /// <summary>Current smoothed height above the ground at the focus.</summary>
        public float Height => _height;

        /// <summary>Height the zoom is moving towards.</summary>
        public float TargetHeight => _targetHeight;

        /// <summary>Yaw in degrees.</summary>
        public float Yaw => _yaw;

        /// <summary>True while the strategic view is active.</summary>
        public bool IsStrategic => _strategic != null && _strategic.IsStrategic;

        /// <summary>The settings in use.</summary>
        public CameraSettings Settings => _settings;

        /// <summary>Whether this controller polls the keyboard and mouse itself.</summary>
        public bool ReadDeviceInput
        {
            get => _readDeviceInput;
            set => _readDeviceInput = value;
        }

        /// <summary>
        /// Wires the controller. Call once before use (the scene bootstrap does this);
        /// tests call it with their own terrain query.
        /// </summary>
        public void Initialize(CameraSettings settings, ITerrainQuery terrain)
        {
            _settings = settings;
            _terrain = terrain;
            _camera = GetComponent<Camera>();
            _strategic = new StrategicViewState(settings.strategicEnterHeight, settings.strategicExitHeight);
            _strategic.Changed += OnStrategicChanged;
            _height = Mathf.Clamp(_height, settings.minHeight, settings.strategicMaxHeight);
            _targetHeight = _height;
            _focus = CameraMath.ClampFocus(_focus, terrain.MapSize);
            _strategic.Update(_height);
            ApplyPose();
        }

        /// <summary>Moves the focus to a world XZ point, keeping height and yaw.</summary>
        public void JumpTo(Vector2 focus)
        {
            _focus = CameraMath.ClampFocus(focus, _terrain.MapSize);
            ApplyPose();
        }

        /// <summary>Sets the height immediately (no smoothing) and updates the view state.</summary>
        public void SetHeightImmediate(float height)
        {
            _targetHeight = Mathf.Clamp(height, _settings.minHeight, _settings.strategicMaxHeight);
            _height = _targetHeight;
            _strategic.Update(_height);
            ApplyPose();
        }

        /// <summary>Sets the zoom target; the height eases towards it.</summary>
        public void SetTargetHeight(float height)
        {
            _targetHeight = Mathf.Clamp(height, _settings.minHeight, _settings.strategicMaxHeight);
        }

        private void Update()
        {
            if (_terrain == null) return;
            CameraInput input = _readDeviceInput ? ReadDevices() : default;
            Step(input, Time.unscaledDeltaTime);
        }

        /// <summary>Advances the camera by one frame of input. Public for tests.</summary>
        public void Step(CameraInput input, float deltaTime)
        {
            if (input.ToggleStrategic)
            {
                if (IsStrategic)
                    _targetHeight = Mathf.Min(_settings.toggleReturnHeight, _settings.strategicExitHeight * 0.9f);
                else
                {
                    float aspect = _camera != null ? _camera.aspect : 16f / 9f;
                    float fit = CameraMath.HeightToFitMap(_terrain.MapSize, _settings.ActiveFieldOfView, aspect);
                    _targetHeight = Mathf.Clamp(fit, _settings.strategicEnterHeight, _settings.strategicMaxHeight);
                }
            }

            _yaw = Mathf.Repeat(_yaw + input.YawDelta, 360f);

            // While zooming out from the normal limit, let the target cross into strategic range.
            bool zoomingOut = input.ZoomNotches < 0f || input.ZoomAxis < 0f;
            bool allowStrategicRange = IsStrategic || zoomingOut || _targetHeight > _settings.maxNormalHeight;
            if (!Mathf.Approximately(input.ZoomNotches, 0f))
                _targetHeight = CameraMath.ZoomTarget(_settings, _targetHeight, input.ZoomNotches, allowStrategicRange);
            if (!Mathf.Approximately(input.ZoomAxis, 0f))
            {
                float factor = Mathf.Exp(-input.ZoomAxis * _settings.keyZoomFractionPerSecond * deltaTime);
                _targetHeight = Mathf.Clamp(_targetHeight * factor, _settings.minHeight, CameraMath.MaxHeight(_settings, allowStrategicRange));
            }

            float k = _settings.zoomSmoothTime <= 0f ? 1f : 1f - Mathf.Exp(-deltaTime / _settings.zoomSmoothTime);
            _height = Mathf.Exp(Mathf.Lerp(Mathf.Log(_height), Mathf.Log(_targetHeight), k));
            if (Mathf.Abs(_height - _targetHeight) < 0.01f) _height = _targetHeight;

            if (input.Pan.sqrMagnitude > 0f)
            {
                Vector2 dir = Vector2.ClampMagnitude(input.Pan, 1f);
                Vector2 world = CameraMath.PanDirectionWorld(dir, _yaw);
                _focus = CameraMath.ClampFocus(_focus + world * CameraMath.PanSpeedForHeight(_settings, _height) * deltaTime, _terrain.MapSize);
            }

            _strategic.Update(_height);
            ApplyPose();
        }

        private void ApplyPose()
        {
            if (_camera == null) _camera = GetComponent<Camera>();
            Pose pose = CameraMath.ComputePose(_terrain, _settings, _focus, _height, _yaw);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            _camera.fieldOfView = _settings.ActiveFieldOfView;
            float distance = Vector3.Distance(pose.position, new Vector3(_focus.x, _terrain.GetHeight(_focus.x, _focus.y), _focus.y));
            _camera.nearClipPlane = Mathf.Clamp(_height * 0.02f, 0.3f, 50f);
            _camera.farClipPlane = Mathf.Max(6000f, distance * 2.5f + _terrain.MapSize * 0.5f);
        }

        private void OnStrategicChanged(bool strategic) => StrategicChanged?.Invoke(strategic);

        private CameraInput ReadDevices()
        {
            var input = new CameraInput();
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;

            if (keyboard != null)
            {
                Vector2 pan = Vector2.zero;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) pan.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) pan.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) pan.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) pan.x -= 1f;
                input.Pan = pan;

                float yawDir = 0f;
                if (keyboard.qKey.isPressed) yawDir -= 1f;
                if (keyboard.eKey.isPressed) yawDir += 1f;
                input.YawDelta = yawDir * _settings.keyRotateDegreesPerSecond * Time.unscaledDeltaTime;

                if (keyboard.rKey.isPressed) input.ZoomAxis += 1f;
                if (keyboard.fKey.isPressed) input.ZoomAxis -= 1f;
                input.ToggleStrategic = keyboard.tabKey.wasPressedThisFrame || (!keyboard.ctrlKey.isPressed && keyboard.mKey.wasPressedThisFrame);
            }

            var events = UnityEngine.EventSystems.EventSystem.current;
            if (mouse != null && (!events || !events.IsPointerOverGameObject()))
            {
                float scroll = mouse.scroll.ReadValue().y;
                // Windows reports 120 per notch; some devices report 1. Normalise to notches.
                if (Mathf.Abs(scroll) > 0f) input.ZoomNotches = Mathf.Abs(scroll) >= 10f ? scroll / 120f : scroll;

                if (mouse.middleButton.isPressed)
                    input.YawDelta += mouse.delta.ReadValue().x * _settings.mouseRotateDegreesPerPixel;
                else if (_settings.edgeScrollEnabled && Application.isFocused)
                    input.Pan += EdgeScroll(mouse.position.ReadValue());
            }
            return input;
        }

        private Vector2 EdgeScroll(Vector2 mousePos)
        {
            float edge = _settings.edgeScrollPixels;
            if (mousePos.x < 0f || mousePos.y < 0f || mousePos.x > Screen.width || mousePos.y > Screen.height)
                return Vector2.zero;
            var pan = Vector2.zero;
            if (mousePos.x <= edge) pan.x -= 1f;
            else if (mousePos.x >= Screen.width - edge) pan.x += 1f;
            if (mousePos.y <= edge) pan.y -= 1f;
            else if (mousePos.y >= Screen.height - edge) pan.y += 1f;
            return pan;
        }
    }
}
