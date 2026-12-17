using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Populates Level Select cards with saved stars and best times and launches unlocked levels.
    /// </summary>
    public class LevelSelectController : MonoBehaviour
    {
        [Serializable]
        public class LevelCardSlot
        {
            public string levelId;
            public string sceneName;
            public int buildIndex;
            public bool isUnlocked = true;
            public Button cardButton;
            public Image[] starImages;
            public TMP_Text bestTimeText;
            public float parTimeSeconds;
            public TMP_Text parTimeText;
        }

        [SerializeField] private LevelCardSlot[] levelCards;
        [SerializeField] private Sprite starFilledSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private Button backButton;

        private void Start()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }

            RefreshCards();
            SelectFirstUnlockedCard();
        }

        private void Update()
        {
            if (GameInput.CancelPressed)
            {
                OnBackClicked();
            }
        }

        private void SelectFirstUnlockedCard()
        {
            if (levelCards != null)
            {
                for (int i = 0; i < levelCards.Length; i++)
                {
                    if (levelCards[i] != null && levelCards[i].isUnlocked && levelCards[i].cardButton != null)
                    {
                        GameInput.SelectUIObject(levelCards[i].cardButton.gameObject);
                        return;
                    }
                }
            }

            if (backButton != null)
            {
                GameInput.SelectUIObject(backButton.gameObject);
            }
        }

        public void RefreshCards()
        {
            if (levelCards == null)
            {
                return;
            }

            for (int i = 0; i < levelCards.Length; i++)
            {
                LevelCardSlot card = levelCards[i];
                if (card == null)
                {
                    continue;
                }

                int savedStars = card.isUnlocked ? StarRatingRules.GetSavedStars(card.levelId) : 0;
                float bestTime = card.isUnlocked ? StarRatingRules.GetSavedBestTime(card.levelId) : -1f;

                if (card.starImages != null)
                {
                    for (int s = 0; s < card.starImages.Length; s++)
                    {
                        if (card.starImages[s] == null)
                        {
                            continue;
                        }

                        bool earned = s < savedStars;
                        card.starImages[s].sprite = earned ? starFilledSprite : starEmptySprite;
                        card.starImages[s].color = card.isUnlocked ? Color.white : new Color(0.55f, 0.50f, 0.65f, 0.7f);
                    }
                }

                if (card.bestTimeText != null)
                {
                    if (!card.isUnlocked)
                    {
                        card.bestTimeText.text = "LOCKED";
                    }
                    else
                    {
                        card.bestTimeText.text = bestTime >= 0f
                            ? "Best: " + GameSessionStats.FormatTime(bestTime)
                            : "Best: --:--";
                    }
                }

                if (card.parTimeText != null)
                {
                    if (!card.isUnlocked || card.parTimeSeconds <= 0f)
                    {
                        card.parTimeText.text = string.Empty;
                    }
                    else
                    {
                        card.parTimeText.text = "Par: " + GameSessionStats.FormatTime(card.parTimeSeconds);
                    }
                }

                if (card.cardButton != null)
                {
                    card.cardButton.interactable = card.isUnlocked;
                    card.cardButton.onClick.RemoveAllListeners();
                    if (card.isUnlocked)
                    {
                        LevelCardSlot captured = card;
                        card.cardButton.onClick.AddListener(() => LaunchLevel(captured));
                    }
                }
            }
        }

        private void LaunchLevel(LevelCardSlot card)
        {
            GameSessionStats.BeginFreshRun(card.buildIndex);
            SceneManager.LoadScene(card.sceneName);
        }

        private void OnBackClicked()
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
