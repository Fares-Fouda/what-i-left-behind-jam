using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind
{
    /// <summary>
    /// Opens when its required switches are satisfied and opens the Win Screen
    /// with calculated star ratings when the Player enters.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExitDoor : MonoBehaviour
    {
        [Header("Activation")]
        [SerializeField] private Activatable[] requiredSwitches;
        [SerializeField] private bool requireAll = true;
        [SerializeField] private bool stayOpenOnceUnlocked = true;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private Color closedColor = new Color(0.50f, 0.46f, 0.62f, 1f);
        [SerializeField] private Color openColor = Color.white;

        public bool IsOpen { get; private set; }

        private bool _hasTriggeredExit;
        private bool isPermanentlyUnlocked = false;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Awake()
        {
            if (doorRenderer == null)
            {
                doorRenderer = GetComponent<SpriteRenderer>();
                if (doorRenderer == null)
                {
                    doorRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            RefreshDoorState(forceVisualUpdate: true);
        }

        private void Update()
        {
            RefreshDoorState(forceVisualUpdate: false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCompleteLevel(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryCompleteLevel(other);
        }

        private void RefreshDoorState(bool forceVisualUpdate)
        {
            bool shouldBeOpen;
            if (requiredSwitches == null || requiredSwitches.Length == 0)
            {
                shouldBeOpen = true;
            }
            else if (stayOpenOnceUnlocked && isPermanentlyUnlocked)
            {
                shouldBeOpen = true;
            }
            else
            {
                shouldBeOpen = Activatable.AreRequirementsMet(requiredSwitches, requireAll);
                if (shouldBeOpen && stayOpenOnceUnlocked)
                {
                    isPermanentlyUnlocked = true;
                }
            }

            if (!forceVisualUpdate && shouldBeOpen == IsOpen)
            {
                return;
            }

            bool wasOpen = IsOpen;
            IsOpen = shouldBeOpen;
            if (!forceVisualUpdate && !wasOpen && IsOpen)
            {
                AudioManager.PlaySwitch();
            }

            if (doorRenderer != null)
            {
                doorRenderer.color = IsOpen ? openColor : closedColor;
            }
        }

        private void TryCompleteLevel(Collider2D other)
        {
            if (_hasTriggeredExit || !IsOpen || !other.CompareTag("Player"))
            {
                return;
            }

            _hasTriggeredExit = true;
            GameSessionStats.StopTimer();

            PlayerController2D playerController = other.GetComponent<PlayerController2D>();
            if (playerController != null)
            {
                playerController.SetControlsEnabled(false);
            }

            GhostTrail ghostTrail = other.GetComponent<GhostTrail>();
            if (ghostTrail != null)
            {
                ghostTrail.enabled = false;
            }

            LevelReset levelReset = FindAnyObjectByType<LevelReset>();
            if (levelReset != null)
            {
                levelReset.SetInputLocked(true);
            }

            Scene activeScene = SceneManager.GetActiveScene();
            bool hasNextLevel = activeScene.buildIndex >= 0
                && activeScene.buildIndex + 1 < SceneManager.sceneCountInBuildSettings;

            StarRatingRules rules = FindAnyObjectByType<StarRatingRules>();
            LevelUIController levelUI = FindAnyObjectByType<LevelUIController>();

            float elapsed = GameSessionStats.ElapsedTime;
            int restarts = GameSessionStats.RestartCount;
            int collectedFlames = GameSessionStats.CollectedFlames;
            int totalFlames = GameSessionStats.TotalFlames;
            string levelName = rules != null ? rules.LevelDisplayName : activeScene.name;
            int stars = rules != null ? rules.CalculateStars(elapsed, restarts, collectedFlames, totalFlames) : 3;
            float bestTime = rules != null ? rules.SaveBestResult(elapsed, stars, collectedFlames) : elapsed;
            string goalText = rules != null ? rules.GetThreeStarGoalText() : string.Empty;

            if (levelUI != null)
            {
                levelUI.ShowWinScreen(levelName, stars, elapsed, bestTime, restarts, hasNextLevel, goalText, collectedFlames, totalFlames);
                return;
            }

            if (hasNextLevel)
            {
                int nextIndex = activeScene.buildIndex + 1;
                GameSessionStats.BeginFreshRun(nextIndex);
                SceneManager.LoadScene(nextIndex);
            }
            else if (activeScene.buildIndex >= 0)
            {
                SceneManager.LoadScene(activeScene.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(activeScene.name);
            }
        }
    }
}
