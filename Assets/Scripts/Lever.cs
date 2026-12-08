using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Trigger switch that toggles IsActive when touched by the Player or Ghost,
    /// with a configurable cooldown and optional one-shot lock.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Lever : Activatable
    {
        [Header("Lever Settings")]
        [SerializeField, Min(0f)] private float toggleCooldown = 0.5f;
        [SerializeField] private bool oneShot;

        private float _lastToggleTime = -999f;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsActorCollider(other))
            {
                return;
            }

            if (oneShot && IsActive)
            {
                return;
            }

            if (Time.time - _lastToggleTime < toggleCooldown)
            {
                return;
            }

            _lastToggleTime = Time.time;
            SetActiveState(!IsActive);
        }

        protected override void UpdateVisual()
        {
            base.UpdateVisual();
            if (targetRenderer != null)
            {
                targetRenderer.flipX = IsActive;
            }
        }
    }
}
