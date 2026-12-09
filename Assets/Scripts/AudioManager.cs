using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind
{
    /// <summary>
    /// Persistent DontDestroyOnLoad audio controller managing menu/gameplay music
    /// transitions across scenes and lightweight retro SFX one-shots.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Music Tracks")]
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip gameplayMusic;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip sfxJump;
        [SerializeField] private AudioClip sfxDeath;
        [SerializeField] private AudioClip sfxSoulFlame;
        [SerializeField] private AudioClip sfxSwitch;

        [Header("Mixer Volumes")]
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.75f;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        public AudioClip MenuMusic => menuMusic;
        public AudioClip GameplayMusic => gameplayMusic;
        public AudioClip SfxJump => sfxJump;
        public AudioClip SfxDeath => sfxDeath;
        public AudioClip SfxSoulFlame => sfxSoulFlame;
        public AudioClip SfxSwitch => sfxSwitch;
        public AudioClip CurrentMusicClip => musicSource != null ? musicSource.clip : null;
        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject prefab = Resources.Load<GameObject>("AudioManager");
            if (prefab != null)
            {
                GameObject instanceGo = Instantiate(prefab);
                instanceGo.name = "AudioManager";
                return;
            }

            GameObject fallback = new GameObject("AudioManager");
            fallback.AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureAudioSources();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            PlayMusicForScene(SceneManager.GetActiveScene().name);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                Instance = null;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            PlayMusicForScene(scene.name);
        }

        /// <summary>
        /// Switches looping music based on scene role while keeping active tracks running across restarts.
        /// </summary>
        public void PlayMusicForScene(string sceneName)
        {
            EnsureAudioSources();
            if (musicSource == null || string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            AudioClip targetClip = null;
            if (sceneName == "MainMenu" || sceneName == "LevelSelect")
            {
                targetClip = menuMusic;
            }
            else if (sceneName.StartsWith("Level"))
            {
                targetClip = gameplayMusic;
            }

            if (targetClip == null)
            {
                return;
            }

            // Do not restart gameplay or menu music when reloading the same scene (death / 'R' restart).
            if (musicSource.clip == targetClip && musicSource.isPlaying)
            {
                return;
            }

            musicSource.clip = targetClip;
            musicSource.volume = musicVolume;
            musicSource.loop = true;
            musicSource.Play();
        }

        public static void PlayJump()
        {
            if (Instance != null)
            {
                Instance.PlaySfx(Instance.sfxJump);
            }
        }

        public static void PlayDeath()
        {
            if (Instance != null)
            {
                Instance.PlaySfx(Instance.sfxDeath);
            }
        }

        public static void PlaySoulFlame()
        {
            if (Instance != null)
            {
                Instance.PlaySfx(Instance.sfxSoulFlame);
            }
        }

        public static void PlaySwitch()
        {
            if (Instance != null)
            {
                Instance.PlaySfx(Instance.sfxSwitch);
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            EnsureAudioSources();
            if (sfxSource != null)
            {
                sfxSource.PlayOneShot(clip, sfxVolume);
            }
        }

        private void EnsureAudioSources()
        {
            AudioSource[] existing = GetComponents<AudioSource>();
            if (musicSource == null)
            {
                musicSource = existing.Length > 0 ? existing[0] : gameObject.AddComponent<AudioSource>();
            }

            if (sfxSource == null)
            {
                if (existing.Length > 1 && existing[1] != musicSource)
                {
                    sfxSource = existing[1];
                }
                else
                {
                    sfxSource = gameObject.AddComponent<AudioSource>();
                }
            }

            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;

            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = sfxVolume;
        }
    }
}
