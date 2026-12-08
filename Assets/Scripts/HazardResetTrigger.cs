using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Reloads the current level via LevelReset when the Player enters a pit/hazard trigger.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HazardResetTrigger : MonoBehaviour
    {
        [SerializeField] private LevelReset levelReset;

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
            if (levelReset == null)
            {
                levelReset = FindAnyObjectByType<LevelReset>();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (levelReset == null)
            {
                levelReset = FindAnyObjectByType<LevelReset>();
            }

            if (levelReset != null)
            {
                levelReset.ReloadCurrentScene();
            }
        }
    }
}
