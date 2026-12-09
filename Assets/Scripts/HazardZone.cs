using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind
{
    /// <summary>
    /// Lethal trigger hazard that freezes the Player, plays optional Death animation,
    /// waits briefly, and restarts the level via LevelReset while ignoring Ghost actors.
    /// A Player that just pogo-bounced off spikes is briefly invulnerable.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HazardZone : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float resetDelay = 0.55f;
        [SerializeField] private LevelReset levelReset;

        private bool _triggered;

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
            TryKill(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryKill(other);
        }

        private void TryKill(Collider2D other)
        {
            if (_triggered || other == null || other.CompareTag("Ghost") || !other.CompareTag("Player"))
            {
                return;
            }

            PlayerController2D pc = other.GetComponent<PlayerController2D>();
            if (pc == null)
            {
                pc = other.GetComponentInParent<PlayerController2D>();
            }

            // Successful pogo bounce off spikes: never kill on the same frames.
            if (pc != null && pc.IsPogoInvulnerable)
            {
                return;
            }

            _triggered = true;

            if (pc != null)
            {
                pc.TriggerDeath();
            }
            else
            {
                Rigidbody2D rb = other.attachedRigidbody;
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.gravityScale = 0f;
                    rb.bodyType = RigidbodyType2D.Kinematic;
                }
            }

            StartCoroutine(ReloadAfterDelay());
        }

        private IEnumerator ReloadAfterDelay()
        {
            if (resetDelay > 0f)
            {
                yield return new WaitForSeconds(resetDelay);
            }

            if (levelReset == null)
            {
                levelReset = FindAnyObjectByType<LevelReset>();
            }

            if (levelReset != null)
            {
                levelReset.ReloadCurrentScene();
                yield break;
            }

            GameSessionStats.RecordRestart();
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(active.name);
            }
        }
    }
}
