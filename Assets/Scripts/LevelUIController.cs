using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Drives the top-center level timer HUD and the post-clear Star Rating Win Screen.
    /// </summary>
    public class LevelUIController : MonoBehaviour
    {
        [Header("HUD")]
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text restartsText;
        [SerializeField] private TMP_Text flamesHudText;
        [SerializeField] private Button hudRestartButton;
        [SerializeField] private Button hudMenuButton;

        [Header("Win Screen")]
        [SerializeField] private GameObject winScreenPanel;
        [SerializeField] private TMP_Text winLevelNameText;
        [SerializeField] private Image[] starImages;
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private TMP_Text winTimeText;
        [SerializeField] private TMP_Text winBestTimeText;
        [SerializeField] private TMP_Text winRestartsText;
        [SerializeField] private TMP_Text winFlamesText;
        [SerializeField] private TMP_Text winGoalText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button levelSelectButton;

        [Header("Scene References")]
        [SerializeField] private LevelReset levelReset;

        private void Awake()
        {
            if (levelReset == null)
            {
                levelReset = FindAnyObjectByType<LevelReset>();
            }
        }

        private void Start()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            GameSessionStats.EnsureLevelStarted(activeScene.buildIndex);

            SoulFlame[] sceneFlames = FindObjectsByType<SoulFlame>();
            GameSessionStats.ResetFlamesForLevel(sceneFlames.Length);

            if (winScreenPanel != null)
            {
                winScreenPanel.SetActive(false);
            }

            if (hudRestartButton != null)
            {
                hudRestartButton.onClick.RemoveAllListeners();
                hudRestartButton.onClick.AddListener(OnRestartClicked);
            }

            if (hudMenuButton != null)
            {
                hudMenuButton.onClick.RemoveAllListeners();
                hudMenuButton.onClick.AddListener(OnMenuClicked);
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.onClick.RemoveAllListeners();
                nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            }

            if (replayButton != null)
            {
                replayButton.onClick.RemoveAllListeners();
                replayButton.onClick.AddListener(OnReplayClicked);
            }

            if (levelSelectButton != null)
            {
                levelSelectButton.onClick.RemoveAllListeners();
                levelSelectButton.onClick.AddListener(OnLevelSelectClicked);
            }

            UpdateHudLabels();
        }

        private void Update()
        {
            GameSessionStats.Tick(Time.deltaTime);
            UpdateHudLabels();
        }

        public void ShowWinScreen(string displayName, int stars, float elapsedTime, float bestTime, int restarts, bool hasNextLevel, string threeStarGoalText = "", int collectedFlames = 0, int totalFlames = 0)
        {
            GameInput.ClearTouchInputs();
            if (winScreenPanel != null)
            {
                winScreenPanel.SetActive(true);
            }

            GameObject defaultSelect = (hasNextLevel && nextLevelButton != null)
                ? nextLevelButton.gameObject
                : (replayButton != null ? replayButton.gameObject : null);
            GameInput.SelectUIObject(defaultSelect);

            if (winLevelNameText != null)
            {
                winLevelNameText.text = displayName;
            }

            if (starImages != null)
            {
                for (int i = 0; i < starImages.Length; i++)
                {
                    if (starImages[i] == null)
                    {
                        continue;
                    }

                    bool earned = i < stars;
                    starImages[i].sprite = earned ? starFilledSprite : starEmptySprite;
                    starImages[i].color = Color.white;
                }
            }

            if (winTimeText != null)
            {
                winTimeText.text = "Time: " + GameSessionStats.FormatTime(elapsedTime);
            }

            if (winBestTimeText != null)
            {
                winBestTimeText.text = bestTime >= 0f
                    ? "Best: " + GameSessionStats.FormatTime(bestTime)
                    : "Best: --:--";
            }

            if (winRestartsText != null)
            {
                winRestartsText.text = "Restarts: " + restarts;
            }

            if (winFlamesText != null)
            {
                winFlamesText.text = $"Soul Flames: {collectedFlames} / {totalFlames}";
            }

            if (winGoalText != null)
            {
                winGoalText.text = threeStarGoalText ?? string.Empty;
                winGoalText.gameObject.SetActive(!string.IsNullOrEmpty(threeStarGoalText));
            }

            if (nextLevelButton != null)
            {
                nextLevelButton.gameObject.SetActive(hasNextLevel);
            }
        }

        private void UpdateHudLabels()
        {
            if (timerText != null)
            {
                timerText.text = GameSessionStats.FormatTime(GameSessionStats.ElapsedTime);
            }

            if (restartsText != null)
            {
                restartsText.text = "Restarts: " + GameSessionStats.RestartCount;
            }

            if (flamesHudText != null)
            {
                flamesHudText.text = $"{GameSessionStats.CollectedFlames} / {GameSessionStats.TotalFlames}";
            }
        }

        private void OnRestartClicked()
        {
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

        private void OnMenuClicked()
        {
            GameSessionStats.StopTimer();
            SceneManager.LoadScene("MainMenu");
        }

        private void OnNextLevelClicked()
        {
            Scene active = SceneManager.GetActiveScene();
            int nextIndex = active.buildIndex + 1;
            if (active.buildIndex >= 0 && nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                GameSessionStats.BeginFreshRun(nextIndex);
                SceneManager.LoadScene(nextIndex);
            }
            else
            {
                GameSessionStats.StopTimer();
                SceneManager.LoadScene("LevelSelect");
            }
        }

        private void OnReplayClicked()
        {
            Scene active = SceneManager.GetActiveScene();
            GameSessionStats.BeginFreshRun(active.buildIndex);
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(active.name);
            }
        }

        private void OnLevelSelectClicked()
        {
            GameSessionStats.StopTimer();
            SceneManager.LoadScene("LevelSelect");
        }
    }
}
