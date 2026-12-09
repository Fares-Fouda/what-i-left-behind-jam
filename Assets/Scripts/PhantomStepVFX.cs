using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Expanding spectral cyan ripple + pixel sparks spawned beneath the Ghost's boots
    /// when replaying a jump, especially when leaping in mid-air after a platform is gone.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PhantomStepVFX : MonoBehaviour
    {
        [Header("Ripple Animation")]
        [SerializeField, Min(0.05f)] private float duration = 0.35f;
        [SerializeField] private float startScaleX = 0.7f;
        [SerializeField] private float endScaleX = 1.35f;
        [SerializeField, Range(0f, 1f)] private float startAlpha = 0.95f;
        [SerializeField] private int sortingOrder = 5;

        [Header("Sparks")]
        [SerializeField, Min(0)] private int defaultSparkCount = 8;

        public static int SpawnCount { get; private set; }

        private static Sprite _pixelSparkSprite;
        private static readonly Color[] SparkPalette =
        {
            new Color32(0x00, 0xE5, 0xFF, 0xFF),
            new Color32(0x90, 0xF7, 0xFF, 0xFF),
            new Color32(0xFF, 0xFF, 0xFF, 0xFF)
        };

        private SpriteRenderer _sr;
        private Color _baseColor = Color.white;
        private float _elapsed;
        private float _activeStartScaleX;
        private float _activeEndScaleX;
        private float _activeScaleY = 1f;
        private float _activeStartAlpha;
        private bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCounters()
        {
            SpawnCount = 0;
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null)
            {
                _sr.sortingOrder = sortingOrder;
                _baseColor = _sr.color;
            }
        }

        private void Start()
        {
            if (!_initialized)
            {
                Initialize(1f, startAlpha, defaultSparkCount);
            }
        }

        /// <summary>
        /// Configures ripple scale, peak alpha, and pixel spark burst on spawn.
        /// </summary>
        public void Initialize(float scaleMultiplier, float initialAlpha, int sparkCount)
        {
            _initialized = true;
            SpawnCount++;

            float safeScale = Mathf.Max(0.25f, scaleMultiplier);
            _activeStartScaleX = startScaleX * safeScale;
            _activeEndScaleX = endScaleX * safeScale;
            _activeScaleY = safeScale;
            _activeStartAlpha = Mathf.Clamp01(initialAlpha);
            _elapsed = 0f;

            transform.localScale = new Vector3(_activeStartScaleX, _activeScaleY, 1f);

            if (_sr != null)
            {
                _sr.sortingOrder = sortingOrder;
                Color c = _baseColor;
                c.a = _activeStartAlpha;
                _sr.color = c;
            }

            SpawnSparks(sparkCount, safeScale);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, duration));
            float easeOut = 1f - (1f - t) * (1f - t);

            float currentScaleX = Mathf.Lerp(_activeStartScaleX, _activeEndScaleX, easeOut);
            float currentScaleY = Mathf.Lerp(_activeScaleY, _activeScaleY * 0.85f, t);
            transform.localScale = new Vector3(currentScaleX, currentScaleY, 1f);

            if (_sr != null)
            {
                Color c = _baseColor;
                c.a = Mathf.Lerp(_activeStartAlpha, 0f, t);
                _sr.color = c;
            }

            if (_elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }

        private void SpawnSparks(int sparkCount, float scaleMultiplier)
        {
            if (sparkCount <= 0)
            {
                return;
            }

            Sprite sparkSprite = GetOrCreateSparkSprite();
            Vector3 origin = transform.position;

            for (int i = 0; i < sparkCount; i++)
            {
                float t = sparkCount > 1 ? (float)i / (sparkCount - 1) : 0.5f;
                float offsetX = Mathf.Lerp(-0.32f, 0.32f, t) * scaleMultiplier;

                GameObject sparkGo = new GameObject("PhantomStepSpark");
                sparkGo.transform.position = new Vector3(origin.x + offsetX, origin.y + Random.Range(-0.04f, 0.04f), origin.z);
                float unitScale = 0.08f * 32f / 4f; // 4px texture at 32 PPU = 0.125 -> 0.08 world units
                float jitter = Random.Range(0.85f, 1.15f);
                sparkGo.transform.localScale = new Vector3(unitScale * jitter, unitScale * jitter, 1f);

                SpriteRenderer sparkSr = sparkGo.AddComponent<SpriteRenderer>();
                sparkSr.sprite = sparkSprite;
                sparkSr.sortingOrder = sortingOrder;
                sparkSr.color = SparkPalette[i % SparkPalette.Length];

                float vx = (offsetX >= 0f ? 1f : -1f) * Random.Range(0.45f, 1.8f);
                float vy = Random.Range(-1.6f, 0.3f);
                float lifetime = Random.Range(0.26f, 0.34f);

                PhantomStepSpark spark = sparkGo.AddComponent<PhantomStepSpark>();
                spark.Initialize(new Vector2(vx, vy), lifetime, sparkSr);
            }
        }

        private static Sprite GetOrCreateSparkSprite()
        {
            if (_pixelSparkSprite != null)
            {
                return _pixelSparkSprite;
            }

            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _pixelSparkSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            return _pixelSparkSprite;
        }
    }

    internal sealed class PhantomStepSpark : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _lifetime;
        private float _elapsed;
        private SpriteRenderer _sr;
        private Color _startColor;

        public void Initialize(Vector2 velocity, float lifetime, SpriteRenderer sr)
        {
            _velocity = velocity;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _sr = sr;
            _startColor = sr != null ? sr.color : Color.cyan;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;
            _velocity.y -= 3.5f * dt;
            transform.position += new Vector3(_velocity.x * dt, _velocity.y * dt, 0f);

            if (_sr != null)
            {
                float t = Mathf.Clamp01(_elapsed / _lifetime);
                Color c = _startColor;
                c.a = Mathf.Lerp(1f, 0f, t);
                _sr.color = c;
            }

            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
