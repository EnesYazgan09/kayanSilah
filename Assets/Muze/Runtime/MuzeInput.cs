using UnityEngine;
using UnityEngine.InputSystem;

namespace Muze
{
    // Reads the installed Input System directly; no legacy input setting is required.
    public static class MuzeInput
    {
        public static bool Held(Key key) => Keyboard.current != null && Keyboard.current[key].isPressed;
        public static bool Pressed(Key key) => Keyboard.current != null && Keyboard.current[key].wasPressedThisFrame;
        public static Vector2 Move => Vector2.ClampMagnitude(new Vector2(
            (Held(Key.D) ? 1 : 0) - (Held(Key.A) ? 1 : 0),
            (Held(Key.W) ? 1 : 0) - (Held(Key.S) ? 1 : 0)), 1);
        public static Vector2 Look => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
        public static bool Fire => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool FirePressed => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool Aim => Mouse.current != null && Mouse.current.rightButton.isPressed;
        public static float Scroll => Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
    }
}
