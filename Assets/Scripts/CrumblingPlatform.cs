using System.Collections;
using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Cracked stone platform that shakes, pulses crimson, breaks after a short delay
    /// when the Player lands on top, and respawns automatically so levels cannot soft-lock.
    /// Explicitly ignores the Ghost actor.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class CrumblingPlatform : MonoBehaviour
    {
        [Header("Timing")]
        [SerializeField, Min(0.05f)] private float timeBeforeBreak = 0.85f;
        [SerializeField, Min(0.1f)] private float respawnDelay = 3.0f;

        [Header("Feedback")]
        [SerializeField, Min(0f)] private float shakeAmplitude = 0.06f;
        [SerializeField, Min(1f)] private float shakeFrequency = 48f;
        [SerializeField] private Color warningColor = new Color(1f, 0.302f, 0.302f, 1f);
        [SerializeField, Min(0)] private int debrisCount = 8;
        [SerializeField] private SpriteRenderer visualRenderer;

        public bool IsBreaking { get; private set; }
        public bool IsBroken { get; private set; }

        private BoxCollider2D _boxCollider;
        private Vector3 _visualBaseLocalPos;
        private Color _baseColor = Color.white;
        private Coroutine _crumbleRoutine;
        private static Sprite _pixelSprite;

        private static readonly Color[] DebrisPalette =
        {
            new Color32(0x2E, 0x33, 0x42, 0xFF), // Dark slate
            new Color32(0xE6, 0x39, 0x46, 0xFF), // Crimson crack
            new Color32(0xFF, 0x7B, 0x00, 0xFF)  // Ember orange
        };

        private void Awake()
        {
            _boxCollider = GetComponent<BoxCollider2D>();

            if (visualRenderer == null)
            {
                Transform visualChild = transform.Find("Visual");
                if (visualChild != null)
                {
                    visualRenderer = visualChild.GetComponent<SpriteRenderer>();
                }

                if (visualRenderer == null)
                {
                    visualRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            if (visualRenderer != null)
            {
                _visualBaseLocalPos = visualRenderer.transform.localPosition;
                _baseColor = visualRenderer.color;
            }
        }

        private void OnDisable()
        {
            if (_crumbleRoutine != null)
            {
                StopCoroutine(_crumbleRoutine);
                _crumbleRoutine = null;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryStartCrumble(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryStartCrumble(collision);
        }

        private void TryStartCrumble(Collision2D collision)
        {
            if (IsBreaking || IsBroken || collision == null || collision.collider == null)
            {
                return;
            }

            // Ghost can cross safely without triggering the collapse.
            if (collision.collider.CompareTag("Ghost") || !collision.collider.CompareTag("Player"))
            {
                return;
            }

            bool landedOnTop = false;
            int count = collision.contactCount;
            float centerY = transform.position.y;

            for (int i = 0; i < count; i++)
            {
                ContactPoint2D c = collision.GetContact(i);
                if (c.normal.y < -0.5f || (Mathf.Abs(c.normal.y) > 0.5f && c.point.y >= centerY))
                {
                    landedOnTop = true;
                    break;
                }
            }

            if (!landedOnTop)
            {
                return;
            }

            _crumbleRoutine = StartCoroutine(CrumbleSequence());
        }

        private IEnumerator CrumbleSequence()
        {
            IsBreaking = true;
            float elapsed = 0f;
            bool canShakeChild = visualRenderer != null && visualRenderer.transform != transform;

            while (elapsed < timeBeforeBreak)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / timeBeforeBreak);

                if (visualRenderer != null)
                {
                    if (canShakeChild)
                    {
                        float offsetX = Mathf.Sin(elapsed * shakeFrequency) * shakeAmplitude;
                        visualRenderer.transform.localPosition = _visualBaseLocalPos + new Vector3(offsetX, 0f, 0f);
                    }

                    float pulse = 0.5f + 0.5f * Mathf.Sin(elapsed * 26f);
                    float tintT = Mathf.Lerp(0.35f, 1f, progress) * (0.65f + 0.35f * pulse);
                    visualRenderer.color = Color.Lerp(_baseColor, warningColor, tintT);
                }

                yield return null;
            }

            IsBreaking = false;
            IsBroken = true;

            if (_boxCollider != null)
            {
                _boxCollider.enabled = false;
            }

            if (visualRenderer != null)
            {
                visualRenderer.enabled = false;
                if (canShakeChild)
                {
                    visualRenderer.transform.localPosition = _visualBaseLocalPos;
                }
                visualRenderer.color = _baseColor;
            }

            SpawnDebris();

            yield return new WaitForSeconds(respawnDelay);

            if (_boxCollider != null)
            {
                _boxCollider.enabled = true;
            }

            if (visualRenderer != null)
            {
                if (canShakeChild)
                {
                    visualRenderer.transform.localPosition = _visualBaseLocalPos;
                }
                visualRenderer.color = _baseColor;
                visualRenderer.enabled = true;
            }

            IsBroken = false;
            _crumbleRoutine = null;
        }

        private void SpawnDebris()
        {
            if (debrisCount <= 0)
            {
                return;
            }

            Sprite sprite = GetOrCreatePixelSprite();
            Vector2 colSize = _boxCollider != null ? _boxCollider.size : new Vector2(2.0f, 0.75f);
            float halfW = colSize.x * 0.42f;
            float halfH = colSize.y * 0.25f;
            Vector3 origin = transform.position;

            for (int i = 0; i < debrisCount; i++)
            {
                float t = debrisCount > 1 ? (float)i / (debrisCount - 1) : 0.5f;
                float spawnX = origin.x + Mathf.Lerp(-halfW, halfW, t) + Random.Range(-0.12f, 0.12f);
                float spawnY = origin.y + Random.Range(-halfH, halfH);

                GameObject piece = new GameObject("CrumbleDebris");
                piece.transform.position = new Vector3(spawnX, spawnY, origin.z);
                float scale = Random.Range(0.12f, 0.20f) * 8f; // 4px sprite at 32 PPU = 0.125 units at scale 1
                piece.transform.localScale = new Vector3(scale, scale, 1f);

                SpriteRenderer sr = piece.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 5;
                sr.color = DebrisPalette[i % DebrisPalette.Length];

                Vector2 velocity = new Vector2(
                    Random.Range(-1.4f, 1.4f),
                    Random.Range(0.4f, 1.8f));
                float angularVelocity = Random.Range(-360f, 360f);

                CrumbleDebrisPiece runner = piece.AddComponent<CrumbleDebrisPiece>();
                runner.Initialize(velocity, angularVelocity, 0.55f, sr);
            }
        }

        private static Sprite GetOrCreatePixelSprite()
        {
            if (_pixelSprite != null)
            {
                return _pixelSprite;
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
            _pixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            return _pixelSprite;
        }
    }

    internal sealed class CrumbleDebrisPiece : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _angularVelocity;
        private float _lifetime;
        private float _elapsed;
        private SpriteRenderer _sr;
        private Color _startColor;

        public void Initialize(Vector2 velocity, float angularVelocity, float lifetime, SpriteRenderer sr)
        {
            _velocity = velocity;
            _angularVelocity = angularVelocity;
            _lifetime = Mathf.Max(0.1f, lifetime);
            _sr = sr;
            _startColor = sr != null ? sr.color : Color.white;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _elapsed += dt;
            _velocity.y -= 14f * dt;
            transform.position += new Vector3(_velocity.x * dt, _velocity.y * dt, 0f);
            transform.Rotate(0f, 0f, _angularVelocity * dt);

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
