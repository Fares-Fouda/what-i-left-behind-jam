using UnityEngine;

namespace WhatILeftBehind
{
    /// <summary>
    /// Moves between pointA and pointB in FixedUpdate while its required switches are met,
    /// carrying the Player Rigidbody2D by each step's delta when standing on top.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(Collider2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [Header("Activation")]
        [SerializeField] private Activatable[] requiredSwitches;
        [SerializeField] private bool requireAll = true;

        [Header("Waypoints & Motion")]
        [SerializeField] private Transform pointA;
        [SerializeField] private Transform pointB;
        [SerializeField, Min(0.1f)] private float moveSpeed = 3f;

        private Rigidbody2D _rb;
        private Collider2D _platformCollider;
        private Vector2 _targetPosition;
        private Rigidbody2D _standingPlayerRb;

        public Vector2 CurrentVelocity { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _platformCollider = GetComponent<Collider2D>();

            if (_rb != null)
            {
                _rb.bodyType = RigidbodyType2D.Kinematic;
                _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            }

            if (pointB != null)
            {
                _targetPosition = pointB.position;
            }
            else if (pointA != null)
            {
                _targetPosition = pointA.position;
            }
            else
            {
                _targetPosition = transform.position;
            }
        }

        private void FixedUpdate()
        {
            if (pointA == null || pointB == null)
            {
                CurrentVelocity = Vector2.zero;
                return;
            }

            if (!Activatable.AreRequirementsMet(requiredSwitches, requireAll))
            {
                CurrentVelocity = Vector2.zero;
                return;
            }

            Vector2 currentPosition = _rb != null ? _rb.position : (Vector2)transform.position;
            Vector2 nextPosition = Vector2.MoveTowards(currentPosition, _targetPosition, moveSpeed * Time.fixedDeltaTime);
            Vector2 delta = nextPosition - currentPosition;
            CurrentVelocity = Time.fixedDeltaTime > 0f ? delta / Time.fixedDeltaTime : Vector2.zero;

            if (_rb != null)
            {
                _rb.MovePosition(nextPosition);
            }
            else
            {
                transform.position = new Vector3(nextPosition.x, nextPosition.y, transform.position.z);
            }

            if (_standingPlayerRb != null)
            {
                // PlayerController2D matches CurrentVelocity.x directly; only carry downward descent so we never double-carry.
                if (_standingPlayerRb.GetComponent<PlayerController2D>() != null)
                {
                    if (delta.y < 0f)
                    {
                        _standingPlayerRb.position += new Vector2(0f, delta.y);
                    }
                }
                else
                {
                    _standingPlayerRb.position += new Vector2(delta.x, delta.y < 0f ? delta.y : 0f);
                }
            }

            if (Vector2.Distance(nextPosition, _targetPosition) <= 0.001f)
            {
                Vector2 posA = pointA.position;
                Vector2 posB = pointB.position;
                _targetPosition = Vector2.Distance(_targetPosition, posA) < Vector2.Distance(_targetPosition, posB)
                    ? posB
                    : posA;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            UpdateStandingPlayer(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            UpdateStandingPlayer(collision);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.collider.CompareTag("Player"))
            {
                _standingPlayerRb = null;
            }
        }

        private void UpdateStandingPlayer(Collision2D collision)
        {
            if (!collision.collider.CompareTag("Player") || _platformCollider == null)
            {
                return;
            }

            float platformCenterY = _platformCollider.bounds.center.y;
            bool isStandingOnTop = false;

            for (int i = 0; i < collision.contactCount; i++)
            {
                ContactPoint2D contact = collision.GetContact(i);
                if (Mathf.Abs(contact.normal.y) > 0.5f && contact.point.y >= platformCenterY)
                {
                    isStandingOnTop = true;
                    break;
                }
            }

            _standingPlayerRb = isStandingOnTop ? collision.rigidbody : null;
        }

        private void OnDrawGizmosSelected()
        {
            if (pointA == null || pointB == null)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(pointA.position, pointB.position);
            Gizmos.DrawWireSphere(pointA.position, 0.15f);
            Gizmos.DrawWireSphere(pointB.position, 0.15f);
        }
    }
}
