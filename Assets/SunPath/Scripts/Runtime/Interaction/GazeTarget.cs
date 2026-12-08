// Base class for everything the student can point at with their gaze (menu buttons, the sun).
// GazePointer calls these. A collider on the same object (or a child) on the "Gaze" layer
// makes it hittable.
using UnityEngine;

namespace SunPath
{
    public abstract class GazeTarget : MonoBehaviour
    {
        // Seconds of steady gaze that count as a button press (0 = no dwell click).
        public virtual float dwell_click_seconds => 0f;

        public virtual void on_gaze_enter() { }
        public virtual void on_gaze_exit() { }
        public virtual void on_gaze_stay(float seconds) { }
        public virtual void on_press() { }
        public virtual void on_hold(Vector3 gaze_direction) { }
        public virtual void on_release() { }
    }
}
