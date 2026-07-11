using UnityEngine;
using UnityEngine.EventSystems;

namespace YukazeRanch
{
    public static class RanchTouchInput
    {
        public static Vector2 Move { get; set; }
        public static bool ActionHeld { get; set; }
        public static bool SprintHeld { get; set; }

        private static Vector2 lookDelta;

        public static void AddLookDelta(Vector2 delta)
        {
            lookDelta += delta;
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
            var value = Vector2.ClampMagnitude(local / radius, 1f);
            knob.anchoredPosition = value * radius;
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
            if (sprint) RanchTouchInput.SprintHeld = true;
            else RanchTouchInput.ActionHeld = true;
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
}
