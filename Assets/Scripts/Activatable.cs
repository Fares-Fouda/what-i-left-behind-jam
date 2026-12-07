using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Base class for interactive world switches (such as pressure plates and levers)
    /// that expose an active state and update SpriteRenderer color feedback automatically.
    /// </summary>
    public abstract class Activatable : MonoBehaviour
    {
        [Header("Visual Feedback")]
        [SerializeField] protected SpriteRenderer targetRenderer;
        [SerializeField] protected Color inactiveColor = new Color(0.85f, 0.25f, 0.25f, 1f);
        [SerializeField] protected Color activeColor = new Color(0.25f, 0.9f, 0.45f, 1f);

        public bool IsActive { get; protected set; }

        protected virtual void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
                if (targetRenderer == null)
                {
                    targetRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            UpdateVisual();
        }

        /// <summary>
        /// Updates IsActive and refreshes the sprite color.
        /// </summary>
        protected void SetActiveState(bool active)
        {
            if (IsActive == active)
            {
                return;
            }

            IsActive = active;
            UpdateVisual();
        }

        protected virtual void UpdateVisual()
        {
            if (targetRenderer != null)
            {
                targetRenderer.color = IsActive ? activeColor : inactiveColor;
            }
        }

        protected static bool IsActorCollider(Collider2D other)
        {
            return other != null && (other.CompareTag("Player") || other.CompareTag("Ghost"));
        }

        /// <summary>
        /// Evaluates whether a set of Activatable switches satisfies either an AND (requireAll = true)
        /// or OR (requireAll = false) condition. Returns true when no switches are assigned.
        /// </summary>
        public static bool AreRequirementsMet(Activatable[] switches, bool requireAll)
        {
            if (switches == null || switches.Length == 0)
            {
                return true;
            }

            if (requireAll)
            {
                for (int i = 0; i < switches.Length; i++)
                {
                    if (switches[i] == null || !switches[i].IsActive)
                    {
                        return false;
                    }
                }

                return true;
            }

            for (int i = 0; i < switches.Length; i++)
            {
                if (switches[i] != null && switches[i].IsActive)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
