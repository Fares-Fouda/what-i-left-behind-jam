using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Handles Main Menu navigation and How-To-Play / Settings popups.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private const string VolumePrefKey = "MasterVolume";
        private const string MusicVolumePrefKey = "MusicVolume";
        private const string SfxVolumePrefKey = "SFXVolume";
        private static readonly string[] KnownLevelIds = { "Level1", "Level2", "Level3", "Level4", "Level5", "Level6" };

        [Header("Menu Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button storyButton;
        [SerializeField] private Button howToPlayButton;
        [SerializeField] private Button settingsButton;

        [Header("How To Play Popup")]
        [SerializeField] private GameObject howToPlayPopup;
        [SerializeField] private Button howToPlayCloseButton;

        [Header("Settings Popup")]
        [SerializeField] private GameObject settingsPopup;
        [SerializeField] private Button settingsCloseButton;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text volumeValueText;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeValueText;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text sfxVolumeValueText;
        [SerializeField] private Button resetStarsButton;
        [SerializeField] private TMP_Text resetFeedbackText;
        [SerializeField] private Button touchModeButton;
        [SerializeField] private TMP_Text touchModeButtonText;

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
            AudioManager.EnsureInstance();
            AudioListener.volume = 1f;
            RefreshTouchModeLabel(GameInput.GetTouchControlsMode());

            float savedMusic = PlayerPrefs.GetFloat(MusicVolumePrefKey, 1f);
            Slider activeMusicSlider = musicVolumeSlider != null ? musicVolumeSlider : volumeSlider;
            TMP_Text activeMusicText = musicVolumeValueText != null ? musicVolumeValueText : volumeValueText;
            if (activeMusicSlider != null)
            {
                activeMusicSlider.minValue = 0f;
                activeMusicSlider.maxValue = 1f;
                activeMusicSlider.SetValueWithoutNotify(savedMusic);
                activeMusicSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
                activeMusicSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            }

            UpdatePercentLabel(activeMusicText, savedMusic);

            float savedSfx = PlayerPrefs.GetFloat(SfxVolumePrefKey, 1f);
            if (sfxVolumeSlider != null)
            {
                sfxVolumeSlider.minValue = 0f;
                sfxVolumeSlider.maxValue = 1f;
                sfxVolumeSlider.SetValueWithoutNotify(savedSfx);
                sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
                sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);

                if (sfxVolumeSlider.GetComponent<SfxSliderPreview>() == null)
                {
                    sfxVolumeSlider.gameObject.AddComponent<SfxSliderPreview>();
                }
            }

            UpdatePercentLabel(sfxVolumeValueText, savedSfx);

            if (howToPlayPopup != null)
            {
                howToPlayPopup.SetActive(false);
            }

            if (settingsPopup != null)
            {
                settingsPopup.SetActive(false);
            }

            if (resetFeedbackText != null)
            {
                resetFeedbackText.text = string.Empty;
            }

            if (playButton != null)
            {
                playButton.onClick.RemoveAllListeners();
                playButton.onClick.AddListener(OnPlayClicked);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.RemoveAllListeners();
                levelSelectButton.onClick.AddListener(OnLevelSelectClicked);
            }

            if (storyButton != null)
            {
                storyButton.onClick.RemoveAllListeners();
                storyButton.onClick.AddListener(OnStoryClicked);
            }

            if (howToPlayButton != null)
            {
                howToPlayButton.onClick.AddListener(OpenHowToPlay);
            }

            if (howToPlayCloseButton != null)
            {
                howToPlayCloseButton.onClick.AddListener(ClosePopups);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.AddListener(OpenSettings);
            }

            if (settingsCloseButton != null)
            {
                settingsCloseButton.onClick.AddListener(ClosePopups);
            }

            if (resetStarsButton != null)
            {
                resetStarsButton.onClick.AddListener(OnResetStarsClicked);
            }

            if (touchModeButton != null)
            {
                touchModeButton.onClick.RemoveListener(OnTouchModeClicked);
                touchModeButton.onClick.AddListener(OnTouchModeClicked);
            }

            SelectDefaultButton();
        }

        private void Update()
        {
            if (!GameInput.CancelPressed)
            {
                return;
            }

            bool closedAny = (howToPlayPopup != null && howToPlayPopup.activeSelf)
                || (settingsPopup != null && settingsPopup.activeSelf);

            MainMenuModals modals = FindAnyObjectByType<MainMenuModals>();
            if (modals != null && (modals.IsDeveloperModalOpen || modals.IsCreditsModalOpen))
            {
                modals.CloseModals();
                closedAny = true;
            }

            if (closedAny)
            {
                ClosePopups();
            }
        }

        public void SelectDefaultButton()
        {
            if (playButton != null)
            {
                GameInput.SelectUIObject(playButton.gameObject);
            }
        }

        public void OnPlayClicked()
        {
            SceneManager.LoadScene("LevelSelect");
        }

        public void OnLevelSelectClicked()
        {
            SceneManager.LoadScene("LevelSelect");
        }

        public void OnStoryClicked()
        {
            SceneManager.LoadScene("IntroCutscene");
        }

        public void OpenHowToPlay()
        {
            MainMenuModals modals = FindAnyObjectByType<MainMenuModals>();
            if (modals != null)
            {
                modals.CloseModals();
            }

            if (settingsPopup != null)
            {
                settingsPopup.SetActive(false);
            }

            if (howToPlayPopup != null)
            {
                bool open = !howToPlayPopup.activeSelf;
                howToPlayPopup.SetActive(open);
                if (open && howToPlayCloseButton != null)
                {
                    GameInput.SelectUIObject(howToPlayCloseButton.gameObject);
                }
                else
                {
                    SelectDefaultButton();
                }
            }
        }

        public void OpenSettings()
        {
            MainMenuModals modals = FindAnyObjectByType<MainMenuModals>();
            if (modals != null)
            {
                modals.CloseModals();
            }

            if (howToPlayPopup != null)
            {
                howToPlayPopup.SetActive(false);
            }

            if (resetFeedbackText != null)
            {
                resetFeedbackText.text = string.Empty;
            }

            RefreshTouchModeLabel(GameInput.GetTouchControlsMode());

            if (settingsPopup != null)
            {
                bool open = !settingsPopup.activeSelf;
                settingsPopup.SetActive(open);
                if (open && settingsCloseButton != null)
                {
                    GameInput.SelectUIObject(settingsCloseButton.gameObject);
                }
                else
                {
                    SelectDefaultButton();
                }
            }
        }

        public void ClosePopups()
        {
            if (howToPlayPopup != null)
            {
                howToPlayPopup.SetActive(false);
            }

            if (settingsPopup != null)
            {
                settingsPopup.SetActive(false);
            }

            SelectDefaultButton();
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

            TMP_Text activeMusicText = musicVolumeValueText != null ? musicVolumeValueText : volumeValueText;
            UpdatePercentLabel(activeMusicText, clamped);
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

        private void OnResetStarsClicked()
        {
            StarRatingRules.ResetSavedProgress(KnownLevelIds);
            if (resetFeedbackText != null)
            {
                resetFeedbackText.text = "Saved stars cleared!";
            }
        }
    }

    internal sealed class SfxSliderPreview : MonoBehaviour, IPointerUpHandler
    {
        public void OnPointerUp(PointerEventData eventData)
        {
            AudioManager.PlaySwitch();
        }
    }
}
