// Editor-only head movement for testing without a phone: hold the right mouse button and
// move the mouse (or use the arrow keys) to look around. Disabled on devices and whenever
// an XR headset is running, where the Tracked Pose Driver moves the camera.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace SunPath
{
    public class EditorMouseLook : MonoBehaviour
    {
        public float degrees_per_pixel = 0.15f;
        public float keyboard_degrees_per_second = 60f;

        float yaw;
        float pitch;

        void Start()
        {
            if (!Application.isEditor || XRSettings.isDeviceActive)
            {
                enabled = false;
                return;
            }
            // Without a headset the Tracked Pose Driver would hold the camera still.
            var pose_driver = GetComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            if (pose_driver != null) pose_driver.enabled = false;
            Vector3 angles = transform.localEulerAngles;
            yaw = angles.y;
            pitch = angles.x > 180f ? angles.x - 360f : angles.x;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * degrees_per_pixel;
                pitch -= delta.y * degrees_per_pixel;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                float step = keyboard_degrees_per_second * Time.unscaledDeltaTime;
                if (keyboard.leftArrowKey.isPressed) yaw -= step;
                if (keyboard.rightArrowKey.isPressed) yaw += step;
                if (keyboard.upArrowKey.isPressed) pitch -= step;
                if (keyboard.downArrowKey.isPressed) pitch += step;
            }
            pitch = Mathf.Clamp(pitch, -89f, 89f);
            transform.localRotation = Quaternion.Euler(pitch, yaw, 0f);
        }
    }
}
