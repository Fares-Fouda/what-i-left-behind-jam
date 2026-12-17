using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Manages visibility of the on-screen touch controls overlay across desktop, mobile, and WebGL,
    /// hiding the Pogo button outside Levels 5-6 and pausing cleanly.
    /// </summary>
    public class MobileControlsController : MonoBehaviour
    {
        [Header("Debug / Preview")]
        public bool forceShowInEditor = false;

        [Header("UI References")]
        [SerializeField] private GameObject mobileControlsRoot;
        [SerializeField] private GameObject pogoButtonObject;
        [SerializeField] private Button mobilePauseButton;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winScreenPanel;
        [SerializeField] private PauseMenuController pauseMenuController;

        private PlayerController2D _player;

        private void Awake()
        {
            if (pauseMenuController == null)
            {
                pauseMenuController = GetComponent<PauseMenuController>();
                if (pauseMenuController == null)
                {
                    pauseMenuController = FindAnyObjectByType<PauseMenuController>();
                }
            }
        }

        private void OnEnable()
        {
            GameInput.OnLastDeviceChanged += HandleDeviceChanged;
            GameInput.OnTouchModeChanged += HandleModeChanged;
        }

        private void OnDisable()
        {
            GameInput.OnLastDeviceChanged -= HandleDeviceChanged;
            GameInput.OnTouchModeChanged -= HandleModeChanged;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<PlayerController2D>();

            if (mobilePauseButton != null)
            {
                mobilePauseButton.onClick.RemoveListener(OnMobilePauseClicked);
                mobilePauseButton.onClick.AddListener(OnMobilePauseClicked);
            }

            RefreshVisibility();
        }

        private void Update()
        {
            RefreshVisibility();
        }

        private void HandleDeviceChanged(InputDeviceKind kind)
        {
            RefreshVisibility();
        }

        private void HandleModeChanged(int mode)
        {
            RefreshVisibility();
        }

        private void OnMobilePauseClicked()
        {
            if (pauseMenuController != null)
            {
                if (pauseMenuController.IsPaused)
                {
                    pauseMenuController.ResumeGame();
                }
                else
                {
                    pauseMenuController.PauseGame();
                }
            }
        }

        public void RefreshVisibility()
        {
            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController2D>();
            }

            bool overlayBlocked = (pausePanel != null && pausePanel.activeInHierarchy)
                || (winScreenPanel != null && winScreenPanel.activeInHierarchy)
                || (_player != null && _player.isDead);

            bool shouldShow = !overlayBlocked && ShouldShowForMode();

            if (mobileControlsRoot != null && mobileControlsRoot.activeSelf != shouldShow)
            {
                mobileControlsRoot.SetActive(shouldShow);
                if (!shouldShow)
                {
                    GameInput.ClearTouchInputs();
                }
            }

            if (pogoButtonObject != null)
            {
                bool showPogo = shouldShow && _player != null && _player.pogoUnlocked;
                if (pogoButtonObject.activeSelf != showPogo)
                {
                    pogoButtonObject.SetActive(showPogo);
                }
            }
        }

        private bool ShouldShowForMode()
        {
            int mode = GameInput.GetTouchControlsMode();
            if (mode == 1)
            {
                return true;
            }

            if (mode == 2)
            {
                return false;
            }

#if UNITY_EDITOR
            if (forceShowInEditor)
            {
                return GameInput.LastDevice != InputDeviceKind.Gamepad;
            }
#endif

            if (!GameInput.IsMobileEnvironment())
            {
                return false;
            }

            // In Auto mode on mobile/tablet, hide touch UI if user switched to a physical controller or keyboard.
            return GameInput.LastDevice == InputDeviceKind.Touch;
        }
    }

    /// <summary>
    /// Bottom-left left/right virtual movement pad supporting multi-touch and smooth thumb sliding between directions.
    /// </summary>
    public class TouchMovePad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Graphic leftVisual;
        [SerializeField] private Graphic rightVisual;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color pressedColor = new Color(0.75f, 0.96f, 1f, 1f);

        private RectTransform _rt;
        private int _activePointerId = int.MinValue;
        private float _currentDir;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            UpdateVisuals(0f);
        }

        private void OnDisable()
        {
            ResetPad();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointerId = eventData.pointerId;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetPad();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            ResetPad();
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (_rt == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, eventData.pressEventCamera, out Vector2 localPoint))
            {
                float deadZone = _rt.rect.width * 0.04f;
                float dir = 0f;
                if (localPoint.x < -deadZone)
                {
                    dir = -1f;
                }
                else if (localPoint.x > deadZone)
                {
                    dir = 1f;
                }

                _currentDir = dir;
                GameInput.SetTouchMoveX(dir);
                UpdateVisuals(dir);
            }
        }

        private void ResetPad()
        {
            _activePointerId = int.MinValue;
            _currentDir = 0f;
            GameInput.SetTouchMoveX(0f);
            UpdateVisuals(0f);
        }

        private void UpdateVisuals(float dir)
        {
            if (leftVisual != null)
            {
                leftVisual.color = dir < -0.5f ? pressedColor : idleColor;
            }

            if (rightVisual != null)
            {
                rightVisual.color = dir > 0.5f ? pressedColor : idleColor;
            }
        }
    }

    public enum TouchButtonAction
    {
        Jump = 0,
        Pogo = 1
    }

    /// <summary>
    /// Multi-touch safe virtual button for Jump (hold variable jump) or Pogo (instant downward slash).
    /// </summary>
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private TouchButtonAction action = TouchButtonAction.Jump;
        [SerializeField] private Graphic targetGraphic;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color pressedColor = new Color(0.75f, 0.96f, 1f, 1f);

        private int _activePointerId = int.MinValue;

        public void Configure(TouchButtonAction btnAction, Graphic visual)
        {
            action = btnAction;
            targetGraphic = visual;
            SetVisual(false);
        }

        private void Awake()
        {
            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Graphic>();
            }
            SetVisual(false);
        }

        private void OnDisable()
        {
            Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointerId = eventData.pointerId;
            SetVisual(true);

            if (action == TouchButtonAction.Jump)
            {
                GameInput.TriggerTouchJumpPress();
            }
            else
            {
                GameInput.TriggerTouchPogoPress();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            Release();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (eventData.pointerId != _activePointerId)
            {
                return;
            }

            Release();
        }

        private void Release()
        {
            _activePointerId = int.MinValue;
            SetVisual(false);

            if (action == TouchButtonAction.Jump)
            {
                GameInput.SetTouchJumpHeld(false);
            }
            else
            {
                GameInput.SetTouchPogoHeld(false);
            }
        }

        private void SetVisual(bool pressed)
        {
            if (targetGraphic != null)
            {
                targetGraphic.color = pressed ? pressedColor : idleColor;
            }
        }
    }
}
