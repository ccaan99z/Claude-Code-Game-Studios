using UnityEngine;

namespace AirRTS.CameraSystem
{
    /// <summary>
    /// Tunable RTS camera values. Defaults are the starting values from GDD §9 and the
    /// technical plan §4.2 (6 m near height, 45° FOV with a 54° option, strategic view
    /// from about 2.8 km, 3 km normal-view limit). Change them here, not in code.
    /// </summary>
    [CreateAssetMenu(menuName = "AirRTS/Camera Settings", fileName = "CameraSettings")]
    public sealed class CameraSettings : ScriptableObject
    {
        [Header("Height above local ground (metres)")]
        public float minHeight = 6f;
        [Tooltip("Upper limit of the normal (tactical) view.")]
        public float maxNormalHeight = 3000f;
        [Tooltip("Zooming out past this height switches to the strategic view.")]
        public float strategicEnterHeight = 2800f;
        [Tooltip("Zooming back in below this height leaves the strategic view (hysteresis).")]
        public float strategicExitHeight = 2500f;
        [Tooltip("Highest strategic camera. ~10 km fits the whole 8 km map at 45° FOV.")]
        public float strategicMaxHeight = 10500f;
        [Tooltip("Minimum gap between the camera and the ground under it.")]
        public float groundClearance = 2f;

        [Header("Field of view")]
        public float fieldOfView = 45f;
        public float wideFieldOfView = 54f;
        public bool useWideFieldOfView;

        [Header("Pitch (degrees below the horizon), follows height")]
        public float pitchAtMinHeight = 20f;
        public float pitchAtStrategicEnter = 62f;
        public float pitchAtStrategicMax = 88f;

        [Header("Panning")]
        [Tooltip("Pan speed in m/s per metre of camera height.")]
        public float panSpeedPerMeterHeight = 1.1f;
        public float minPanSpeed = 12f;
        public bool edgeScrollEnabled = true;
        [Tooltip("Mouse within this many pixels of the screen edge scrolls the map.")]
        public float edgeScrollPixels = 12f;

        [Header("Zoom")]
        [Tooltip("Each wheel notch scales the target height by this fraction.")]
        public float zoomStepFraction = 0.15f;
        [Tooltip("Key zoom (R/F) speed as height fraction per second.")]
        public float keyZoomFractionPerSecond = 1.2f;
        [Tooltip("Time constant of the height smoothing, seconds.")]
        public float zoomSmoothTime = 0.12f;

        [Header("Rotation (yaw)")]
        public float keyRotateDegreesPerSecond = 90f;
        public float mouseRotateDegreesPerPixel = 0.25f;

        [Header("Strategic toggle")]
        [Tooltip("Height used when leaving strategic view with the toggle key.")]
        public float toggleReturnHeight = 1200f;

        /// <summary>Field of view the camera should use with current settings.</summary>
        public float ActiveFieldOfView => useWideFieldOfView ? wideFieldOfView : fieldOfView;
    }
}
