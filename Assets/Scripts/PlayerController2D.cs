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
        [SerializeField] private float jumpCooldown = 0.12f;

        [Header("Ground Detection")]
        [SerializeField] private Transform groundCheck;
        [SerializeField] private Vector2 groundCheckSize = new Vector2(0.55f, 0.18f);
        [SerializeField] private LayerMask groundLayer;

        private static readonly int IsRunningHash = Animator.StringToHash("isRunning");
        private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
        private static readonly int YVelocityHash = Animator.StringToHash("yVelocity");
        private static readonly int DieHash = Animator.StringToHash("Die");

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Animator _animator;

        public bool isDead { get; private set; }
        public bool IsGrounded => _isGrounded;
        public Vector2 PlatformVelocity => (_isGrounded && _currentPlatform != null) ? _currentPlatform.CurrentVelocity : Vector2.zero;
        public bool IsRunning => _controlsEnabled && (
            Mathf.Abs(_moveInput) > 0.05f
            || (_rb != null && Mathf.Abs(_rb.linearVelocity.x - _lastAppliedPlatformVelocityX) > 0.1f));
        public float YVelocity => _rb != null ? _rb.linearVelocity.y : 0f;

        private float _moveInput;
        private bool _isGrounded;
        private bool _isJumpHeld;
        private bool _isJumping;
        private bool _hasCutJump;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _jumpCooldownTimer;
        private float _simulatedJumpHoldTimer;
        private bool _warnedMissingGroundCheck;
        private bool _controlsEnabled = true;
        private MovingPlatform _currentPlatform;
        private float _lastAppliedPlatformVelocityX;

        /// <summary>
        /// Programmatically queues a jump input (used by Play Mode tests).
        /// </summary>
        public void RequestJump()
        {
            if (_controlsEnabled)
            {
                _jumpBufferTimer = 0.25f;
                _simulatedJumpHoldTimer = 0.25f;
                _isJumpHeld = true;
            }
        }

        /// <summary>
        /// Enables or freezes player movement (used when opening the level Win Screen).
        /// </summary>
        public void SetControlsEnabled(bool controlsEnabled)
        {
            _controlsEnabled = controlsEnabled;
            if (!controlsEnabled)
            {
                _moveInput = 0f;
                _isJumpHeld = false;
                _jumpBufferTimer = 0f;
                _isJumping = false;
                _hasCutJump = false;
                _lastAppliedPlatformVelocityX = 0f;
                if (_rb != null)
                {
                    _rb.linearVelocity = Vector2.zero;
                }

                ApplyAnimatorParameters(_animator, false, _isGrounded, 0f);
            }
        }

        /// <summary>
        /// Freezes movement and physics in place on lethal hazard contact and triggers the Death animation.
        /// </summary>
        public void TriggerDeath()
        {
            if (isDead)
            {
                return;
            }

            isDead = true;
            _controlsEnabled = false;
            _moveInput = 0f;
            _isJumpHeld = false;
            _jumpBufferTimer = 0f;
            _isJumping = false;
            _hasCutJump = false;
            _currentPlatform = null;
            _lastAppliedPlatformVelocityX = 0f;

            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.gravityScale = 0f;
                _rb.bodyType = RigidbodyType2D.Kinematic;
            }

            if (_animator != null && _animator.isActiveAndEnabled)
            {
                _animator.SetTrigger(DieHash);
            }

            AudioManager.PlayDeath();
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_spriteRenderer == null)
            {
                _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            _animator = GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            _rb.gravityScale = baseGravityScale;
            _rb.freezeRotation = true;
        }

        private void Update()
        {
            if (isDead)
            {
                return;
            }

            ReadInput();
            UpdateTimers();
            UpdateSpriteFlip();
            ApplyAnimatorParameters(_animator, IsRunning, IsGrounded, YVelocity);
        }

        /// <summary>
        /// Drives the shared Dark Knight Animator state parameters on either Player or Ghost.
        /// </summary>
        public static void ApplyAnimatorParameters(Animator animator, bool isRunning, bool isGrounded, float yVelocity)
        {
            if (animator == null || !animator.isActiveAndEnabled)
            {
                return;
            }

            animator.SetBool(IsRunningHash, isRunning);
            animator.SetBool(IsGroundedHash, isGrounded);
            animator.SetFloat(YVelocityHash, yVelocity);
        }

        private void FixedUpdate()
        {
            if (isDead)
            {
                return;
            }

            CheckGrounded();
            ApplyHorizontalMovement();
            TryExecuteJump();
            ApplyJumpCutAndGravity();
        }

        private void ReadInput()
        {
            if (!_controlsEnabled)
            {
                _moveInput = 0f;
                _isJumpHeld = false;
                return;
            }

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

            _isJumpHeld = _simulatedJumpHoldTimer > 0f
                || keyboard.spaceKey.isPressed
                || keyboard.wKey.isPressed
                || keyboard.upArrowKey.isPressed;
        }

        private void UpdateTimers()
        {
            if (_simulatedJumpHoldTimer > 0f)
            {
                _simulatedJumpHoldTimer -= Time.deltaTime;
            }

            if (_jumpCooldownTimer > 0f)
            {
                _jumpCooldownTimer -= Time.deltaTime;
            }

            if (_isGrounded && _jumpCooldownTimer <= 0f)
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

            Collider2D groundHit = Physics2D.OverlapBox(groundCheck.position, groundCheckSize, 0f, groundLayer);
            _isGrounded = groundHit != null;
            _currentPlatform = _isGrounded ? groundHit.GetComponentInParent<MovingPlatform>() : null;
        }

        private void ApplyHorizontalMovement()
        {
            if (!_controlsEnabled)
            {
                _lastAppliedPlatformVelocityX = 0f;
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                return;
            }

            float platformVelX = (_isGrounded && _currentPlatform != null) ? _currentPlatform.CurrentVelocity.x : 0f;
            float currentRelativeVelX = _rb.linearVelocity.x - _lastAppliedPlatformVelocityX;
            float targetRelativeVelX = _moveInput * moveSpeed;
            bool hasMoveInput = Mathf.Abs(_moveInput) > 0.01f;

            float rate = _isGrounded
                ? (hasMoveInput ? groundAcceleration : groundDeceleration)
                : (hasMoveInput ? airAcceleration : airDeceleration);

            float newRelativeVelX = Mathf.MoveTowards(currentRelativeVelX, targetRelativeVelX, rate * Time.fixedDeltaTime);
            if (!hasMoveInput && _isGrounded && Mathf.Abs(newRelativeVelX) < 0.02f)
            {
                newRelativeVelX = 0f;
            }

            _rb.linearVelocity = new Vector2(newRelativeVelX + platformVelX, _rb.linearVelocity.y);
            _lastAppliedPlatformVelocityX = platformVelX;
        }

        private void TryExecuteJump()
        {
            if (!_controlsEnabled)
            {
                return;
            }

            if (_jumpBufferTimer > 0f && (_isGrounded || _coyoteTimer > 0f) && _jumpCooldownTimer <= 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
                AudioManager.PlayJump();
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _jumpCooldownTimer = jumpCooldown;
                _isJumping = true;
                _hasCutJump = false;
                _isGrounded = false;
                _currentPlatform = null;
                _lastAppliedPlatformVelocityX = 0f;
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
            Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
        }
    }
}
