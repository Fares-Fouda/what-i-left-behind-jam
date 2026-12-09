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

        [Header("Pogo (unlocked in Level 5)")]
        [SerializeField] public bool pogoUnlocked = false;
        [SerializeField] private float pogoBounceForce = 14.3f;
        [SerializeField] private float pogoCooldown = 0.22f;
        [SerializeField] private float pogoInvulnDuration = 0.16f;
        [SerializeField] private float pogoBufferDuration = 0.12f;
        [SerializeField] private Vector2 pogoBoxSize = new Vector2(1.25f, 1.25f);
        [SerializeField] private float pogoBoxCenterOffsetY = -0.52f;
        [SerializeField] private DownSlashVFX downSlashPrefab;
        [SerializeField] private PhantomStepVFX pogoSparkPrefab;

        private static readonly int IsRunningHash = Animator.StringToHash("isRunning");
        private static readonly int IsGroundedHash = Animator.StringToHash("isGrounded");
        private static readonly int YVelocityHash = Animator.StringToHash("yVelocity");
        private static readonly int DieHash = Animator.StringToHash("Die");

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Animator _animator;

        public bool isDead { get; private set; }
        public int JumpCount { get; private set; }
        public int PogoCount { get; private set; }
        public int SlashCount { get; private set; }
        public bool IsPogoInvulnerable => _pogoInvulnTimer > 0f;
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
        private float _pogoBufferTimer;
        private float _pogoCooldownTimer;
        private float _pogoInvulnTimer;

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
            HandlePogoInput();
            ApplyAnimatorParameters(_animator, IsRunning, IsGrounded, YVelocity);
        }

        private void HandlePogoInput()
        {
            if (_pogoBufferTimer <= 0f || !pogoUnlocked || isDead || !_controlsEnabled || _isGrounded || _pogoCooldownTimer > 0f)
            {
                return;
            }

            if (HasSpikeUnderFeet() || _pogoBufferTimer <= Time.deltaTime)
            {
                _pogoBufferTimer = 0f;
                TryPerformPogoSlash();
            }
        }

        private bool HasSpikeUnderFeet()
        {
            Vector2 feet = groundCheck != null
                ? (Vector2)groundCheck.position
                : (Vector2)transform.position + new Vector2(0f, -0.56f);

            Vector2 boxCenter = feet + new Vector2(0f, pogoBoxCenterOffsetY);
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, pogoBoxSize, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit != null && !hit.transform.IsChildOf(transform) && IsSpikeCollider(hit))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Performs a mid-air downward slash. Bounces the knight upward when it connects with spikes.
        /// Returns true only when a spike bounce happened.
        /// </summary>
        public bool TryPerformPogoSlash()
        {
            if (!pogoUnlocked || isDead || !_controlsEnabled || _isGrounded || _pogoCooldownTimer > 0f)
            {
                return false;
            }

            _pogoCooldownTimer = pogoCooldown;
            SlashCount++;

            Vector2 feet = groundCheck != null
                ? (Vector2)groundCheck.position
                : (Vector2)transform.position + new Vector2(0f, -0.56f);

            SpawnDownSlash(feet);

            Vector2 boxCenter = feet + new Vector2(0f, pogoBoxCenterOffsetY);
            Collider2D[] hits = Physics2D.OverlapBoxAll(boxCenter, pogoBoxSize, 0f);
            Collider2D bestSpike = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || hit.transform.IsChildOf(transform) || !IsSpikeCollider(hit))
                {
                    continue;
                }

                float sqr = (hit.ClosestPoint(feet) - feet).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestSpike = hit;
                }
            }

            if (bestSpike == null)
            {
                return false;
            }

            Vector2 contact = bestSpike.ClosestPoint(feet);
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, pogoBounceForce);
            _pogoInvulnTimer = pogoInvulnDuration;
            _isJumping = false;
            _hasCutJump = false;
            _coyoteTimer = 0f;
            _jumpBufferTimer = 0f;
            PogoCount++;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayPogo();
            }

            SpawnPogoSparks(contact);
            return true;
        }

        private static bool IsSpikeCollider(Collider2D col)
        {
            return col.name.IndexOf("spike", System.StringComparison.OrdinalIgnoreCase) >= 0
                || col.gameObject.tag == "Hazard";
        }

        private void SpawnDownSlash(Vector2 feet)
        {
            DownSlashVFX prefab = downSlashPrefab;
            if (prefab == null)
            {
                prefab = Resources.Load<DownSlashVFX>("DownSlashVFX");
            }

            if (prefab == null)
            {
                return;
            }

            DownSlashVFX vfx = Instantiate(prefab, new Vector3(feet.x, feet.y - 0.28f, 0f), Quaternion.identity);
            vfx.Initialize(1f);
        }

        private void SpawnPogoSparks(Vector2 contact)
        {
            PhantomStepVFX prefab = pogoSparkPrefab;
            if (prefab == null)
            {
                prefab = Resources.Load<PhantomStepVFX>("PhantomStepVFX");
            }

            if (prefab == null)
            {
                return;
            }

            PhantomStepVFX vfx = Instantiate(prefab, new Vector3(contact.x, contact.y, 0f), Quaternion.identity);
            vfx.Initialize(0.7f, 0.55f, 8);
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
                _pogoBufferTimer = 0f;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                _moveInput = 0f;
                _isJumpHeld = false;
                _pogoBufferTimer = 0f;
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

            bool downHeld = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            bool attackPressed = keyboard.jKey.wasPressedThisFrame
                || keyboard.kKey.wasPressedThisFrame
                || keyboard.zKey.wasPressedThisFrame
                || keyboard.xKey.wasPressedThisFrame
                || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

            if (pogoUnlocked && downHeld && attackPressed)
            {
                _pogoBufferTimer = pogoBufferDuration;
            }
        }

        private void UpdateTimers()
        {
            if (_pogoBufferTimer > 0f)
            {
                _pogoBufferTimer -= Time.deltaTime;
            }

            if (_pogoCooldownTimer > 0f)
            {
                _pogoCooldownTimer -= Time.deltaTime;
            }

            if (_pogoInvulnTimer > 0f)
            {
                _pogoInvulnTimer -= Time.deltaTime;
            }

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
                JumpCount++;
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
