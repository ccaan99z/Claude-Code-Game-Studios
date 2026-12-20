using System;

namespace AirRTS.CameraSystem
{
    /// <summary>
    /// Decides whether the strategic view is active from the camera height, with
    /// hysteresis so hovering near the threshold does not flicker between views.
    /// </summary>
    public sealed class StrategicViewState
    {
        private readonly float _enterHeight;
        private readonly float _exitHeight;

        /// <summary>True while the strategic view is shown.</summary>
        public bool IsStrategic { get; private set; }

        /// <summary>Raised with the new value whenever the view changes.</summary>
        public event Action<bool> Changed;

        /// <summary>Creates the state. <paramref name="exitHeight"/> must be below <paramref name="enterHeight"/>.</summary>
        public StrategicViewState(float enterHeight, float exitHeight)
        {
            if (exitHeight > enterHeight)
                throw new ArgumentException("Exit height must not exceed enter height.");
            _enterHeight = enterHeight;
            _exitHeight = exitHeight;
        }

        /// <summary>Feeds the current height; returns true if the view changed.</summary>
        public bool Update(float height)
        {
            bool next = IsStrategic ? height >= _exitHeight : height >= _enterHeight;
            if (next == IsStrategic) return false;
            IsStrategic = next;
            Changed?.Invoke(next);
            return true;
        }
    }
}
