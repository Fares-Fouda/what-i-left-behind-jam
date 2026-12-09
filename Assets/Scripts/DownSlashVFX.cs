using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Brief spectral cyan crescent shown beneath the knight's (or Echo's) boots during a downward pogo slash.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DownSlashVFX : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float duration = 0.16f;
        [SerializeField, Range(0f, 1f)] private float startAlpha = 1f;
        [SerializeField] private float startScale = 0.85f;
        [SerializeField] private float endScale = 1.2f;
        [SerializeField] private int sortingOrder = 6;

        public static int SpawnCount { get; private set; }

        private SpriteRenderer _sr;
        private Color _baseColor = Color.white;
        private float _alphaScale = 1f;
        private float _elapsed;
        private bool _initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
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
                Initialize(1f);
            }
        }

        /// <summary>
        /// Starts the fade/scale animation. alphaScale lets the Echo's slash read slightly softer.
        /// </summary>
        public void Initialize(float alphaScale)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            SpawnCount++;
            _alphaScale = Mathf.Clamp01(alphaScale);
            _elapsed = 0f;
            transform.localScale = new Vector3(startScale, startScale, 1f);
            ApplyVisual(0f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / duration);
            ApplyVisual(t);

            if (_elapsed >= duration)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyVisual(float t)
        {
            float scale = Mathf.Lerp(startScale, endScale, t);
            transform.localScale = new Vector3(scale, scale, 1f);

            if (_sr != null)
            {
                Color c = _baseColor;
                float fade = 1f - t * t;
                c.a = startAlpha * _alphaScale * fade;
                _sr.color = c;
            }
        }
    }
}
