using UnityEngine;
using UnityEngine.InputSystem;

namespace WhatILeftBehind
{
    /// <summary>
    /// Handles crisp 2D platformer movement, variable-height jumping, snappy fall gravity,
    /// sprite flipping, and OverlapCircle ground detection using Unity's Input System.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController2D : MonoBehaviour
    {
        [Header("Horizontal Movement")]
        [SerializeField] private float moveSpeed = 7.5f;
        [SerializeField] private float groundAcceleration = 75f;
        [SerializeField] private float groundDeceleration = 85f;
        [SerializeField] private float airAcceleration = 50f;
        [SerializeField] private float airDeceleration = 40f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpForce = 13f;
        [SerializeField, Range(0.1f, 1f)] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float baseGravityScale = 3f;
        [SerializeField] private float fallGravityMultiplier = 2.2f;
        [SerializeField] private float maxFallSpeed = 20f;

        [Header("Jump Feel")]
        [SerializeField] private float coyoteTime = 0.08f;
        [SerializeField] private float jumpBufferTime = 0.1f;

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private float groundCheckRadius = 0.15f;
        [SerializeField] private LayerMask groundLayer;

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;

        private float _moveInput;
        private bool _isGrounded;
        private bool _isJumpHeld;
        private bool _isJumping;
        private bool _hasCutJump;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private bool _warnedMissingGroundCheck;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            _rb.gravityScale = baseGravityScale;
            _rb.freezeRotation = true;
        }

        private void Update()
        {
            ReadInput();
            UpdateTimers();
            UpdateSpriteFlip();
        }

        private void FixedUpdate()
        {
            CheckGrounded();
            ApplyHorizontalMovement();
            TryExecuteJump();
            ApplyJumpCutAndGravity();
        }

        private void ReadInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _moveInput = 0f;
                _isJumpHeld = false;
                return;
            }

            float left = (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) ? 1f : 0f;
            float right = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) ? 1f : 0f;
            _moveInput = right - left;

            bool jumpPressed = keyboard.spaceKey.wasPressedThisFrame
                || keyboard.wKey.wasPressedThisFrame
                || keyboard.upArrowKey.wasPressedThisFrame;

            if (jumpPressed)
            {
                _jumpBufferTimer = jumpBufferTime;
            }

            _isJumpHeld = keyboard.spaceKey.isPressed
                || keyboard.wKey.isPressed
                || keyboard.upArrowKey.isPressed;
        }

        private void UpdateTimers()
        {
            if (_isGrounded && _rb.linearVelocity.y <= 0.05f)
            {
                _coyoteTimer = coyoteTime;
            }
            else
            {
                _coyoteTimer -= Time.deltaTime;
            }

            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= Time.deltaTime;
            }
        }

        private void UpdateSpriteFlip()
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            if (_moveInput > 0f)
            {
                _spriteRenderer.flipX = false;
            }
            else if (_moveInput < 0f)
            {
                _spriteRenderer.flipX = true;
            }
        }

        private void CheckGrounded()
        {
            if (groundCheck == null)
            {
                if (!_warnedMissingGroundCheck)
                {
                    Debug.LogWarning($"{nameof(PlayerController2D)} on '{name}' has no GroundCheck Transform assigned.", this);
                    _warnedMissingGroundCheck = true;
                }

                _isGrounded = false;
                return;
            }

            _isGrounded = Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer) != null;
        }

        private void ApplyHorizontalMovement()
        {
            float targetVelocityX = _moveInput * moveSpeed;
            bool hasMoveInput = Mathf.Abs(_moveInput) > 0.01f;

            float rate = _isGrounded
                ? (hasMoveInput ? groundAcceleration : groundDeceleration)
                : (hasMoveInput ? airAcceleration : airDeceleration);

            float newVelocityX = Mathf.MoveTowards(_rb.linearVelocity.x, targetVelocityX, rate * Time.fixedDeltaTime);
            _rb.linearVelocity = new Vector2(newVelocityX, _rb.linearVelocity.y);
        }

        private void TryExecuteJump()
        {
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _isJumping = true;
                _hasCutJump = false;
                _isGrounded = false;
            }
        }

        private void ApplyJumpCutAndGravity()
        {
            if (_isJumping && !_isJumpHeld && !_hasCutJump && _rb.linearVelocity.y > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * jumpCutMultiplier);
                _hasCutJump = true;
            }

            if (_rb.linearVelocity.y <= 0f)
            {
                _isJumping = false;
                _hasCutJump = false;
            }

            if (_rb.linearVelocity.y < 0f)
            {
                _rb.gravityScale = baseGravityScale * fallGravityMultiplier;

                if (_rb.linearVelocity.y < -maxFallSpeed)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -maxFallSpeed);
                }
            }
            else
            {
                _rb.gravityScale = baseGravityScale;
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (groundCheck == null)
            {
                return;
            }

            Gizmos.color = Application.isPlaying && _isGrounded ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
        }
    }
}
