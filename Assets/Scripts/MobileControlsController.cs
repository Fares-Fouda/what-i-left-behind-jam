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
}
