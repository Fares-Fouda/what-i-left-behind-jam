using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Reusable controller that activates or deactivates a target GameObject
    /// (such as a gate, bridge, or trap) based on required switches.
    /// </summary>
    public class SwitchControlledObject : MonoBehaviour
    {
        [Header("Activation")]
        [SerializeField] private Activatable[] requiredSwitches;
        [SerializeField] private bool requireAll = true;

        [Header("Target")]
        [SerializeField] private GameObject targetObject;
        [SerializeField] private bool activeWhenMet = true;

        private bool _warnedInvalidTarget;

        private void Awake()
        {
            if (targetObject == null || targetObject == gameObject)
            {
                Debug.LogWarning($"{nameof(SwitchControlledObject)} on '{name}' should target a separate child or sibling GameObject.", this);
                _warnedInvalidTarget = true;
                return;
            }

            ApplyState();
        }

        private void Update()
        {
            if (_warnedInvalidTarget || targetObject == null)
            {
                return;
            }

            ApplyState();
        }

        private void ApplyState()
        {
            bool conditionsMet = Activatable.AreRequirementsMet(requiredSwitches, requireAll);
            bool desiredActive = conditionsMet ? activeWhenMet : !activeWhenMet;

            if (targetObject.activeSelf != desiredActive)
            {
                targetObject.SetActive(desiredActive);
            }
        }
    }
}
