using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Controls;

namespace MiniFootball
{
    public enum FootballButton
    {
        GroundPass, ThroughPass, LoftPass, Shoot, Sprint, Tackle, Switch, Curl, Feint, KnockOn,
        Retry, Pause, Up, Down, Left, Right
    }

    public static class FootballControls
    {
        const string Prefix = "MiniFootball.Controls.v1.";
        static readonly Key[] DefaultKeys = {
            Key.J, Key.U, Key.I, Key.K, Key.LeftShift, Key.L, Key.Q, Key.C, Key.Space, Key.E,
            Key.R, Key.Escape, Key.W, Key.S, Key.A, Key.D
        };
        static readonly GamepadButton[] DefaultPad = {
            GamepadButton.South, GamepadButton.North, GamepadButton.West, GamepadButton.East,
            GamepadButton.RightTrigger, GamepadButton.LeftTrigger, GamepadButton.LeftShoulder, GamepadButton.RightShoulder,
            GamepadButton.RightStick, GamepadButton.LeftStick, GamepadButton.DpadDown, GamepadButton.Start
        };
        static readonly GamepadButton[] PadButtons = {
            GamepadButton.South, GamepadButton.North, GamepadButton.West, GamepadButton.East,
            GamepadButton.RightTrigger, GamepadButton.LeftTrigger, GamepadButton.LeftShoulder, GamepadButton.RightShoulder,
            GamepadButton.LeftStick, GamepadButton.RightStick, GamepadButton.DpadUp, GamepadButton.DpadDown,
            GamepadButton.DpadLeft, GamepadButton.DpadRight, GamepadButton.Select, GamepadButton.Start
        };
        static readonly string[] PadNames = {
            "South (A / ×)", "North (Y / △)", "West (X / □)", "East (B / ○)",
            "RT", "LT", "LB", "RB", "L3", "R3", "D-pad up", "D-pad down", "D-pad left", "D-pad right", "Select", "Start"
        };
        public static readonly string[] Names = {
            "Ground pass", "Through pass", "Lofted pass", "Shoot / header", "Sprint", "Tackle", "Switch player",
            "Curve shot (hold)", "Body feint", "Knock-on", "Retry drill", "Pause / back",
            "Move up", "Move down", "Move left", "Move right"
        };

        static readonly Key[] keys = (Key[])DefaultKeys.Clone();
        static readonly GamepadButton[] pad = (GamepadButton[])DefaultPad.Clone();
        static bool rightShiftSprints;
        static readonly string[] hints = new string[DefaultKeys.Length];
        static Keyboard hintKeyboard;
        static string hintLayout;
        public static int DeadzonePercent { get; private set; } = 15;
        public static int AssistanceLevel { get; private set; } = 2;
        public static float PassingAssistance => .5f * AssistanceLevel;
        public static int ActionCount(bool gamepad) => gamepad ? pad.Length : keys.Length;
        public static bool PadConnected => Gamepad.current != null;

        public static void Load()
        {
            for (int i = 0; i < keys.Length; i++) keys[i] = (Key)PlayerPrefs.GetInt(Prefix + "Key" + i, (int)DefaultKeys[i]);
            for (int i = 0; i < pad.Length; i++) pad[i] = (GamepadButton)PlayerPrefs.GetInt(Prefix + "Pad" + i, (int)DefaultPad[i]);
            if (!ControlMapping.IsValid(keys, ValidKey)) DefaultKeys.CopyTo(keys, 0);
            if (!ControlMapping.IsValid(pad, button => Array.IndexOf(PadButtons, button) >= 0)) DefaultPad.CopyTo(pad, 0);
            DeadzonePercent = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Deadzone", 15), 0, 35);
            AssistanceLevel = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Assistance", 2), 0, 2);
            RefreshBindings();
        }

        public static void SetOptions(int deadzone, int assistance)
        {
            DeadzonePercent = Mathf.Clamp(deadzone, 0, 35);
            AssistanceLevel = Mathf.Clamp(assistance, 0, 2);
            PlayerPrefs.SetInt(Prefix + "Deadzone", DeadzonePercent);
            PlayerPrefs.SetInt(Prefix + "Assistance", AssistanceLevel);
            PlayerPrefs.Save();
        }

        static void SaveBindings()
        {
            for (int i = 0; i < keys.Length; i++) PlayerPrefs.SetInt(Prefix + "Key" + i, (int)keys[i]);
            for (int i = 0; i < pad.Length; i++) PlayerPrefs.SetInt(Prefix + "Pad" + i, (int)pad[i]);
            PlayerPrefs.Save();
            RefreshBindings();
        }

