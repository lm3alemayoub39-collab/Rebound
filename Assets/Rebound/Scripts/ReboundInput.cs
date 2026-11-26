using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rebound
{
    /// <summary>Explicitly claimed input devices for local players.</summary>
    public enum LocalDevice
    {
        KeyboardMain = 0,
        KeyboardArrows = 1,
        Gamepad1 = 2,
        Gamepad2 = 3,
        Gamepad3 = 4,
        KeyboardIJKL = 5,
        KeyboardNumpad = 6
    }

    public struct InputFrame
    {
        public float move;
        public bool jumpPressed;
        public bool jumpHeld;
        public Vector2 aim;
        public bool skipPressed;
    }

    /// <summary>
    /// Per-player input. Bindings are claimed explicitly in the local setup
    /// panels instead of being inferred from the player index, so two keyboard
    /// players can never steer the same ball.
    /// </summary>
    public static class ReboundInput
    {
        public static readonly LocalDevice[] Bindings = new LocalDevice[4]
        {
            LocalDevice.KeyboardMain, LocalDevice.KeyboardArrows, LocalDevice.KeyboardIJKL, LocalDevice.KeyboardNumpad
        };

        static readonly LocalDevice[][] Options =
        {
            new[] { LocalDevice.KeyboardMain, LocalDevice.Gamepad1, LocalDevice.Gamepad2, LocalDevice.Gamepad3 },
            new[] { LocalDevice.KeyboardArrows, LocalDevice.Gamepad1, LocalDevice.Gamepad2, LocalDevice.Gamepad3, LocalDevice.KeyboardIJKL, LocalDevice.KeyboardNumpad },
            new[] { LocalDevice.KeyboardIJKL, LocalDevice.Gamepad1, LocalDevice.Gamepad2, LocalDevice.Gamepad3, LocalDevice.KeyboardNumpad },
            new[] { LocalDevice.KeyboardNumpad, LocalDevice.Gamepad1, LocalDevice.Gamepad2, LocalDevice.Gamepad3, LocalDevice.KeyboardArrows }
        };

        public static void LoadFromSave()
        {
            for (int i = 0; i < 4; i++)
            {
                int v = Mathf.Clamp(Save.LocalDevices[i], 0, (int)LocalDevice.KeyboardNumpad);
                if (!Allows(i, (LocalDevice)v) || !IsDeviceAvailable((LocalDevice)v)) v = (int)Options[i][0];
                Bindings[i] = (LocalDevice)v;
            }
            EnsureUnique();
        }

        public static void StoreToSave()
        {
            for (int i = 0; i < 4; i++) Save.LocalDevices[i] = (int)Bindings[i];
            Save.Store();
        }

        public static void ResetDefaults()
        {
            Bindings[0] = LocalDevice.KeyboardMain;
            Bindings[1] = GamepadCount > 0 ? LocalDevice.Gamepad1 : LocalDevice.KeyboardArrows;
            Bindings[2] = GamepadCount > 1 ? LocalDevice.Gamepad2 : LocalDevice.KeyboardIJKL;
            Bindings[3] = GamepadCount > 2 ? LocalDevice.Gamepad3 : LocalDevice.KeyboardNumpad;
            EnsureUnique();
            StoreToSave();
        }

        static int GamepadCount
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Gamepad.all.Count;
#else
                return 0;
#endif
            }
        }

        public static bool IsDeviceAvailable(LocalDevice device)
        {
            if (device == LocalDevice.Gamepad1) return GamepadCount > 0;
            if (device == LocalDevice.Gamepad2) return GamepadCount > 1;
            if (device == LocalDevice.Gamepad3) return GamepadCount > 2;
            return true;
        }

        public static bool Allows(int slot, LocalDevice device)
        {
            if (slot < 0 || slot > 3) return false;
            var list = Options[Mathf.Clamp(slot, 0, 3)];
            for (int i = 0; i < list.Length; i++) if (list[i] == device) return true;
            return false;
        }

        public static LocalDevice[] Available(int slot)
        {
            return Options[Mathf.Clamp(slot, 0, 3)];
        }

        public static void EnsureUnique()
        {
            for (int i = 0; i < 4; i++)
            {
                if (!Allows(i, Bindings[i]) || !IsDeviceAvailable(Bindings[i])) Bindings[i] = Options[i][0];
                for (int j = 0; j < i; j++)
                {
                    if (Bindings[j] != Bindings[i]) continue;
                    var list = Options[i];
                    for (int k = 0; k < list.Length; k++)
                    {
                        if (!IsDeviceAvailable(list[k])) continue;
                        bool used = false;
                        for (int m = 0; m < i; m++) if (Bindings[m] == list[k]) used = true;
                        if (!used) { Bindings[i] = list[k]; break; }
                    }
                }
            }
        }

        public static void Cycle(int slot)
        {
            if (slot < 0 || slot > 3) return;
            var list = Options[slot];
            int start = 0;
            for (int i = 0; i < list.Length; i++) if (list[i] == Bindings[slot]) { start = i + 1; break; }
            for (int step = 0; step < list.Length; step++)
            {
                var candidate = list[(start + step) % list.Length];
                if (!IsDeviceAvailable(candidate)) continue;
                bool used = false;
                for (int j = 0; j < 4; j++) if (j != slot && Bindings[j] == candidate) used = true;
                if (!used) { Bindings[slot] = candidate; StoreToSave(); return; }
            }
        }

        public static string DeviceName(LocalDevice device)
        {
            switch (device)
            {
                case LocalDevice.KeyboardMain: return "KEYBOARD  (A / D · SPACE · MOUSE)";
                case LocalDevice.KeyboardArrows: return "ARROWS  (← / → · R-SHIFT)";
                case LocalDevice.Gamepad1: return "GAMEPAD 1";
                case LocalDevice.Gamepad2: return "GAMEPAD 2";
                case LocalDevice.Gamepad3: return "GAMEPAD 3";
                case LocalDevice.KeyboardIJKL: return "KEYS  (J / L · I)";
                default: return "NUMPAD  (4 / 6 · 8)";
            }
        }

        public static string DeviceShort(LocalDevice device)
        {
            switch (device)
            {
                case LocalDevice.KeyboardMain: return "KEYBOARD";
                case LocalDevice.KeyboardArrows: return "ARROWS";
                case LocalDevice.Gamepad1: return "PAD 1";
                case LocalDevice.Gamepad2: return "PAD 2";
                case LocalDevice.Gamepad3: return "PAD 3";
                case LocalDevice.KeyboardIJKL: return "IJKL";
                default: return "NUMPAD";
            }
        }

        /// <summary>Uses the explicitly claimed binding for this player.</summary>
        public static InputFrame Get(int slot, bool useMouseAim)
        {
            var f = new InputFrame { aim = Vector2.up };
            ReadDevice(Bindings[Mathf.Clamp(slot, 0, 3)], useMouseAim, ref f);
            return f;
        }

        /// <summary>Factory keyboard/mouse mapping for solo and online play.</summary>
        public static InputFrame GetDefault(int slot, bool useMouseAim)
        {
            var f = new InputFrame { aim = Vector2.up };
            LocalDevice device = slot <= 0 ? LocalDevice.KeyboardMain
                : slot == 1 ? (GamepadCount > 0 ? LocalDevice.Gamepad1 : LocalDevice.KeyboardArrows)
                : slot == 2 ? (GamepadCount > 1 ? LocalDevice.Gamepad2 : LocalDevice.KeyboardIJKL)
                : (GamepadCount > 2 ? LocalDevice.Gamepad3 : LocalDevice.KeyboardNumpad);
            ReadDevice(device, useMouseAim && slot == 0, ref f);
            return f;
        }

        static void ReadDevice(LocalDevice device, bool useMouseAim, ref InputFrame f)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = PadFor(device);
            if (pad != null)
            {
                f.move = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(f.move) < 0.18f) f.move = 0f;
                f.jumpPressed = pad.buttonSouth.wasPressedThisFrame;
                f.jumpHeld = pad.buttonSouth.isPressed;
                var stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.16f) f.aim = stick.normalized;
                return;
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                ReadKeyboard(device, ref f);
                if (useMouseAim && device == LocalDevice.KeyboardMain)
                {
                    var mouse = Mouse.current;
                    if (mouse != null) f.aim = Vector2.zero; // resolved against this player's camera
                }
                return;
            }
