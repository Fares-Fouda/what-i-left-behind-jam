using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Plays the 8-slide opening cutscene with per-slide fade-ins, synchronized voice-over playback,
    /// ducked menu music, click/key slide advancement, and an instant Skip action.
    /// </summary>
    public class IntroCutsceneController : MonoBehaviour
    {
        [Header("Cutscene Content")]
        public Sprite[] slides;
        public AudioClip[] slideVoiceOvers;
        public float postVoiceDelay = 0.6f;
        public string nextSceneName = "MainMenu";

        [Header("Timing")]
        [SerializeField, Min(0.5f)] private float fallbackSlideDuration = 6.5f;
        [SerializeField, Min(0.05f)] private float fadeInDuration = 0.35f;

        [Header("UI & Audio References")]
        [SerializeField] private Image slideImage;
        [SerializeField] private CanvasGroup slideCanvasGroup;
        [SerializeField] private Button skipButton;
        [SerializeField] private AudioSource voiceAudioSource;

        private int _currentSlideIndex = -1;
        private Coroutine _slideRoutine;
        private bool _isExiting;

        private void Awake()
        {
            EnsureVoiceSource();
        }

        private void Start()
        {
            AudioManager am = AudioManager.EnsureInstance();
            if (am != null)
            {
                am.PlayMusicForScene("IntroCutscene");
                am.SetMusicDucking(true);
            }

            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipCutscene);
                skipButton.onClick.AddListener(SkipCutscene);
            }

            if (slides == null || slides.Length == 0)
            {
                FinishAndLoadNextScene();
                return;
            }

            ShowSlide(0);
        }

        private void Update()
        {
            if (_isExiting)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                SkipCutscene();
                return;
            }

            bool advanceKeyPressed = kb != null && (
                kb.spaceKey.wasPressedThisFrame
                || kb.rightArrowKey.wasPressedThisFrame
                || kb.enterKey.wasPressedThisFrame
                || kb.numpadEnterKey.wasPressedThisFrame);

            bool advanceClickPressed = false;
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                advanceClickPressed = !IsPointerOverSkipButton(mouse.position.ReadValue());
            }

            if (advanceKeyPressed || advanceClickPressed)
            {
                AdvanceSlide();
            }
        }

        private void OnDestroy()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicDucking(false);
            }
        }

        /// <summary>
        /// Immediately advances to the next slide, or loads nextSceneName after the final slide.
        /// </summary>
        public void AdvanceSlide()
        {
            if (_isExiting)
            {
                return;
            }

            int nextIndex = _currentSlideIndex + 1;
            if (slides == null || nextIndex >= slides.Length)
            {
                FinishAndLoadNextScene();
                return;
            }

            ShowSlide(nextIndex);
        }

        /// <summary>
        /// Stops voice-over audio, restores menu music volume, and loads nextSceneName immediately.
        /// </summary>
        public void SkipCutscene()
        {
            FinishAndLoadNextScene();
        }

        private void ShowSlide(int index)
        {
            if (_slideRoutine != null)
            {
                StopCoroutine(_slideRoutine);
                _slideRoutine = null;
            }

            EnsureVoiceSource();
            if (voiceAudioSource != null)
            {
                voiceAudioSource.Stop();
            }

            _currentSlideIndex = index;

            if (slideImage != null && slides != null && index >= 0 && index < slides.Length)
            {
                slideImage.sprite = slides[index];
                slideImage.preserveAspect = true;
                slideImage.color = Color.white;
            }

            _slideRoutine = StartCoroutine(SlidePlaybackRoutine(index));
        }

        private IEnumerator SlidePlaybackRoutine(int index)
        {
            float waitDuration = fallbackSlideDuration;
            if (slideVoiceOvers != null && index >= 0 && index < slideVoiceOvers.Length && slideVoiceOvers[index] != null)
            {
                AudioClip clip = slideVoiceOvers[index];
                EnsureVoiceSource();
                if (voiceAudioSource != null)
                {
                    voiceAudioSource.clip = clip;
                    voiceAudioSource.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("SFXVolume", 1f));
                    voiceAudioSource.Play();
                }

                waitDuration = clip.length + Mathf.Max(0f, postVoiceDelay);
            }

            float elapsed = 0f;
            SetSlideAlpha(0f);

            while (elapsed < waitDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float fadeT = fadeInDuration > 0.001f ? Mathf.Clamp01(elapsed / fadeInDuration) : 1f;
                SetSlideAlpha(fadeT);
                yield return null;
            }

            SetSlideAlpha(1f);
            AdvanceSlide();
        }

        private void SetSlideAlpha(float alpha)
        {
            if (slideCanvasGroup != null)
            {
                slideCanvasGroup.alpha = alpha;
            }
            else if (slideImage != null)
            {
                Color c = slideImage.color;
                c.a = alpha;
                slideImage.color = c;
            }
        }

        private void FinishAndLoadNextScene()
        {
            if (_isExiting)
            {
                return;
            }

            _isExiting = true;

            if (_slideRoutine != null)
            {
                StopCoroutine(_slideRoutine);
                _slideRoutine = null;
            }

            if (voiceAudioSource != null)
            {
                voiceAudioSource.Stop();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetMusicDucking(false);
            }

            string targetScene = string.IsNullOrEmpty(nextSceneName) ? "MainMenu" : nextSceneName;
            if (targetScene.StartsWith("Level") && targetScene != "LevelSelect")
            {
                int targetBuildIndex = SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/" + targetScene + ".unity");
                GameSessionStats.BeginFreshRun(targetBuildIndex);
            }
            else
            {
                GameSessionStats.StopTimer();
            }

            SceneManager.LoadScene(targetScene);
        }

        private bool IsPointerOverSkipButton(Vector2 screenPos)
        {
            if (skipButton == null || !skipButton.gameObject.activeInHierarchy)
            {
                return false;
            }

            RectTransform rt = skipButton.GetComponent<RectTransform>();
            if (rt == null)
            {
                return false;
            }

            Canvas canvas = skipButton.GetComponentInParent<Canvas>();
            Camera eventCam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? canvas.worldCamera
                : null;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, eventCam);
        }

        private void EnsureVoiceSource()
        {
            if (voiceAudioSource == null)
            {
                voiceAudioSource = GetComponent<AudioSource>();
                if (voiceAudioSource == null)
                {
                    voiceAudioSource = gameObject.AddComponent<AudioSource>();
                }
            }

            voiceAudioSource.loop = false;
            voiceAudioSource.playOnAwake = false;
        }
    }
}
