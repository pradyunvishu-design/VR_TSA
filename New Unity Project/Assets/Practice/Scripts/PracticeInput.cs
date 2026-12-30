#if ENABLE_INPUT_SYSTEM && (!ENABLE_LEGACY_INPUT_MANAGER || (UNITY_ANDROID && !UNITY_EDITOR))
#define PULSE_INPUT_SYSTEM
#endif

using UnityEngine;
#if PULSE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace First180.Practice
{
    /// <summary>
    /// Keyboard/mouse equivalents for desktop testing. Quest's Input System-only profile must
    /// never enter UnityEngine.Input, even if a keyboard isn't present. XR controller poses
    /// and buttons are handled separately using UnityEngine.XR.
    /// </summary>
    internal static class PracticeInput
    {
#if PULSE_INPUT_SYSTEM
        public static Vector3 Pointer => Mouse.current?.position.ReadValue() ?? Vector2.zero;
        // The project's two legacy Mouse axes are both scaled by 0.1.
        public static Vector2 Look => (Mouse.current?.delta.ReadValue() ?? Vector2.zero) * .1f;
        public static bool Held(KeyCode key) => Button(key)?.isPressed ?? false;
        public static bool Down(KeyCode key) => Button(key)?.wasPressedThisFrame ?? false;
        public static bool Up(KeyCode key) => Button(key)?.wasReleasedThisFrame ?? false;
        public static bool MouseHeld(int index) => MouseButton(index)?.isPressed ?? false;
        public static bool MouseDown(int index) => MouseButton(index)?.wasPressedThisFrame ?? false;

        static ButtonControl Button(KeyCode key)
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return null;
            if (key >= KeyCode.A && key <= KeyCode.Z)
                return keyboard[Key.A + (key - KeyCode.A)];
            if (key >= KeyCode.Alpha1 && key <= KeyCode.Alpha9)
                return keyboard[Key.Digit1 + (key - KeyCode.Alpha1)];
            return key switch
            {
                KeyCode.Alpha0 => keyboard.digit0Key,
                KeyCode.UpArrow => keyboard.upArrowKey,
                KeyCode.DownArrow => keyboard.downArrowKey,
                KeyCode.LeftArrow => keyboard.leftArrowKey,
                KeyCode.RightArrow => keyboard.rightArrowKey,
                KeyCode.Space => keyboard.spaceKey,
                KeyCode.Escape => keyboard.escapeKey,
                KeyCode.Tab => keyboard.tabKey,
                KeyCode.Return => keyboard.enterKey,
                KeyCode.Backspace => keyboard.backspaceKey,
                KeyCode.LeftShift => keyboard.leftShiftKey,
                KeyCode.RightShift => keyboard.rightShiftKey,
                KeyCode.LeftControl => keyboard.leftCtrlKey,
                KeyCode.RightControl => keyboard.rightCtrlKey,
                _ => null
            };
        }

        static ButtonControl MouseButton(int index)
        {
            var mouse = Mouse.current;
            if (mouse == null) return null;
            return index switch
            {
                0 => mouse.leftButton,
                1 => mouse.rightButton,
                2 => mouse.middleButton,
                _ => null
            };
        }
#else
        public static Vector3 Pointer => Input.mousePosition;
        public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static bool Held(KeyCode key) => Input.GetKey(key);
        public static bool Down(KeyCode key) => Input.GetKeyDown(key);
        public static bool Up(KeyCode key) => Input.GetKeyUp(key);
        public static bool MouseHeld(int index) => Input.GetMouseButton(index);
        public static bool MouseDown(int index) => Input.GetMouseButtonDown(index);
#endif
    }
}