#else
            ReadLegacy(device, ref f);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static Gamepad PadFor(LocalDevice device)
        {
            if (Gamepad.all.Count == 0) return null;
            int index = -1;
            if (device == LocalDevice.Gamepad1) index = 0;
            else if (device == LocalDevice.Gamepad2) index = 1;
            else if (device == LocalDevice.Gamepad3) index = 2;
            if (index < 0 || index >= Gamepad.all.Count) return null;
            return Gamepad.all[index];
        }

        static void ReadKeyboard(LocalDevice device, ref InputFrame f)
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            switch (device)
            {
                case LocalDevice.KeyboardMain:
                    if (kb.aKey.isPressed) f.move -= 1f;
                    if (kb.dKey.isPressed) f.move += 1f;
                    f.jumpPressed = kb.spaceKey.wasPressedThisFrame;
                    f.jumpHeld = kb.spaceKey.isPressed;
                    if (kb.tKey.wasPressedThisFrame) f.skipPressed = true;
                    break;
                case LocalDevice.KeyboardArrows:
                    if (kb.leftArrowKey.isPressed) f.move -= 1f;
                    if (kb.rightArrowKey.isPressed) f.move += 1f;
                    f.jumpPressed = kb.rightShiftKey.wasPressedThisFrame;
                    f.jumpHeld = kb.rightShiftKey.isPressed;
                    break;
                case LocalDevice.KeyboardIJKL:
                    if (kb.jKey.isPressed) f.move -= 1f;
                    if (kb.lKey.isPressed) f.move += 1f;
                    f.jumpPressed = kb.iKey.wasPressedThisFrame;
                    f.jumpHeld = kb.iKey.isPressed;
                    break;
                case LocalDevice.KeyboardNumpad:
                    if (kb.numpad4Key.isPressed) f.move -= 1f;
                    if (kb.numpad6Key.isPressed) f.move += 1f;
                    f.jumpPressed = kb.numpad8Key.wasPressedThisFrame;
                    f.jumpHeld = kb.numpad8Key.isPressed;
                    break;
            }
        }
