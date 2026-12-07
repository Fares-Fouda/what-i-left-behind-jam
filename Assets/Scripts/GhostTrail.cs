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

            public GhostFrame(Vector2 position, bool flipX)
            {
                Position = position;
                FlipX = flipX;
            }
        }

        [Header("Player Source")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private SpriteRenderer playerSpriteRenderer;

        [Header("Ghost Target")]
        [SerializeField] private GameObject ghostObject;
        [SerializeField] private SpriteRenderer ghostSpriteRenderer;
        [SerializeField] private Rigidbody2D ghostRigidbody;

        [Header("Trail Settings")]
        [SerializeField, Min(0.1f)] private float delaySeconds = 4.0f;

        private readonly Queue<GhostFrame> _frameQueue = new Queue<GhostFrame>();
        private SpriteRenderer[] _ghostRenderers;
        private Collider2D[] _ghostColliders;
        private bool _isGhostActive;
        private bool _isInitialized;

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
            _frameQueue.Enqueue(new GhostFrame(playerTransform.position, currentFlipX));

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
            SetGhostVisible(false);
        }

        private void InitializeReferences()
        {
            if (playerTransform == null)
            {
                playerTransform = transform;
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

            _isInitialized = true;
        }

        private void ApplyFrameToGhost(GhostFrame frame)
        {
            if (!_isGhostActive)
            {
                // Position the Ghost before enabling it so it does not sweep through triggers on spawn.
                SnapGhostPosition(frame.Position);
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
