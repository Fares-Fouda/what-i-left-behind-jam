using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Handles ESC-triggered in-level Pause Menu toggling, Time.timeScale freezing,
    /// Music/SFX volume sliders, and Resume/Restart/Main Menu actions across all levels.
    /// </summary>
    public class PauseMenuController : MonoBehaviour
    {
        private const string MusicVolumePrefKey = "MusicVolume";
        private const string SfxVolumePrefKey = "SFXVolume";

        [Header("Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject winScreenPanel;

        [Header("Audio Sliders")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeValueText;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxVolumeValueText;

        [Header("Actions")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private Button touchModeButton;
        [SerializeField] private TMP_Text touchModeButtonText;

        [Header("Scene References")]
        [SerializeField] private LevelReset levelReset;

        public bool IsPaused { get; private set; }

        private PlayerController2D _player;

        private void Awake()
        {
            if (levelReset == null)
            {
                levelReset = FindAnyObjectByType<LevelReset>();
            }
        }

        private void OnEnable()
        {
            GameInput.OnTouchModeChanged += HandleTouchModeChanged;
        }

        private void OnDisable()
        {
            GameInput.OnTouchModeChanged -= HandleTouchModeChanged;
        }

        private void Start()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            _player = FindAnyObjectByType<PlayerController2D>();

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            RefreshSlidersFromPrefs();
            RefreshTouchModeLabel(GameInput.GetTouchControlsMode());

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.minValue = 0f;
                musicVolumeSlider.maxValue = 1f;
                musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
                musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
                sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
                sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

                if (sfxVolumeSlider.GetComponent<SfxSliderPreview>() == null)
                {
                    sfxVolumeSlider.gameObject.AddComponent<SfxSliderPreview>();
                }
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(ResumeGame);
                resumeButton.onClick.AddListener(ResumeGame);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(RestartLevel);
                restartButton.onClick.AddListener(RestartLevel);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
                mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            }

            if (touchModeButton != null)
            {
                touchModeButton.onClick.RemoveListener(OnTouchModeClicked);
                touchModeButton.onClick.AddListener(OnTouchModeClicked);
            }
        }

        private void Update()
        {
            if (winScreenPanel != null && winScreenPanel.activeInHierarchy)
            {
                return;
            }

            if (_player == null)
            {
                _player = FindAnyObjectByType<PlayerController2D>();
            }

            if (_player != null && _player.isDead)
            {
                return;
            }

            if (IsPaused)
            {
                if (GameInput.PausePressed || GameInput.CancelPressed)
                {
                    ResumeGame();
                }
            }
            else if (GameInput.PausePressed)
            {
                PauseGame();
            }
        }

        private void OnDestroy()
        {
            if (IsPaused)
            {
                Time.timeScale = 1f;
                IsPaused = false;
            }
        }

        public void PauseGame()
        {
            GameInput.ClearTouchInputs();
            RefreshSlidersFromPrefs();
            RefreshTouchModeLabel(GameInput.GetTouchControlsMode());
            IsPaused = true;
            Time.timeScale = 0f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(true);
            }

            if (resumeButton != null)
            {
                GameInput.SelectUIObject(resumeButton.gameObject);
            }
        }

        public void ResumeGame()
        {
            IsPaused = false;
            Time.timeScale = 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
        }

        public void RestartLevel()
        {
            GameInput.ClearTouchInputs();
            IsPaused = false;
            Time.timeScale = 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            if (levelReset == null)
            {
                levelReset = FindAnyObjectByType<LevelReset>();
            }

            if (levelReset != null)
            {
                levelReset.ReloadCurrentScene();
                return;
            }

            GameSessionStats.RecordRestart();
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(active.name);
            }
        }

        public void ReturnToMainMenu()
        {
            GameInput.ClearTouchInputs();
            IsPaused = false;
            Time.timeScale = 1f;

            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }

            GameSessionStats.StopTimer();
            SceneManager.LoadScene("MainMenu");
        }

        private void OnTouchModeClicked()
        {
            int nextMode = GameInput.CycleTouchControlsMode();
            RefreshTouchModeLabel(nextMode);
        }

        private void HandleTouchModeChanged(int mode)
        {
            RefreshTouchModeLabel(mode);
        }

        private void RefreshTouchModeLabel(int mode)
        {
            if (touchModeButtonText != null)
            {
                touchModeButtonText.text = GameInput.GetTouchModeLabel(mode);
            }
        }

        private void RefreshSlidersFromPrefs()
        {
            float savedMusic = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 1f));
            float savedSfx = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 1f));

            if (musicVolumeSlider != null)
            {
                musicVolumeSlider.SetValueWithoutNotify(savedMusic);
            }

            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.SetValueWithoutNotify(savedSfx);
            }

            UpdatePercentLabel(musicVolumeValueText, savedMusic);
            UpdatePercentLabel(sfxVolumeValueText, savedSfx);
        }

        private void OnMusicVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            AudioManager am = AudioManager.EnsureInstance();
            if (am != null)
            {
                am.SetMusicVolume(clamped);
            }
            else
            {
                PlayerPrefs.SetFloat(MusicVolumePrefKey, clamped);
                PlayerPrefs.Save();
            }

            UpdatePercentLabel(musicVolumeValueText, clamped);
        }

        private void OnSfxVolumeChanged(float value)
        {
            float clamped = Mathf.Clamp01(value);
            AudioManager am = AudioManager.EnsureInstance();
            if (am != null)
            {
                am.SetSFXVolume(clamped);
            }
            else
            {
                PlayerPrefs.SetFloat(SfxVolumePrefKey, clamped);
                PlayerPrefs.Save();
            }

            UpdatePercentLabel(sfxVolumeValueText, clamped);
        }

        private static void UpdatePercentLabel(TMP_Text label, float value)
        {
            if (label != null)
            {
                label.text = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f) + "%";
            }
        }
    }
}
