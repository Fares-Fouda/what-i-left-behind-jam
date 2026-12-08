using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Controls a barrier, gate, or prop's colliders and renderers based on required switches,
    /// with an option to remain unlocked permanently once triggered.
    /// </summary>
    public class SwitchControlledObject : MonoBehaviour
    {
        [Header("Activation")]
        [SerializeField] private Activatable[] requiredSwitches;
        [SerializeField] private bool requireAll = true;
        [SerializeField] private bool stayOpenOnceUnlocked = true;

        [Header("Target")]
        [SerializeField] private GameObject targetObject;

        public bool IsUnlocked { get; private set; }

        private Collider2D[] _targetColliders;
        private SpriteRenderer[] _targetRenderers;
        private bool isPermanentlyUnlocked = false;

        private void Awake()
        {
            GameObject target = targetObject != null ? targetObject : gameObject;
            _targetColliders = target.GetComponentsInChildren<Collider2D>(true);
            _targetRenderers = target.GetComponentsInChildren<SpriteRenderer>(true);

            ApplyUnlockedState(EvaluateUnlockedState(), forceUpdate: true);
        }

        private void Update()
        {
            if (stayOpenOnceUnlocked && isPermanentlyUnlocked)
            {
                return;
            }

            ApplyUnlockedState(EvaluateUnlockedState(), forceUpdate: false);
        }

        private bool EvaluateUnlockedState()
        {
            if (stayOpenOnceUnlocked && isPermanentlyUnlocked)
            {
                return true;
            }

            bool unlocked = Activatable.AreRequirementsMet(requiredSwitches, requireAll);
            if (unlocked && stayOpenOnceUnlocked)
            {
                isPermanentlyUnlocked = true;
            }

            return unlocked;
        }

        private void ApplyUnlockedState(bool unlocked, bool forceUpdate)
        {
            if (!forceUpdate && IsUnlocked == unlocked)
            {
                return;
            }

            IsUnlocked = unlocked;
            bool visibleAndSolid = !unlocked;

            if (_targetColliders != null)
            {
                for (int i = 0; i < _targetColliders.Length; i++)
                {
                    if (_targetColliders[i] != null)
                    {
                        _targetColliders[i].enabled = visibleAndSolid;
                    }
                }
            }

            if (_targetRenderers != null)
            {
                for (int i = 0; i < _targetRenderers.Length; i++)
                {
                    if (_targetRenderers[i] != null)
                    {
                        _targetRenderers[i].enabled = visibleAndSolid;
                    }
                }
            }
        }
    }
}
