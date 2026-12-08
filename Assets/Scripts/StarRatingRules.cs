using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Defines per-level star rating thresholds and persists best stars and times in PlayerPrefs.
    /// </summary>
    public class StarRatingRules : MonoBehaviour
    {
        [SerializeField] private string levelId = "Level1";
        [SerializeField] private string levelDisplayName = "Level 1: The First Echo";
        [SerializeField, Min(1f)] private float parTimeSeconds = 20f;
        [SerializeField, Min(0)] private int maxRestartsForBonus = 0;

        public string LevelId => levelId;
        public string LevelDisplayName => levelDisplayName;
        public float ParTimeSeconds => parTimeSeconds;
        public int MaxRestartsForBonus => maxRestartsForBonus;

        public int CalculateStars(float elapsedTime, int restartCount, int collectedFlames = 0, int totalFlames = 0)
        {
            bool metFlames = totalFlames <= 0 || collectedFlames >= totalFlames;
            bool metRestarts = restartCount <= maxRestartsForBonus;
            bool metTime = elapsedTime <= parTimeSeconds;

            int goalsMet = (metFlames ? 1 : 0) + (metRestarts ? 1 : 0) + (metTime ? 1 : 0);

            if (metFlames && metRestarts && metTime)
            {
                return 3;
            }

            if (goalsMet >= 2 || (totalFlames > 0 && metFlames))
            {
                return 2;
            }

            return 1;
        }

        public string GetThreeStarGoalText()
        {
            string restartLabel = maxRestartsForBonus == 1 ? "1 Restart" : maxRestartsForBonus + " Restarts";
            return $"3-Star Goal: All Flames \u2022 {restartLabel} \u2022 Under {GameSessionStats.FormatTime(parTimeSeconds)}";
        }

        public float SaveBestResult(float elapsedTime, int earnedStars, int collectedFlames = 0)
        {
            string starsKey = "Stars_" + levelId;
            string timeKey = "BestTime_" + levelId;
            string flamesKey = "BestFlames_" + levelId;

            int previousStars = PlayerPrefs.GetInt(starsKey, 0);
            if (earnedStars > previousStars)
            {
                PlayerPrefs.SetInt(starsKey, earnedStars);
            }

            int previousFlames = PlayerPrefs.GetInt(flamesKey, 0);
            if (collectedFlames > previousFlames)
            {
                PlayerPrefs.SetInt(flamesKey, collectedFlames);
            }

            float previousBest = PlayerPrefs.GetFloat(timeKey, -1f);
            float bestTime = (previousBest < 0f || elapsedTime < previousBest) ? elapsedTime : previousBest;
            PlayerPrefs.SetFloat(timeKey, bestTime);
            PlayerPrefs.Save();
            return bestTime;
        }

        public static int GetSavedStars(string id)
        {
            return PlayerPrefs.GetInt("Stars_" + id, 0);
        }

        public static float GetSavedBestTime(string id)
        {
            return PlayerPrefs.GetFloat("BestTime_" + id, -1f);
        }

        public static int GetSavedBestFlames(string id)
        {
            return PlayerPrefs.GetInt("BestFlames_" + id, 0);
        }

        public static void ResetSavedProgress(string[] levelIds)
        {
            if (levelIds != null)
            {
                for (int i = 0; i < levelIds.Length; i++)
                {
                    PlayerPrefs.DeleteKey("Stars_" + levelIds[i]);
                    PlayerPrefs.DeleteKey("BestTime_" + levelIds[i]);
                    PlayerPrefs.DeleteKey("BestFlames_" + levelIds[i]);
                }
            }

            PlayerPrefs.Save();
        }
    }
}