        static bool ValidKey(Key key) =>
            ((int)key > (int)Key.None && (int)key <= (int)Key.OEM5) ||
            ((int)key >= (int)Key.F13 && (int)key <= (int)Key.MediaForward);

        static void RefreshBindings()
        {
            rightShiftSprints = keys[(int)FootballButton.Sprint] == Key.LeftShift && Array.IndexOf(keys, Key.RightShift) < 0;
            Array.Clear(hints, 0, hints.Length);
        }

        public static void RestoreBindings(bool gamepad)
        {
            if (gamepad) DefaultPad.CopyTo(pad, 0);
            else DefaultKeys.CopyTo(keys, 0);
            SaveBindings();
        }

        public static bool Capture(FootballButton action, bool gamepad, out int swapped)
        {
            swapped = -1;
            if (gamepad)
            {
                var device = Gamepad.current;
                if (device == null || (int)action >= pad.Length) return false;
                foreach (var input in PadButtons)
                    if (device[input].wasPressedThisFrame)
                    {
                        swapped = ControlMapping.Assign(pad, (int)action, input);
                        SaveBindings();
                        return true;
                    }
            }
            else if (Keyboard.current != null)
            {
                foreach (var input in Keyboard.current.allKeys)
                    if (ValidKey(input.keyCode) && input.wasPressedThisFrame)
                    {
                        swapped = ControlMapping.Assign(keys, (int)action, input.keyCode);
                        SaveBindings();
                        return true;
                    }
            }
            return false;
        }

        public static string BindingName(FootballButton action, bool gamepad)
        {
            int index = (int)action;
            if (gamepad) return index < pad.Length ? PadNames[Array.IndexOf(PadButtons, pad[index])] : "Left stick";
            return Keyboard.current?[keys[index]].displayName ?? keys[index].ToString();
        }

        public static string Hint(FootballButton action)
        {
            var current = Keyboard.current;
            string layout = current?.keyboardLayout;
            if (current != hintKeyboard || layout != hintLayout)
            {
                hintKeyboard = current;
                hintLayout = layout;
                Array.Clear(hints, 0, hints.Length);
            }
            return hints[(int)action] ??= BindingName(action, false) + " / " + BindingName(action, true);
        }

        static bool Read(FootballButton action, bool edge)
        {
            int index = (int)action;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                var key = keyboard[keys[index]];
                if (edge ? key.wasPressedThisFrame : key.isPressed) return true;
                if (action == FootballButton.Sprint && rightShiftSprints &&
                    (edge ? keyboard.rightShiftKey.wasPressedThisFrame : keyboard.rightShiftKey.isPressed)) return true;
            }
            var controller = Gamepad.current;
            if (index >= pad.Length || controller == null) return false;
            var button = controller[pad[index]];
            return edge ? button.wasPressedThisFrame : button.isPressed;
        }

        public static bool Held(FootballButton action) => Read(action, false);
        public static bool Pressed(FootballButton action) => Read(action, true);
        // Keep charge paired with the device and button that started it, including after a hot-unplug.
        public static ButtonControl ShotPress()
        {
            var key = Keyboard.current?[keys[(int)FootballButton.Shoot]];
            if (key != null && key.wasPressedThisFrame) return key;
            var button = Gamepad.current?[pad[(int)FootballButton.Shoot]];
            return button != null && button.wasPressedThisFrame ? button : null;
        }

        public static bool SkipIntro => Pressed(FootballButton.Feint) || Pressed(FootballButton.GroundPass) ||
            Keyboard.current?.enterKey.wasPressedThisFrame == true;

        public static Vector2 Move()
        {
            var keyboard = new Vector2(
                (Held(FootballButton.Right) ? 1 : 0) - (Held(FootballButton.Left) ? 1 : 0),
                (Held(FootballButton.Up) ? 1 : 0) - (Held(FootballButton.Down) ? 1 : 0));
            if (keyboard.sqrMagnitude > 0) return keyboard.normalized;
            var controller = Gamepad.current;
            if (controller == null) return Vector2.zero;
            var stick = controller.leftStick;
            var raw = new Vector2(stick.x.ReadUnprocessedValue(), stick.y.ReadUnprocessedValue());
            float radius = raw.magnitude;
            float strength = ControlMapping.StickMagnitude(radius, DeadzonePercent);
            return strength > 0 ? raw * (strength / radius) : Vector2.zero;
        }
    }
}