#else
        static void ReadLegacy(LocalDevice device, ref InputFrame f)
        {
            switch (device)
            {
                case LocalDevice.KeyboardMain:
                    if (Input.GetKey(KeyCode.A)) f.move -= 1f;
                    if (Input.GetKey(KeyCode.D)) f.move += 1f;
                    f.jumpPressed = Input.GetKeyDown(KeyCode.Space);
                    f.jumpHeld = Input.GetKey(KeyCode.Space);
                    if (Input.GetKeyDown(KeyCode.T)) f.skipPressed = true;
                    break;
                case LocalDevice.KeyboardArrows:
                    if (Input.GetKey(KeyCode.LeftArrow)) f.move -= 1f;
                    if (Input.GetKey(KeyCode.RightArrow)) f.move += 1f;
                    f.jumpPressed = Input.GetKeyDown(KeyCode.RightShift);
                    f.jumpHeld = Input.GetKey(KeyCode.RightShift);
                    break;
                case LocalDevice.KeyboardIJKL:
                    if (Input.GetKey(KeyCode.J)) f.move -= 1f;
                    if (Input.GetKey(KeyCode.L)) f.move += 1f;
                    f.jumpPressed = Input.GetKeyDown(KeyCode.I);
                    f.jumpHeld = Input.GetKey(KeyCode.I);
                    break;
                case LocalDevice.KeyboardNumpad:
                    if (Input.GetKey(KeyCode.Keypad4)) f.move -= 1f;
                    if (Input.GetKey(KeyCode.Keypad6)) f.move += 1f;
                    f.jumpPressed = Input.GetKeyDown(KeyCode.Keypad8);
                    f.jumpHeld = Input.GetKey(KeyCode.Keypad8);
                    break;
            }
        }
#endif

        public static Vector2 MouseAim(Camera cam, Vector2 screen, Vector2 worldPos)
        {
            if (cam == null) return Vector2.up;
            Vector3 world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            Vector2 dir = (Vector2)world - worldPos;
            return dir.sqrMagnitude < 0.16f ? Vector2.up : dir.normalized;
        }
    }
}
