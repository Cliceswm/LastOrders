using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace LastOrders
{
    /// <summary>
    /// Wraps mouse and keyboard input so the game works with either the new Input System
    /// package or the old Input Manager (whichever the project has switched on).
    /// </summary>
    public static class PlayerInput
    {
#if ENABLE_INPUT_SYSTEM
        public static bool Pressed { get { return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame; } }
        public static bool Held { get { return Mouse.current != null && Mouse.current.leftButton.isPressed; } }
        public static bool Released { get { return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame; } }
        public static Vector2 Position { get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; } }
        public static float Scroll { get { return Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.ReadValue().y / 120f, -3f, 3f) : 0f; } }
        public static bool Pause { get { return Key(Keyboard.current != null ? Keyboard.current.escapeKey : null) || Key(Keyboard.current != null ? Keyboard.current.pKey : null); } }
        public static bool Restart { get { return Key(Keyboard.current != null ? Keyboard.current.rKey : null); } }
        public static bool Mute { get { return Key(Keyboard.current != null ? Keyboard.current.mKey : null); } }
        public static bool DebugToggle { get { return Key(Keyboard.current != null ? Keyboard.current.hKey : null); } }

        static bool Key(UnityEngine.InputSystem.Controls.KeyControl k)
        {
            return k != null && k.wasPressedThisFrame;
        }
#else
        public static bool Pressed { get { return Input.GetMouseButtonDown(0); } }
        public static bool Held { get { return Input.GetMouseButton(0); } }
        public static bool Released { get { return Input.GetMouseButtonUp(0); } }
        public static Vector2 Position { get { return Input.mousePosition; } }
        public static float Scroll { get { return Mathf.Clamp(Input.mouseScrollDelta.y, -3f, 3f); } }
        public static bool Pause { get { return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P); } }
        public static bool Restart { get { return Input.GetKeyDown(KeyCode.R); } }
        public static bool Mute { get { return Input.GetKeyDown(KeyCode.M); } }
        public static bool DebugToggle { get { return Input.GetKeyDown(KeyCode.H); } }
#endif
    }
}
