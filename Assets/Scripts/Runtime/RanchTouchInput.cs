using UnityEngine;
using UnityEngine.EventSystems;

namespace YukazeRanch
{
    public static class RanchTouchInput
    {
        public static Vector2 Move { get; set; }
        public static bool ActionHeld { get; set; }
        public static bool SprintHeld { get; set; }
        public static bool HasTouchInput { get; private set; }

        private static Vector2 lookDelta;
        private static bool dashPressed;

        public static void MarkTouch()
        {
            HasTouchInput = true;
        }

        public static void AddLookDelta(Vector2 delta)
        {
            HasTouchInput = true;
            lookDelta += delta;
        }

        public static void PressDash()
        {
            HasTouchInput = true;
            dashPressed = true;
        }

        public static bool ConsumeDashPressed()
        {
            var result = dashPressed;
            dashPressed = false;
            return result;
        }

        public static void Reset()
        {
            Move = Vector2.zero;
            ActionHeld = false;
            SprintHeld = false;
            dashPressed = false;
            lookDelta = Vector2.zero;
        }

        public static Vector2 ConsumeLookDelta()
        {
            var result = lookDelta;
            lookDelta = Vector2.zero;
            return result;
        }
    }

    public sealed class RanchVirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform knob;
        [SerializeField] private float radius = 58f;

        public void Configure(RectTransform baseTransform, RectTransform knobTransform, float dragRadius)
        {
            background = baseTransform;
            knob = knobTransform;
            radius = dragRadius;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            RanchTouchInput.MarkTouch();
            UpdateValue(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            UpdateValue(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            RanchTouchInput.Move = Vector2.zero;
            if (knob != null)
            {
                knob.anchoredPosition = Vector2.zero;
            }
        }

        private void UpdateValue(PointerEventData eventData)
        {
            if (background == null || knob == null)
            {
                return;
            }

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out var local);
            var raw = Vector2.ClampMagnitude(local / radius, 1f);
            var magnitude = Mathf.InverseLerp(0.10f, 1f, raw.magnitude);
            var value = raw.sqrMagnitude > 0.0001f ? raw.normalized * magnitude : Vector2.zero;
            knob.anchoredPosition = raw * radius;
            RanchTouchInput.Move = value;
        }
    }

    public sealed class RanchTouchAction : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private bool sprint;

        public void Configure(bool isSprint)
        {
            sprint = isSprint;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            RanchTouchInput.MarkTouch();
            if (sprint)
            {
                RanchTouchInput.SprintHeld = true;
                RanchTouchInput.PressDash();
            }
            else
            {
                RanchTouchInput.ActionHeld = true;
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (sprint) RanchTouchInput.SprintHeld = false;
            else RanchTouchInput.ActionHeld = false;
        }
    }

    public sealed class RanchTouchLook : MonoBehaviour, IDragHandler
    {
        public void OnDrag(PointerEventData eventData)
        {
            RanchTouchInput.AddLookDelta(eventData.delta);
        }
    }

    public sealed class RanchWindTouchSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public void OnPointerDown(PointerEventData eventData)
        {
            RanchWindSystem.Instance?.BeginStroke(eventData.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            RanchWindSystem.Instance?.ContinueStroke(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            RanchWindSystem.Instance?.ContinueStroke(eventData.position);
            RanchWindSystem.Instance?.EndStroke();
        }
    }

    public sealed class RanchWindPulseButton : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData eventData)
        {
            RanchTouchInput.MarkTouch();
            RanchWindSystem.Instance?.PulseTowardObjective();
        }
    }
}
