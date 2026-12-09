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
        private const string MusicVolumePrefKey = "MusicVolume";
        private const string SfxVolumePrefKey = "SFXVolume";

        public static AudioManager Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            Instance = null;
        }

        public static AudioManager EnsureInstance()
        {
            if (Instance != null)
            {
                return Instance;
            }

            AudioManager existing = FindAnyObjectByType<AudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject prefab = Resources.Load<GameObject>("AudioManager");
            if (prefab != null)
            {
                GameObject instanceGo = Instantiate(prefab);
                instanceGo.name = "AudioManager";
                if (Instance == null)
                {
                    Instance = instanceGo.GetComponent<AudioManager>();
                }
                return Instance;
            }

            GameObject fallback = new GameObject("AudioManager");
            Instance = fallback.AddComponent<AudioManager>();
            return Instance;
        }

        [Header("Music Tracks")]
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip gameplayMusic;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip sfxJump;
        [SerializeField] private AudioClip sfxDeath;
        [SerializeField] private AudioClip sfxSoulFlame;
        [SerializeField] private AudioClip sfxSwitch;
        [SerializeField] private AudioClip sfxPogo;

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
        public AudioClip SfxPogo => sfxPogo;
        public AudioClip CurrentMusicClip => musicSource != null ? musicSource.clip : null;
        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;
        public float MusicVolumeNormalized => _musicVolumeMultiplier;
        public float SfxVolumeNormalized => _sfxVolumeMultiplier;
        public float EffectiveMusicVolume => _musicVolumeMultiplier * musicVolume * (_isMusicDucked ? 0.5f : 1f);
        public float EffectiveSfxVolume => _sfxVolumeMultiplier * sfxVolume;
        public bool IsMusicDucked => _isMusicDucked;

        private float _musicVolumeMultiplier = 1f;
        private float _sfxVolumeMultiplier = 1f;
        private bool _isMusicDucked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            EnsureInstance();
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
            _musicVolumeMultiplier = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 1f));
            _sfxVolumeMultiplier = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefKey, 1f));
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

            if (sceneName != "IntroCutscene" && _isMusicDucked)
            {
                _isMusicDucked = false;
            }

            AudioClip targetClip = null;
            if (sceneName == "MainMenu" || sceneName == "LevelSelect" || sceneName == "IntroCutscene")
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

            // Do not restart gameplay or menu music when reloading or transitioning across scenes sharing a track.
            if (musicSource.clip == targetClip && musicSource.isPlaying)
            {
                musicSource.volume = EffectiveMusicVolume;
                return;
            }

            musicSource.clip = targetClip;
            musicSource.volume = EffectiveMusicVolume;
            musicSource.loop = true;
            musicSource.Play();
        }

        /// <summary>
        /// Temporarily lowers music volume to 50% of the user's current MusicVolume during cutscene voice-overs.
        /// </summary>
        public void SetMusicDucking(bool ducked)
        {
            _isMusicDucked = ducked;
            EnsureAudioSources();
            if (musicSource != null)
            {
                musicSource.volume = EffectiveMusicVolume;
            }
        }

        /// <summary>
        /// Sets normalized music volume (0..1), applies scaled volume immediately, and persists to PlayerPrefs.
        /// </summary>
        public void SetMusicVolume(float value)
        {
            _musicVolumeMultiplier = Mathf.Clamp01(value);
            EnsureAudioSources();
            if (musicSource != null)
            {
                musicSource.volume = EffectiveMusicVolume;
            }

            PlayerPrefs.SetFloat(MusicVolumePrefKey, _musicVolumeMultiplier);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Sets normalized SFX volume (0..1), applies scaled volume immediately, and persists to PlayerPrefs.
        /// </summary>
        public void SetSFXVolume(float value)
        {
            _sfxVolumeMultiplier = Mathf.Clamp01(value);
            EnsureAudioSources();
            if (sfxSource != null)
            {
                sfxSource.volume = _sfxVolumeMultiplier * sfxVolume;
            }

            PlayerPrefs.SetFloat(SfxVolumePrefKey, _sfxVolumeMultiplier);
            PlayerPrefs.Save();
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

        /// <summary>
        /// Plays the downward slash + spring chime used by the Level 5 pogo ability.
        /// </summary>
        public void PlayPogo()
        {
            PlaySfx(sfxPogo);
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
                sfxSource.PlayOneShot(clip, _sfxVolumeMultiplier * sfxVolume);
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
            musicSource.volume = EffectiveMusicVolume;

            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.volume = _sfxVolumeMultiplier * sfxVolume;
        }
    }
}
