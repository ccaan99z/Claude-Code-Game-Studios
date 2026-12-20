using AirRTS.World;
using UnityEngine;

namespace AirRTS.CameraSystem
{
    /// <summary>
    /// Pure camera formulas, kept separate from input and MonoBehaviour code so they
    /// can be unit-tested. Height always means metres above the ground at the focus point.
    /// </summary>
    public static class CameraMath
    {
        /// <summary>
        /// Pitch in degrees below the horizon for a height. Rises on a log curve from
        /// the near pitch to the strategic-enter pitch, then linearly to near top-down.
        /// </summary>
        public static float PitchForHeight(CameraSettings s, float height)
        {
            if (height <= s.strategicEnterHeight)
            {
                float t = Mathf.InverseLerp(Mathf.Log(s.minHeight), Mathf.Log(s.strategicEnterHeight), Mathf.Log(Mathf.Max(height, s.minHeight)));
                return Mathf.Lerp(s.pitchAtMinHeight, s.pitchAtStrategicEnter, t);
            }
            float u = Mathf.InverseLerp(s.strategicEnterHeight, s.strategicMaxHeight, height);
            return Mathf.Lerp(s.pitchAtStrategicEnter, s.pitchAtStrategicMax, u);
        }

        /// <summary>Pan speed in m/s for a height; faster when the camera is higher.</summary>
        public static float PanSpeedForHeight(CameraSettings s, float height) =>
            Mathf.Max(s.minPanSpeed, height * s.panSpeedPerMeterHeight);

        /// <summary>Highest allowed height: the normal limit, or the strategic limit in strategic view.</summary>
        public static float MaxHeight(CameraSettings s, bool strategic) =>
            strategic ? s.strategicMaxHeight : s.maxNormalHeight;

        /// <summary>
        /// Applies <paramref name="wheelNotches"/> zoom steps to a target height
        /// (positive = zoom in) and clamps it.
        /// </summary>
        public static float ZoomTarget(CameraSettings s, float targetHeight, float wheelNotches, bool strategic)
        {
            float factor = Mathf.Pow(1f - s.zoomStepFraction, wheelNotches);
            return Mathf.Clamp(targetHeight * factor, s.minHeight, MaxHeight(s, strategic));
        }

        /// <summary>Keeps a focus point inside the map square.</summary>
        public static Vector2 ClampFocus(Vector2 focus, float mapSize) =>
            new Vector2(Mathf.Clamp(focus.x, 0f, mapSize), Mathf.Clamp(focus.y, 0f, mapSize));

        /// <summary>
        /// Converts a screen-space pan direction (x right, y forward) into a world XZ
        /// direction for the camera's yaw.
        /// </summary>
        public static Vector2 PanDirectionWorld(Vector2 screenDir, float yawDegrees)
        {
            float r = yawDegrees * Mathf.Deg2Rad;
            float sin = Mathf.Sin(r), cos = Mathf.Cos(r);
            // forward = (sin, cos), right = (cos, -sin) in XZ for a Y-up yaw.
            return new Vector2(screenDir.x * cos + screenDir.y * sin, -screenDir.x * sin + screenDir.y * cos);
        }

        /// <summary>
        /// Computes the camera pose orbiting a focus point on the ground. The camera is
        /// pushed up when the ground under it would come within the clearance.
        /// </summary>
        public static Pose ComputePose(ITerrainQuery terrain, CameraSettings s, Vector2 focus, float height, float yawDegrees)
        {
            float groundAtFocus = terrain.GetHeight(focus.x, focus.y);
            float pitch = PitchForHeight(s, height);
            var rotation = Quaternion.Euler(pitch, yawDegrees, 0f);
            float distance = height / Mathf.Sin(pitch * Mathf.Deg2Rad);
            var focusPoint = new Vector3(focus.x, groundAtFocus, focus.y);
            Vector3 position = focusPoint - rotation * Vector3.forward * distance;

            float minY = terrain.GetHeight(position.x, position.z) + s.groundClearance;
            if (position.y < minY) position.y = minY;
            return new Pose(position, rotation);
        }

        /// <summary>
        /// Height at which a straight-down view with the given vertical FOV and aspect
        /// shows the whole map. Used for the strategic "fit map" toggle.
        /// </summary>
        public static float HeightToFitMap(float mapSize, float verticalFovDegrees, float aspect)
        {
            float halfV = Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad);
            float halfH = halfV * Mathf.Max(aspect, 0.01f);
            float needV = mapSize * 0.5f / halfV;
            float needH = mapSize * 0.5f / halfH;
            return Mathf.Max(needV, needH);
        }
    }
}
