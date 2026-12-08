using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WhatILeftBehind
{
    /// <summary>
    /// Reloads the active scene when R is pressed or when the Player falls below fallDeathY.
    /// </summary>
    public class LevelReset : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private float fallDeathY = -10f;

        private bool _isReloading;
        private bool _inputLocked;

        public void SetInputLocked(bool locked)
        {
            _inputLocked = locked;
        }

        private void Awake()
        {
            if (playerTransform == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null)
                {
                    playerTransform = player.transform;
                }
            }
        }

        private void Update()
        {
            if (_isReloading || _inputLocked)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                ReloadCurrentScene();
                return;
            }

            if (playerTransform != null && playerTransform.position.y < fallDeathY)
            {
                ReloadCurrentScene();
            }
        }

        public void ReloadCurrentScene()
        {
            if (_isReloading)
            {
                return;
            }

            _isReloading = true;
            GameSessionStats.RecordRestart();

            Scene activeScene = SceneManager.GetActiveScene();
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
