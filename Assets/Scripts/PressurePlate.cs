using System.Collections.Generic;
using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Trigger switch that stays active while at least one Player or Ghost collider is on top of it.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class PressurePlate : Activatable
    {
        private readonly HashSet<Collider2D> _occupants = new HashSet<Collider2D>();

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void FixedUpdate()
        {
            if (_occupants.Count == 0)
            {
                return;
            }

            // Clear entries whose GameObject/Collider became disabled (e.g., Ghost reset) without OnTriggerExit2D.
            int removed = _occupants.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
            if (removed > 0)
            {
                RefreshState();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!IsActorCollider(other))
            {
                return;
            }

            if (_occupants.Add(other))
            {
                RefreshState();
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (_occupants.Remove(other))
            {
                RefreshState();
            }
        }

        private void RefreshState()
        {
            SetActiveState(_occupants.Count > 0);
        }
    }
}
