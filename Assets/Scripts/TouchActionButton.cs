using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WhatILeftBehind
{
    public enum TouchButtonAction
    {
        Jump = 0,
        Pogo = 1
    }

    /// <summary>
    /// Multi-touch safe virtual button for Jump (hold variable jump) or Pogo (instant downward slash).
    /// </summary>
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private TouchButtonAction action = TouchButtonAction.Jump;
        [SerializeField] private Graphic targetGraphic;
        [SerializeField] private Color idleColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color pressedColor = new Color(0.75f, 0.96f, 1f, 1f);

        private readonly HashSet<int> _activePointers = new HashSet<int>();

        public void Configure(TouchButtonAction btnAction, Graphic visual)
        {
            action = btnAction;
            targetGraphic = visual;
            SetVisual(false);
        }

        private void Awake()
        {
            if (targetGraphic == null)
            {
                targetGraphic = GetComponent<Graphic>();
            }
            SetVisual(false);
        }

        private void OnDisable()
        {
            _activePointers.Clear();
            ReleaseAction();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _activePointers.Add(eventData.pointerId);
            SetVisual(true);

            if (action == TouchButtonAction.Jump)
            {
                GameInput.TriggerTouchJumpPress();
            }
            else
            {
                GameInput.TriggerTouchPogoPress();
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_activePointers.Remove(eventData.pointerId) && _activePointers.Count == 0)
            {
                ReleaseAction();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_activePointers.Remove(eventData.pointerId) && _activePointers.Count == 0)
            {
                ReleaseAction();
            }
        }

        private void ReleaseAction()
        {
            SetVisual(false);

            if (action == TouchButtonAction.Jump)
            {
                GameInput.SetTouchJumpHeld(false);
            }
            else
            {
                GameInput.SetTouchPogoHeld(false);
            }
        }

        private void SetVisual(bool pressed)
        {
            if (targetGraphic != null)
            {
                targetGraphic.color = pressed ? pressedColor : idleColor;
            }
        }
    }
}
