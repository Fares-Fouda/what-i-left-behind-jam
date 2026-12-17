using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind
{
    public enum InputDeviceKind
    {
        KeyboardMouse = 0,
        Gamepad = 1,
        Touch = 2
    }

    /// <summary>
    /// Unified New Input System bridge combining Keyboard/Mouse, Gamepad, and Mobile Touch.
    /// Tracks active input device kind and persists the TouchControlsMode preference.
    /// </summary>
    public static class GameInput
    {
        public const string TouchControlsModePrefKey = "TouchControlsMode"; // 0 = Auto, 1 = On, 2 = Off
        private const float StickDeadzone = 0.2f;
        private const float PogoDownThreshold = -0.5f;
        private const float TouchPressLatchSeconds = 0.12f;
        private const int TouchPressLatchMinFrames = 2;

        public static InputDeviceKind LastDevice { get; private set; } = InputDeviceKind.KeyboardMouse;

        public static event Action<InputDeviceKind> OnLastDeviceChanged;
        public static event Action<int> OnTouchModeChanged;

        private static bool _touchMoveLeftHeld;
        private static bool _touchMoveRightHeld;
        private static bool _touchJumpHeld;
        private static float _touchJumpPressLatchTimer;
        private static int _touchJumpPressLatchFrames;
        private static bool _touchPogoHeld;
        private static float _touchPogoPressLatchTimer;
        private static int _touchPogoPressLatchFrames;
        private static GameInputRunner _runner;

        public static bool HasActiveTouchInput => _touchMoveLeftHeld
            || _touchMoveRightHeld
            || _touchJumpHeld
            || _touchPogoHeld
            || _touchJumpPressLatchTimer > 0f
            || _touchJumpPressLatchFrames > 0
            || _touchPogoPressLatchTimer > 0f
            || _touchPogoPressLatchFrames > 0;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int IsMobileWebGLBrowser();
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            LastDevice = InputDeviceKind.KeyboardMouse;
            OnLastDeviceChanged = null;
            OnTouchModeChanged = null;
            _runner = null;
            ClearTouchInputs();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureRunner();
            if (IsMobileEnvironment())
            {
                SetLastDevice(InputDeviceKind.Touch);
            }
        }

        public static void EnsureRunner()
        {
            if (_runner != null)
            {
                return;
            }

            GameObject go = new GameObject("GameInputRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            _runner = go.AddComponent<GameInputRunner>();
        }

        public static int GetTouchControlsMode()
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(TouchControlsModePrefKey, 0), 0, 2);
        }

        public static void SetTouchControlsMode(int mode)
        {
            int clamped = Mathf.Clamp(mode, 0, 2);
            PlayerPrefs.SetInt(TouchControlsModePrefKey, clamped);
            PlayerPrefs.Save();
            if (clamped == 2)
            {
                ClearTouchInputs();
            }

            OnTouchModeChanged?.Invoke(clamped);
        }

        public static int CycleTouchControlsMode()
        {
            int next = (GetTouchControlsMode() + 1) % 3;
            SetTouchControlsMode(next);
            return next;
        }

        public static string GetTouchModeLabel(int mode)
        {
            switch (Mathf.Clamp(mode, 0, 2))
            {
                case 1:
                    return "TOUCH UI: ON";
                case 2:
                    return "TOUCH UI: OFF";
                default:
                    return "TOUCH UI: AUTO";
            }
        }

        public static bool IsMobileEnvironment()
        {
            if (Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld)
            {
                return true;
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                return IsMobileWebGLBrowser() != 0;
            }
            catch
            {
                return false;
            }
#else
            return false;
#endif
        }

        public static float MoveX
        {
            get
            {
                EnsureRunner();
                float touchMoveX = (_touchMoveRightHeld ? 1f : 0f) - (_touchMoveLeftHeld ? 1f : 0f);
                if (Mathf.Abs(touchMoveX) > 0.01f)
                {
                    return touchMoveX;
                }

                float total = 0f;

                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    float left = (kb.aKey.isPressed || kb.leftArrowKey.isPressed) ? 1f : 0f;
                    float right = (kb.dKey.isPressed || kb.rightArrowKey.isPressed) ? 1f : 0f;
                    total += (right - left);
                }

                Gamepad gp = Gamepad.current;
                if (gp != null)
                {
                    float sx = gp.leftStick.x.ReadValue();
                    if (Mathf.Abs(sx) >= StickDeadzone)
                    {
                        total += Mathf.Clamp(sx, -1f, 1f);
                    }

                    float dx = (gp.dpad.right.isPressed ? 1f : 0f) - (gp.dpad.left.isPressed ? 1f : 0f);
                    total += dx;
                }

                return Mathf.Clamp(total, -1f, 1f);
            }
        }

        public static float VerticalY
        {
            get
            {
                EnsureRunner();
                float total = 0f;

                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    float up = (kb.wKey.isPressed || kb.upArrowKey.isPressed) ? 1f : 0f;
                    float down = (kb.sKey.isPressed || kb.downArrowKey.isPressed) ? 1f : 0f;
                    total += (up - down);
                }

                Gamepad gp = Gamepad.current;
                if (gp != null)
                {
                    float sy = gp.leftStick.y.ReadValue();
                    if (Mathf.Abs(sy) >= StickDeadzone)
                    {
                        total += Mathf.Clamp(sy, -1f, 1f);
                    }

                    float dy = (gp.dpad.up.isPressed ? 1f : 0f) - (gp.dpad.down.isPressed ? 1f : 0f);
                    total += dy;
                }

                return Mathf.Clamp(total, -1f, 1f);
            }
        }

        public static bool JumpPressed
        {
            get
            {
                EnsureRunner();
                if (_touchJumpPressLatchTimer > 0f || _touchJumpPressLatchFrames > 0)
                {
                    return true;
                }

                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && gp.buttonSouth.wasPressedThisFrame;
            }
        }

        public static bool JumpHeld
        {
            get
            {
                EnsureRunner();
                if (_touchJumpHeld)
                {
                    return true;
                }

                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.isPressed || kb.wKey.isPressed || kb.upArrowKey.isPressed))
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && gp.buttonSouth.isPressed;
            }
        }

        public static bool PogoPressed
        {
            get
            {
                EnsureRunner();
                if (_touchPogoPressLatchTimer > 0f || _touchPogoPressLatchFrames > 0)
                {
                    return true;
                }

                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    bool downHeld = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                    bool attackPressed = kb.jKey.wasPressedThisFrame
                        || kb.kKey.wasPressedThisFrame
                        || kb.zKey.wasPressedThisFrame
                        || kb.xKey.wasPressedThisFrame
                        || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

                    if (downHeld && attackPressed)
                    {
                        return true;
                    }
                }

                Gamepad gp = Gamepad.current;
                if (gp != null)
                {
                    bool gpDown = gp.leftStick.y.ReadValue() < PogoDownThreshold || gp.dpad.down.isPressed;
                    bool gpStrike = gp.buttonWest.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame;
                    if (gpDown && gpStrike)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public static bool PogoHeld
        {
            get
            {
                EnsureRunner();
                if (_touchPogoHeld)
                {
                    return true;
                }

                Keyboard kb = Keyboard.current;
                if (kb != null)
                {
                    bool downHeld = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                    bool attackHeld = kb.jKey.isPressed
                        || kb.kKey.isPressed
                        || kb.zKey.isPressed
                        || kb.xKey.isPressed
                        || (Mouse.current != null && Mouse.current.leftButton.isPressed);
                    if (downHeld && attackHeld)
                    {
                        return true;
                    }
                }

                Gamepad gp = Gamepad.current;
                if (gp != null)
                {
                    bool gpDown = gp.leftStick.y.ReadValue() < PogoDownThreshold || gp.dpad.down.isPressed;
                    bool gpStrike = gp.buttonWest.isPressed || gp.buttonEast.isPressed;
                    if (gpDown && gpStrike)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public static bool RestartPressed
        {
            get
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.rKey.wasPressedThisFrame)
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && gp.selectButton.wasPressedThisFrame;
            }
        }

        public static bool PausePressed
        {
            get
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && gp.startButton.wasPressedThisFrame;
            }
        }

        public static bool CancelPressed
        {
            get
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && gp.buttonEast.wasPressedThisFrame;
            }
        }

        public static bool AdvancePressed
        {
            get
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && (gp.buttonSouth.wasPressedThisFrame || gp.dpad.right.wasPressedThisFrame);
            }
        }

        public static bool CutsceneSkipPressed
        {
            get
            {
                Keyboard kb = Keyboard.current;
                if (kb != null && kb.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }

                Gamepad gp = Gamepad.current;
                return gp != null && (gp.startButton.wasPressedThisFrame || gp.buttonEast.wasPressedThisFrame);
            }
        }

        public static void SetTouchMoveLeftHeld(bool held)
        {
            _touchMoveLeftHeld = held;
            if (held)
            {
                SetLastDevice(InputDeviceKind.Touch);
            }
        }

        public static void SetTouchMoveRightHeld(bool held)
        {
            _touchMoveRightHeld = held;
            if (held)
            {
                SetLastDevice(InputDeviceKind.Touch);
            }
        }

        public static void SetTouchMoveX(float value)
        {
            _touchMoveLeftHeld = value < -0.01f;
            _touchMoveRightHeld = value > 0.01f;
            if (_touchMoveLeftHeld || _touchMoveRightHeld)
            {
                SetLastDevice(InputDeviceKind.Touch);
            }
        }

        public static void SetTouchJumpHeld(bool held)
        {
            _touchJumpHeld = held;
            if (held)
            {
                SetLastDevice(InputDeviceKind.Touch);
            }
        }

        public static void TriggerTouchJumpPress()
        {
            _touchJumpPressLatchTimer = TouchPressLatchSeconds;
            _touchJumpPressLatchFrames = TouchPressLatchMinFrames;
            _touchJumpHeld = true;
            SetLastDevice(InputDeviceKind.Touch);
        }

        public static void ConsumeTouchJumpPress()
        {
            _touchJumpPressLatchTimer = 0f;
            _touchJumpPressLatchFrames = 0;
        }

        public static void SetTouchPogoHeld(bool held)
        {
            _touchPogoHeld = held;
            if (held)
            {
                SetLastDevice(InputDeviceKind.Touch);
            }
        }

        public static void TriggerTouchPogoPress()
        {
            _touchPogoPressLatchTimer = TouchPressLatchSeconds;
            _touchPogoPressLatchFrames = TouchPressLatchMinFrames;
            _touchPogoHeld = true;
            SetLastDevice(InputDeviceKind.Touch);
        }

        public static void ConsumeTouchPogoPress()
        {
            _touchPogoPressLatchTimer = 0f;
            _touchPogoPressLatchFrames = 0;
        }

        public static void ClearTouchInputs()
        {
            _touchMoveLeftHeld = false;
            _touchMoveRightHeld = false;
            _touchJumpHeld = false;
            _touchJumpPressLatchTimer = 0f;
            _touchJumpPressLatchFrames = 0;
            _touchPogoHeld = false;
            _touchPogoPressLatchTimer = 0f;
            _touchPogoPressLatchFrames = 0;
        }

        internal static void TickTouchLatches(float dt)
        {
            if (_touchJumpPressLatchTimer > 0f)
            {
                _touchJumpPressLatchTimer = Mathf.Max(0f, _touchJumpPressLatchTimer - dt);
            }

            if (_touchJumpPressLatchFrames > 0)
            {
                _touchJumpPressLatchFrames--;
            }

            if (_touchPogoPressLatchTimer > 0f)
            {
                _touchPogoPressLatchTimer = Mathf.Max(0f, _touchPogoPressLatchTimer - dt);
            }

            if (_touchPogoPressLatchFrames > 0)
            {
                _touchPogoPressLatchFrames--;
            }
        }

        public static void SelectUIObject(GameObject target)
        {
            if (target == null || !target.activeInHierarchy)
            {
                return;
            }

            EventSystem es = EventSystem.current;
            if (es == null)
            {
                return;
            }

            es.SetSelectedGameObject(null);
            es.SetSelectedGameObject(target);
        }

        internal static void SetLastDevice(InputDeviceKind kind)
        {
            if (LastDevice == kind)
            {
                return;
            }

            LastDevice = kind;
            if (kind != InputDeviceKind.Touch && GetTouchControlsMode() != 1 && !HasActiveTouchInput)
            {
                ClearTouchInputs();
            }

            OnLastDeviceChanged?.Invoke(kind);
        }

        internal static void PollActiveDevice()
        {
            if (HasActiveTouchInput)
            {
                SetLastDevice(InputDeviceKind.Touch);
                return;
            }

            Touchscreen ts = Touchscreen.current;
            if (ts != null)
            {
                bool anyTouch = ts.primaryTouch.press.isPressed;
                if (!anyTouch)
                {
                    var touches = ts.touches;
                    for (int i = 0; i < touches.Count; i++)
                    {
                        if (touches[i].press.isPressed)
                        {
                            anyTouch = true;
                            break;
                        }
                    }
                }

                if (anyTouch)
                {
                    SetLastDevice(InputDeviceKind.Touch);
                    return;
                }
            }

            Gamepad gp = Gamepad.current;
            if (gp != null)
            {
                bool gpActive = gp.leftStick.ReadValue().sqrMagnitude > (StickDeadzone * StickDeadzone)
                    || gp.dpad.ReadValue().sqrMagnitude > 0.1f
                    || gp.buttonSouth.wasPressedThisFrame
                    || gp.buttonEast.wasPressedThisFrame
                    || gp.buttonWest.wasPressedThisFrame
                    || gp.buttonNorth.wasPressedThisFrame
                    || gp.startButton.wasPressedThisFrame
                    || gp.selectButton.wasPressedThisFrame;
                if (gpActive)
                {
                    SetLastDevice(InputDeviceKind.Gamepad);
                    return;
                }
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
            {
                SetLastDevice(InputDeviceKind.KeyboardMouse);
            }
        }
    }

    internal sealed class GameInputRunner : MonoBehaviour
    {
        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Update()
        {
            GameInput.PollActiveDevice();
        }

        private void LateUpdate()
        {
            GameInput.TickTouchLatches(Time.unscaledDeltaTime);
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameInput.ClearTouchInputs();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (!hasFocus)
            {
                GameInput.ClearTouchInputs();
            }
#endif
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                GameInput.ClearTouchInputs();
            }
        }
    }
}
