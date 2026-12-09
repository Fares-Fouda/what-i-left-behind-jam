using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Animated collectible Soul Flame that bobs, shimmers, and collects on Player or Ghost contact.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SoulFlame : MonoBehaviour
    {
        [Header("Idle Animation")]
        [SerializeField] private float bobSpeed = 3.5f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float pulseSpeed = 7f;
        [SerializeField] private float pulseAmplitude = 0.08f;

        [Header("Collection Burst")]
        [SerializeField] private Color minShimmerColor = new Color(0.55f, 0.96f, 1.0f, 1f);
        [SerializeField] private Color maxShimmerColor = Color.white;
        [SerializeField] private int burstParticleCount = 8;

        private static Sprite _pixelParticleSprite;

        private Vector3 _startPos;
        private Vector3 _startScale;
        private float _phaseOffset;
        private SpriteRenderer _sr;
        private bool _collected;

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
            _startPos = transform.position;
            _startScale = transform.localScale;
            _phaseOffset = transform.position.x * 0.7f + transform.position.y * 0.5f;
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            if (_collected)
            {
                return;
            }

            float t = Time.time;
            float bobOffset = Mathf.Sin(t * bobSpeed + _phaseOffset) * bobAmplitude;
            transform.position = new Vector3(_startPos.x, _startPos.y + bobOffset, _startPos.z);

            float scaleFactor = 1f + Mathf.Sin(t * pulseSpeed + _phaseOffset) * pulseAmplitude;
            transform.localScale = new Vector3(_startScale.x * scaleFactor, _startScale.y * scaleFactor, _startScale.z);

            if (_sr != null)
            {
                float shimmerT = 0.5f + 0.5f * Mathf.Sin(t * pulseSpeed + _phaseOffset);
                _sr.color = Color.Lerp(minShimmerColor, maxShimmerColor, shimmerT);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || other == null)
            {
                return;
            }

            if (!other.CompareTag("Player") && !other.CompareTag("Ghost"))
            {
                return;
            }

            _collected = true;
            GameSessionStats.RegisterFlameCollected();
            AudioManager.PlaySoulFlame();
            SpawnBurstParticles();
            Destroy(gameObject);
        }

        private void SpawnBurstParticles()
        {
            Sprite particleSprite = GetOrCreatePixelSprite();
            Vector3 origin = transform.position;

            for (int i = 0; i < burstParticleCount; i++)
            {
                float angle = (Mathf.PI * 2f * i) / Mathf.Max(1, burstParticleCount) + Random.Range(-0.2f, 0.2f);
                float speed = Random.Range(2.0f, 3.6f);
                Vector3 velocity = new Vector3(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed + 0.4f, 0f);

                GameObject spark = new GameObject("SoulFlameSpark");
                spark.transform.position = origin;
                float size = Random.Range(0.75f, 1.25f);
                spark.transform.localScale = new Vector3(size, size, 1f);

                SpriteRenderer sSr = spark.AddComponent<SpriteRenderer>();
                sSr.sprite = particleSprite;
                sSr.sortingOrder = 6;
                sSr.color = (i % 2 == 0)
                    ? new Color32(0x00, 0xE5, 0xFF, 0xFF)
                    : new Color32(0x66, 0xF7, 0xFF, 0xFF);

                SoulFlameSpark runner = spark.AddComponent<SoulFlameSpark>();
                runner.Initialize(velocity, 0.32f, sSr);
            }
        }

        private static Sprite GetOrCreatePixelSprite()
        {
            if (_pixelParticleSprite != null)
            {
                return _pixelParticleSprite;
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
            _pixelParticleSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            return _pixelParticleSprite;
        }
    }

    internal sealed class SoulFlameSpark : MonoBehaviour
    {
        private Vector3 _velocity;
        private float _lifetime;
        private float _elapsed;
        private SpriteRenderer _sr;
        private Color _startColor;

        public void Initialize(Vector3 velocity, float lifetime, SpriteRenderer sr)
        {
            _velocity = velocity;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _sr = sr;
            _startColor = sr != null ? sr.color : Color.cyan;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _lifetime);
            transform.position += _velocity * Time.deltaTime;
            _velocity *= 0.92f;

            if (_sr != null)
            {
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
