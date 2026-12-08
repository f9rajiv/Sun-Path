// The one Cardboard button, read the same way everywhere:
//   phone in a Cardboard viewer: the viewer's lever touches the screen (a touch);
//   Editor: left mouse button or the Space key.
// Touches that start in the top band of the screen are ignored: that is where the
// Cardboard overlay has its own close (X) and settings (gear) buttons.
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunPath
{
    public static class CardboardInput
    {
        const float ignored_top_fraction = 0.15f;

        static bool touch_counts(Touchscreen touchscreen)
        {
            Vector2 start = touchscreen.primaryTouch.startPosition.ReadValue();
            return start.y < Screen.height * (1f - ignored_top_fraction);
        }

        public static bool pressed_this_frame
        {
            get
            {
                Touchscreen touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.wasPressedThisFrame && touch_counts(touchscreen)) return true;
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            }
        }

        public static bool held
        {
            get
            {
                Touchscreen touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.isPressed && touch_counts(touchscreen)) return true;
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.isPressed) return true;
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.isPressed;
            }
        }

        public static bool released_this_frame
        {
            get
            {
                Touchscreen touchscreen = Touchscreen.current;
                if (touchscreen != null && touchscreen.primaryTouch.press.wasReleasedThisFrame) return true;
                Mouse mouse = Mouse.current;
                if (mouse != null && mouse.leftButton.wasReleasedThisFrame) return true;
                Keyboard keyboard = Keyboard.current;
                return keyboard != null && keyboard.spaceKey.wasReleasedThisFrame;
            }
        }
    }
}
