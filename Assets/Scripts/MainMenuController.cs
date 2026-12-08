using TMPro;
using UnityEngine;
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
        private static readonly string[] KnownLevelIds = { "Level1", "Level2", "Level3", "Level4" };

        [Header("Menu Buttons")]
        [SerializeField] private Button playButton;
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
        [SerializeField] private Button resetStarsButton;
        [SerializeField] private TMP_Text resetFeedbackText;

        private void Start()
        {
            float savedVolume = PlayerPrefs.GetFloat(VolumePrefKey, 1f);
            AudioListener.volume = savedVolume;

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(savedVolume);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            }

            UpdateVolumeLabel(savedVolume);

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
                playButton.onClick.AddListener(OnPlayClicked);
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
        }

        public void OnPlayClicked()
        {
            SceneManager.LoadScene("LevelSelect");
        }

        public void OpenHowToPlay()
        {
            if (settingsPopup != null)
            {
                settingsPopup.SetActive(false);
            }

            if (howToPlayPopup != null)
            {
                howToPlayPopup.SetActive(!howToPlayPopup.activeSelf);
            }
        }

        public void OpenSettings()
        {
            if (howToPlayPopup != null)
            {
                howToPlayPopup.SetActive(false);
            }

            if (resetFeedbackText != null)
            {
                resetFeedbackText.text = string.Empty;
            }

            if (settingsPopup != null)
            {
                settingsPopup.SetActive(!settingsPopup.activeSelf);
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
        }

        private void OnVolumeChanged(float value)
        {
            AudioListener.volume = value;
            PlayerPrefs.SetFloat(VolumePrefKey, value);
            PlayerPrefs.Save();
            UpdateVolumeLabel(value);
        }

        private void UpdateVolumeLabel(float value)
        {
            if (volumeValueText != null)
            {
                volumeValueText.text = Mathf.RoundToInt(value * 100f) + "%";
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
}
