using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Spectral violet-and-cyan rift that warps the Player directly back to the active
    /// 4-second Echo Ghost's current world position, while ignoring the Ghost and blocks.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TimeReversalZone : MonoBehaviour
    {
        [Header("Reversal Settings")]
        [SerializeField, Min(0.05f)] private float cooldown = 0.6f;
        [SerializeField] private PhantomStepVFX warpVfxPrefab;
        [SerializeField] private SpriteRenderer portalRenderer;

        [Header("Idle Shimmer")]
        [SerializeField] private float shimmerSpeed = 3.2f;

        public static int WarpCount { get; private set; }

        private float _lastTriggerTime = -999f;
        private Color _baseColor = Color.white;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            WarpCount = 0;
        }

        private void Reset()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Awake()
        {
            if (portalRenderer == null)
            {
                portalRenderer = GetComponent<SpriteRenderer>();
                if (portalRenderer == null)
                {
                    portalRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            if (portalRenderer != null)
            {
                _baseColor = portalRenderer.color;
            }
        }

        private void Update()
        {
            if (portalRenderer == null)
            {
                return;
            }

            float shimmer = 0.78f + 0.18f * (0.5f + 0.5f * Mathf.Sin(Time.time * shimmerSpeed));
            Color c = _baseColor;
            c.a = shimmer;
            portalRenderer.color = c;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryReverseToGhost(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryReverseToGhost(other);
        }

        private void TryReverseToGhost(Collider2D other)
        {
            if (other == null || other.CompareTag("Ghost"))
            {
                return;
            }

            if (other.GetComponent<PushableBlock>() != null || other.GetComponentInParent<PushableBlock>() != null)
            {
                return;
            }

            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (Time.time - _lastTriggerTime < cooldown)
            {
                return;
            }

            GameObject ghost = GameObject.FindGameObjectWithTag("Ghost");
            if (ghost == null || !ghost.activeInHierarchy)
            {
                return;
            }

            PlayerController2D pc = other.GetComponent<PlayerController2D>();
            if (pc == null)
            {
                pc = other.GetComponentInParent<PlayerController2D>();
            }

            if (pc != null && pc.isDead)
            {
                return;
            }

            Transform playerTransform = pc != null ? pc.transform : other.transform;
            Rigidbody2D playerRb = pc != null ? pc.GetComponent<Rigidbody2D>() : other.attachedRigidbody;

            Vector3 departurePos = playerTransform.position;
            Vector3 arrivalPos = ghost.transform.position;

            _lastTriggerTime = Time.time;
            WarpCount++;

            playerTransform.position = new Vector3(arrivalPos.x, arrivalPos.y, playerTransform.position.z);
            if (playerRb != null)
            {
                playerRb.linearVelocity = Vector2.zero;
                playerRb.position = new Vector2(arrivalPos.x, arrivalPos.y);
            }

            Physics2D.SyncTransforms();

            SpawnWarpBurst(departurePos);
            SpawnWarpBurst(arrivalPos);
            AudioManager.PlaySoulFlame();
        }

        private void SpawnWarpBurst(Vector3 worldPos)
        {
            PhantomStepVFX prefab = warpVfxPrefab;
            if (prefab == null)
            {
                prefab = Resources.Load<PhantomStepVFX>("PhantomStepVFX");
            }

            if (prefab == null)
            {
                return;
            }

            PhantomStepVFX vfx = Instantiate(prefab, worldPos, Quaternion.identity);
            vfx.Initialize(1.3f, 0.95f, 8);
        }
    }
}
