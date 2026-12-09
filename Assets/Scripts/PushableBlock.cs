using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Heavy rune-carved stone block that the Player can push across floors and onto PressurePlates.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PushableBlock : MonoBehaviour
    {
        private Rigidbody2D _rb;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (_rb != null)
            {
                _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            }
        }
    }
}
