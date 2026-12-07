using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind
{
    /// <summary>
    /// Opens when its required switches are satisfied and loads the next scene
    /// (or reloads the current scene with a completion log) when the Player enters.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExitDoor : MonoBehaviour
    {
        [Header("Activation")]
        [SerializeField] private Activatable[] requiredSwitches;
        [SerializeField] private bool requireAll = true;

        [Header("Visual Feedback")]
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private Color closedColor = new Color(0.45f, 0.25f, 0.22f, 1f);
        [SerializeField] private Color openColor = new Color(0.3f, 0.95f, 0.55f, 1f);

        public bool IsOpen { get; private set; }

        private bool _hasTriggeredExit;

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
            if (doorRenderer == null)
            {
                doorRenderer = GetComponent<SpriteRenderer>();
                if (doorRenderer == null)
                {
                    doorRenderer = GetComponentInChildren<SpriteRenderer>();
                }
            }

            RefreshDoorState(forceVisualUpdate: true);
        }

        private void Update()
        {
            RefreshDoorState(forceVisualUpdate: false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryCompleteLevel(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryCompleteLevel(other);
        }

        private void RefreshDoorState(bool forceVisualUpdate)
        {
            bool shouldBeOpen = Activatable.AreRequirementsMet(requiredSwitches, requireAll);
            if (!forceVisualUpdate && shouldBeOpen == IsOpen)
            {
                return;
            }

            IsOpen = shouldBeOpen;
            if (doorRenderer != null)
            {
                doorRenderer.color = IsOpen ? openColor : closedColor;
            }
        }

        private void TryCompleteLevel(Collider2D other)
        {
            if (_hasTriggeredExit || !IsOpen || !other.CompareTag("Player"))
            {
                return;
            }

            _hasTriggeredExit = true;

            Scene activeScene = SceneManager.GetActiveScene();
            int nextBuildIndex = activeScene.buildIndex + 1;

            if (activeScene.buildIndex >= 0 && nextBuildIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneManager.LoadScene(nextBuildIndex);
                return;
            }

            Debug.Log("Level Complete!");

            if (activeScene.buildIndex >= 0)
            {
                SceneManager.LoadScene(activeScene.buildIndex);
            }
            else
            {
                SceneManager.LoadScene(activeScene.name);
            }
        }
    }
}
