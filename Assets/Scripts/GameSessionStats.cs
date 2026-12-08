using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Tracks active level run time and restart counts across same-level reloads.
    /// </summary>
    public static class GameSessionStats
    {
        public static int CurrentLevelIndex { get; private set; } = -1;
        public static float ElapsedTime { get; private set; }
        public static int RestartCount { get; private set; }
        public static bool IsTimerRunning { get; private set; }
        public static bool IsLevelActive { get; private set; }
        public static int CollectedFlames { get; private set; }
        public static int TotalFlames { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            CurrentLevelIndex = -1;
            ElapsedTime = 0f;
            RestartCount = 0;
            IsTimerRunning = false;
            IsLevelActive = false;
            CollectedFlames = 0;
            TotalFlames = 0;
        }

        public static void BeginFreshRun(int levelBuildIndex)
        {
            CurrentLevelIndex = levelBuildIndex;
            ElapsedTime = 0f;
            RestartCount = 0;
            IsTimerRunning = true;
            IsLevelActive = true;
            CollectedFlames = 0;
            TotalFlames = 0;
        }

        public static void EnsureLevelStarted(int levelBuildIndex)
        {
            if (CurrentLevelIndex == levelBuildIndex)
            {
                ElapsedTime = 0f;
                IsTimerRunning = true;
                IsLevelActive = true;
                CollectedFlames = 0;
                return;
            }

            BeginFreshRun(levelBuildIndex);
        }

        public static void RecordRestart()
        {
            RestartCount++;
            ElapsedTime = 0f;
            IsTimerRunning = true;
            IsLevelActive = true;
            CollectedFlames = 0;
        }

        public static void ResetFlamesForLevel(int totalFlames)
        {
            CollectedFlames = 0;
            TotalFlames = Mathf.Max(0, totalFlames);
        }

        public static void RegisterFlameCollected()
        {
            CollectedFlames++;
        }

        public static void Tick(float deltaTime)
        {
            if (IsTimerRunning && deltaTime > 0f)
            {
                ElapsedTime += deltaTime;
            }
        }

        public static void StopTimer()
        {
            IsTimerRunning = false;
            IsLevelActive = false;
        }

        public static string FormatTime(float seconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int minutes = totalSeconds / 60;
            int secs = totalSeconds % 60;
            return $"{minutes:00}:{secs:00}";
        }
    }
}
