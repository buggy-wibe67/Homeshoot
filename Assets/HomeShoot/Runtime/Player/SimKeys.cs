// HomeShoot — lecture clavier/souris pour la simulation, compatible Input System (modèle Unity 6)
// et ancien Input Manager.
using UnityEngine;
#if HOMESHOOT_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HomeShoot.Player
{
    public enum SimKey
    {
        W, A, S, D, Q, E, C, T, H, F, L, R, M, X, Y, Tab, Enter, Space, Backspace, Escape, F1, Up, Down, Left, Right,
        Digit1, Digit2, Digit3, Digit4, Digit5, Digit6,
    }

    public static class SimKeys
    {
#if HOMESHOOT_INPUT_SYSTEM
        static Key Map(SimKey k)
        {
            switch (k)
            {
                case SimKey.W: return Key.W;
                case SimKey.A: return Key.A;
                case SimKey.S: return Key.S;
                case SimKey.D: return Key.D;
                case SimKey.Q: return Key.Q;
                case SimKey.E: return Key.E;
                case SimKey.C: return Key.C;
                case SimKey.T: return Key.T;
                case SimKey.H: return Key.H;
                case SimKey.F: return Key.F;
                case SimKey.L: return Key.L;
                case SimKey.R: return Key.R;
                case SimKey.M: return Key.M;
                case SimKey.X: return Key.X;
                case SimKey.Y: return Key.Y;
                case SimKey.Tab: return Key.Tab;
                case SimKey.Enter: return Key.Enter;
                case SimKey.Space: return Key.Space;
                case SimKey.Backspace: return Key.Backspace;
                case SimKey.Escape: return Key.Escape;
                case SimKey.F1: return Key.F1;
                case SimKey.Up: return Key.UpArrow;
                case SimKey.Down: return Key.DownArrow;
                case SimKey.Left: return Key.LeftArrow;
                case SimKey.Right: return Key.RightArrow;
                case SimKey.Digit1: return Key.Digit1;
                case SimKey.Digit2: return Key.Digit2;
                case SimKey.Digit3: return Key.Digit3;
                case SimKey.Digit4: return Key.Digit4;
                case SimKey.Digit5: return Key.Digit5;
                default: return Key.Digit6;
            }
        }

        public static bool Held(SimKey k) => Keyboard.current != null && Keyboard.current[Map(k)].isPressed;
        public static bool Down(SimKey k) => Keyboard.current != null && Keyboard.current[Map(k)].wasPressedThisFrame;
        public static bool MouseLeftHeld => Mouse.current != null && Mouse.current.leftButton.isPressed;
        public static bool MouseLeftDown => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool MouseRightHeld => Mouse.current != null && Mouse.current.rightButton.isPressed;
        /// <summary>Déplacement de la souris en pixels pour cette image.</summary>
        public static Vector2 MouseDelta => Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
        static KeyCode Map(SimKey k)
        {
            switch (k)
            {
                case SimKey.Tab: return KeyCode.Tab;
                case SimKey.Enter: return KeyCode.Return;
                case SimKey.Space: return KeyCode.Space;
                case SimKey.Backspace: return KeyCode.Backspace;
                case SimKey.Escape: return KeyCode.Escape;
                case SimKey.F1: return KeyCode.F1;
                case SimKey.Up: return KeyCode.UpArrow;
                case SimKey.Down: return KeyCode.DownArrow;
                case SimKey.Left: return KeyCode.LeftArrow;
                case SimKey.Right: return KeyCode.RightArrow;
                case SimKey.Digit1: return KeyCode.Alpha1;
                case SimKey.Digit2: return KeyCode.Alpha2;
                case SimKey.Digit3: return KeyCode.Alpha3;
                case SimKey.Digit4: return KeyCode.Alpha4;
                case SimKey.Digit5: return KeyCode.Alpha5;
                case SimKey.Digit6: return KeyCode.Alpha6;
                default: return (KeyCode)System.Enum.Parse(typeof(KeyCode), k.ToString());
            }
        }

        public static bool Held(SimKey k) => Input.GetKey(Map(k));
        public static bool Down(SimKey k) => Input.GetKeyDown(Map(k));
        public static bool MouseLeftHeld => Input.GetMouseButton(0);
        public static bool MouseLeftDown => Input.GetMouseButtonDown(0);
        public static bool MouseRightHeld => Input.GetMouseButton(1);
        public static Vector2 MouseDelta => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
#endif
    }
}
