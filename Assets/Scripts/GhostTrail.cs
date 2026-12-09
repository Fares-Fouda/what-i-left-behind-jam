using System.Collections.Generic;
using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Records the player's position and facing every FixedUpdate into a FIFO queue
    /// and replays them on a no-collision Ghost GameObject after a configurable delay.
    /// </summary>
    public class GhostTrail : MonoBehaviour
    {
        private readonly struct GhostFrame
        {
            public readonly Vector2 Position;
            public readonly bool FlipX;
            public readonly bool IsRunning;
            public readonly bool IsGrounded;
            public readonly float YVelocity;
            public readonly bool Jumped;
            public readonly bool Pogoed;

            public GhostFrame(Vector2 position, bool flipX, bool isRunning, bool isGrounded, float yVelocity, bool jumped, bool pogoed)
            {
                Position = position;
                FlipX = flipX;
                IsRunning = isRunning;
                IsGrounded = isGrounded;
                YVelocity = yVelocity;
                Jumped = jumped;
                Pogoed = pogoed;
            }
        }

        [Header("Player Source")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private SpriteRenderer playerSpriteRenderer;
        [SerializeField] private PlayerController2D playerController;

        [Header("Ghost Target")]
        [SerializeField] private GameObject ghostObject;
        [SerializeField] private SpriteRenderer ghostSpriteRenderer;
        [SerializeField] private Rigidbody2D ghostRigidbody;
        [SerializeField] private Animator ghostAnimator;
        [SerializeField] private TrailRenderer ghostTrailRenderer;

        [Header("Trail Settings")]
        [SerializeField, Min(0.1f)] private float delaySeconds = 4.0f;

        [Header("Phantom Step VFX")]
        [SerializeField] private PhantomStepVFX phantomStepPrefab;
        [SerializeField] private float ghostBootOffsetY = 0.56f;
        [SerializeField] private float groundCheckRadius = 0.24f;
        [SerializeField] private LayerMask groundLayer;

        private readonly Queue<GhostFrame> _frameQueue = new Queue<GhostFrame>();
        private SpriteRenderer[] _ghostRenderers;
        private Collider2D[] _ghostColliders;
        private bool _isGhostActive;
        private bool _isInitialized;
        private int _lastRecordedJumpCount;
        private bool _hasLastJumpCount;
        private int _lastRecordedPogoCount;

        private void Awake()
        {
            InitializeReferences();
            ResetGhost();
        }

        private void FixedUpdate()
        {
            if (!_isInitialized)
            {
                return;
            }

            bool currentFlipX = playerSpriteRenderer != null && playerSpriteRenderer.flipX;
            bool isRunning = playerController != null && playerController.IsRunning;
            bool isGrounded = playerController == null || playerController.IsGrounded;
            float yVelocity = playerController != null ? playerController.YVelocity : 0f;

            bool jumpedThisStep = false;
            bool pogoedThisStep = false;
            if (playerController != null)
            {
                int currentJumpCount = playerController.JumpCount;
                if (_hasLastJumpCount && currentJumpCount != _lastRecordedJumpCount)
                {
                    jumpedThisStep = true;
                }

                int currentPogoCount = playerController.PogoCount;
                if (_hasLastJumpCount && currentPogoCount != _lastRecordedPogoCount)
                {
                    pogoedThisStep = true;
                }

                _lastRecordedJumpCount = currentJumpCount;
                _lastRecordedPogoCount = currentPogoCount;
                _hasLastJumpCount = true;
            }

            _frameQueue.Enqueue(new GhostFrame(playerTransform.position, currentFlipX, isRunning, isGrounded, yVelocity, jumpedThisStep, pogoedThisStep));

            int requiredFrames = Mathf.Max(1, Mathf.RoundToInt(delaySeconds / Time.fixedDeltaTime));
            if (_frameQueue.Count <= requiredFrames)
            {
                return;
            }

            GhostFrame replayFrame = _frameQueue.Dequeue();
            ApplyFrameToGhost(replayFrame);
        }

        /// <summary>
        /// Clears all buffered frames and hides the Ghost until a full delay period has elapsed again.
        /// </summary>
        public void ResetGhost()
        {
            _frameQueue.Clear();
            _isGhostActive = false;
            _hasLastJumpCount = false;
            _lastRecordedJumpCount = playerController != null ? playerController.JumpCount : 0;
            _lastRecordedPogoCount = playerController != null ? playerController.PogoCount : 0;
            if (ghostTrailRenderer != null)
            {
                ghostTrailRenderer.Clear();
            }

            SetGhostVisible(false);
        }

        private void InitializeReferences()
        {
            if (playerTransform == null)
            {
                playerTransform = transform;
            }

            if (playerController == null && playerTransform != null)
            {
                playerController = playerTransform.GetComponent<PlayerController2D>();
            }

            if (playerSpriteRenderer == null && playerTransform != null)
            {
                playerSpriteRenderer = playerTransform.GetComponent<SpriteRenderer>();
                if (playerSpriteRenderer == null)
                {
                    playerSpriteRenderer = playerTransform.GetComponentInChildren<SpriteRenderer>();
                }
            }

            if (ghostObject == null)
            {
                Debug.LogWarning($"{nameof(GhostTrail)} on '{name}' has no Ghost Object assigned.", this);
                _isInitialized = false;
                return;
            }

            _ghostRenderers = ghostObject.GetComponentsInChildren<SpriteRenderer>(true);
            _ghostColliders = ghostObject.GetComponentsInChildren<Collider2D>(true);

            if (ghostSpriteRenderer == null && _ghostRenderers.Length > 0)
            {
                ghostSpriteRenderer = _ghostRenderers[0];
            }

            if (ghostRigidbody == null)
            {
                ghostRigidbody = ghostObject.GetComponent<Rigidbody2D>();
            }

            if (ghostAnimator == null)
            {
                ghostAnimator = ghostObject.GetComponentInChildren<Animator>(true);
            }

            if (ghostTrailRenderer == null)
            {
                ghostTrailRenderer = ghostObject.GetComponentInChildren<TrailRenderer>(true);
            }

            _isInitialized = true;
        }

        private void ApplyFrameToGhost(GhostFrame frame)
        {
            if (!_isGhostActive)
            {
                // Position the Ghost before enabling it so it does not sweep through triggers on spawn.
                SnapGhostPosition(frame.Position);
                if (ghostTrailRenderer != null)
                {
                    ghostTrailRenderer.Clear();
                }

                _isGhostActive = true;
                SetGhostVisible(true);
            }
            else
            {
                MoveGhostPosition(frame.Position);
            }

            if (ghostSpriteRenderer != null)
            {
                ghostSpriteRenderer.flipX = frame.FlipX;
            }

            PlayerController2D.ApplyAnimatorParameters(ghostAnimator, frame.IsRunning, frame.IsGrounded, frame.YVelocity);

            if (frame.Jumped)
            {
                SpawnPhantomStep(frame.Position);
            }

            if (frame.Pogoed)
            {
                SpawnGhostDownSlash(frame.Position);
            }
        }

        private void SpawnGhostDownSlash(Vector2 ghostCenterPos)
        {
            DownSlashVFX prefab = Resources.Load<DownSlashVFX>("DownSlashVFX");
            if (prefab == null)
            {
                return;
            }

            Vector3 pos = new Vector3(ghostCenterPos.x, ghostCenterPos.y - ghostBootOffsetY - 0.28f, 0f);
            DownSlashVFX vfx = Instantiate(prefab, pos, Quaternion.identity);
            vfx.Initialize(0.85f);
        }

        private void SpawnPhantomStep(Vector2 ghostCenterPos)
        {
            PhantomStepVFX prefab = phantomStepPrefab;
            if (prefab == null)
            {
                prefab = Resources.Load<PhantomStepVFX>("PhantomStepVFX");
            }

            if (prefab == null)
            {
                return;
            }

            Vector3 bootPos = new Vector3(ghostCenterPos.x, ghostCenterPos.y - ghostBootOffsetY, 0f);
            int mask = groundLayer.value != 0 ? groundLayer.value : LayerMask.GetMask("Ground");
            bool hasGround = Physics2D.OverlapCircle(bootPos, groundCheckRadius, mask) != null;

            PhantomStepVFX vfx = Instantiate(prefab, bootPos, Quaternion.identity);
            if (!hasGround)
            {
                // Emphasize mid-air / vanished-platform jumps with a larger, brighter arcane ripple.
                vfx.Initialize(1.25f, 0.95f, 8);
            }
            else
            {
                // Subtle foothold ripple on normal grounded Ghost jumps.
                vfx.Initialize(0.78f, 0.62f, 6);
            }
        }

        private void SnapGhostPosition(Vector2 position)
        {
            ghostObject.transform.position = new Vector3(position.x, position.y, ghostObject.transform.position.z);

            if (ghostRigidbody != null)
            {
                ghostRigidbody.position = position;
            }
        }

        private void MoveGhostPosition(Vector2 position)
        {
            if (ghostRigidbody != null)
            {
                ghostRigidbody.MovePosition(position);
            }
            else
            {
                ghostObject.transform.position = new Vector3(position.x, position.y, ghostObject.transform.position.z);
            }
        }

        private void SetGhostVisible(bool isVisible)
        {
            if (ghostObject == null)
            {
                return;
            }

            // Use SetActive when Ghost is a separate GameObject; fall back to component toggling if on the same object.
            if (ghostObject != gameObject)
            {
                if (ghostObject.activeSelf != isVisible)
                {
                    ghostObject.SetActive(isVisible);
                }

                return;
            }

            if (_ghostRenderers != null)
            {
                for (int i = 0; i < _ghostRenderers.Length; i++)
                {
                    if (_ghostRenderers[i] != null)
                    {
                        _ghostRenderers[i].enabled = isVisible;
                    }
                }
            }

            if (_ghostColliders != null)
            {
                for (int i = 0; i < _ghostColliders.Length; i++)
                {
                    if (_ghostColliders[i] != null)
                    {
                        _ghostColliders[i].enabled = isVisible;
                    }
                }
            }
        }
    }
}
