using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    /// <summary>
    /// Bottom-left left/right virtual movement pad supporting multi-touch and smooth thumb sliding between directions.
    /// </summary>
    public class TouchMovePad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private Graphic leftVisual;
        [SerializeField] private Graphic rightVisual;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color pressedColor = new Color(0.75f, 0.96f, 1f, 1f);

        private RectTransform _rt;
        private readonly Dictionary<int, int> _activePointerDirs = new Dictionary<int, int>();

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            SyncMoveState();
        }

        private void OnDisable()
        {
            _activePointerDirs.Clear();
            SyncMoveState();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            UpdatePointerDirection(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_activePointerDirs.ContainsKey(eventData.pointerId))
            {
                return;
            }

            UpdatePointerDirection(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_activePointerDirs.Remove(eventData.pointerId))
            {
                SyncMoveState();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!eventData.dragging && _activePointerDirs.Remove(eventData.pointerId))
            {
                SyncMoveState();
            }
        }

        private void UpdatePointerDirection(PointerEventData eventData)
        {
            if (_rt == null)
            {
                _rt = GetComponent<RectTransform>();
                if (_rt == null)
                {
                    return;
                }
            }

            Camera cam = eventData.pressEventCamera != null ? eventData.pressEventCamera : eventData.enterEventCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_rt, eventData.position, cam, out Vector2 localPoint))
            {
                Rect rect = _rt.rect;
                float deadZone = Mathf.Min(4f, rect.width * 0.01f);
                float dx = localPoint.x - rect.center.x;
                int dir = 0;
                if (dx < -deadZone)
                {
                    dir = -1;
                }
                else if (dx > deadZone)
                {
                    dir = 1;
                }
                else
                {
                    GameObject hitGo = eventData.pointerCurrentRaycast.gameObject != null
                        ? eventData.pointerCurrentRaycast.gameObject
                        : eventData.pointerPressRaycast.gameObject;
                    if (hitGo != null)
                    {
                        if (leftVisual != null && (hitGo == leftVisual.gameObject || hitGo.transform.IsChildOf(leftVisual.transform)))
                        {
                            dir = -1;
                        }
                        else if (rightVisual != null && (hitGo == rightVisual.gameObject || hitGo.transform.IsChildOf(rightVisual.transform)))
                        {
                            dir = 1;
                        }
                    }
                }

                _activePointerDirs[eventData.pointerId] = dir;
                SyncMoveState();
            }
        }

        private void SyncMoveState()
        {
            bool leftHeld = false;
            bool rightHeld = false;

            foreach (int dir in _activePointerDirs.Values)
            {
                if (dir < 0)
                {
                    leftHeld = true;
                }
                else if (dir > 0)
                {
                    rightHeld = true;
                }
            }

            GameInput.SetTouchMoveLeftHeld(leftHeld);
            GameInput.SetTouchMoveRightHeld(rightHeld);

            if (leftVisual != null)
            {
                leftVisual.color = leftHeld ? pressedColor : idleColor;
            }

            if (rightVisual != null)
            {
                rightVisual.color = rightHeld ? pressedColor : idleColor;
            }
        }
    }
}
