// Keyboard + mouse. Works with the new Input System (Unity 6 default) and falls back to the old
// Input Manager if a project has that enabled instead.
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Shotgun
{
    public enum K { Left, Right, Up, Down, A, D, W, S, Jump, Dash, Sword, Restart, Menu, Confirm, Minimap }

    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        static Key Map(K k)
        {
            switch (k)
            {
                case K.Left: return Key.LeftArrow; case K.Right: return Key.RightArrow;
                case K.Up: return Key.UpArrow; case K.Down: return Key.DownArrow;
                case K.A: return Key.A; case K.D: return Key.D; case K.W: return Key.W; case K.S: return Key.S;
                case K.Jump: return Key.Space; case K.Dash: return Key.Q; case K.Sword: return Key.E;
                case K.Restart: return Key.R; case K.Menu: return Key.Escape; case K.Confirm: return Key.Enter;
                case K.Minimap: return Key.M;
            }
            return Key.None;
        }
        public static bool Held(K k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].isPressed; }
        public static bool Pressed(K k) { var kb = Keyboard.current; return kb != null && kb[Map(k)].wasPressedThisFrame; }
        public static Vector2 MousePos { get { var m = Mouse.current; return m != null ? m.position.ReadValue() : Vector2.zero; } }
        public static bool ShootPressed { get { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; } }
#else
        static KeyCode Map(K k)
        {
            switch (k)
            {
                case K.Left: return KeyCode.LeftArrow; case K.Right: return KeyCode.RightArrow;
                case K.Up: return KeyCode.UpArrow; case K.Down: return KeyCode.DownArrow;
                case K.A: return KeyCode.A; case K.D: return KeyCode.D; case K.W: return KeyCode.W; case K.S: return KeyCode.S;
                case K.Jump: return KeyCode.Space; case K.Dash: return KeyCode.Q; case K.Sword: return KeyCode.E;
                case K.Restart: return KeyCode.R; case K.Menu: return KeyCode.Escape; case K.Confirm: return KeyCode.Return;
                case K.Minimap: return KeyCode.M;
            }
            return KeyCode.None;
        }
        public static bool Held(K k) => Input.GetKey(Map(k));
        public static bool Pressed(K k) => Input.GetKeyDown(Map(k));
        public static Vector2 MousePos => Input.mousePosition;
        public static bool ShootPressed => Input.GetMouseButtonDown(0);
#endif
        public static int Horizontal => ((Held(K.D) || Held(K.Right)) ? 1 : 0) - ((Held(K.A) || Held(K.Left)) ? 1 : 0);
        public static int Vertical => ((Held(K.S) || Held(K.Down)) ? 1 : 0) - ((Held(K.W) || Held(K.Up)) ? 1 : 0);   // +1 = down (game space)
    }
}
