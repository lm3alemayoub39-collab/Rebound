using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rebound
{
    /// <summary>Input abstraction (new Input System with legacy fallback).</summary>
    public static class In
    {
        public static bool Left
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && (kb.aKey.isPressed || kb.leftArrowKey.isPressed);
#else
                return Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
#endif
            }
        }

        public static bool Right
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && (kb.dKey.isPressed || kb.rightArrowKey.isPressed);
#else
                return Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
#endif
            }
        }

        public static bool LeftPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow);
#endif
            }
        }

        public static bool RightPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow);
#endif
            }
        }

        public static bool UpPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && kb.upArrowKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.UpArrow);
#endif
            }
        }

        public static bool DownPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && kb.downArrowKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.DownArrow);
#endif
            }
        }

        public static bool EnterPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
#else
                return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            }
        }

        public static bool SpacePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && kb.spaceKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Space);
#endif
            }
        }

        public static bool RestartPressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && kb.rKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.R);
#endif
            }
        }

        public static bool PausePressed
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var kb = Keyboard.current;
                return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }

        public static Vector2 MousePosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                var m = Mouse.current;
                return m != null ? m.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
#else
                return Input.mousePosition;
#endif
            }
        }
    }

    public static class BallPalette
    {
        public static readonly Color[] Colors =
        {
            Art.Ice,
            Art.Cyan,
            Art.Pink,
            Art.Green,
            Art.Orange,
            Art.Purple
        };

        public static readonly string[] Names =
        {
            "Frost",
            "Cyan",
            "Magenta",
            "Lime",
            "Solar",
            "Violet"
        };

        public static Color Current
        {
            get
            {
                int i = Mathf.Clamp(Save.BallColorIndex, 0, Colors.Length - 1);
                return Colors[i];
            }
        }

        public static string CurrentName
        {
            get
            {
                int i = Mathf.Clamp(Save.BallColorIndex, 0, Names.Length - 1);
                return Names[i];
            }
        }
    }
}
