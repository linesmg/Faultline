using Faultline.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Faultline.UI
{
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 65f;
        [SerializeField] private float sprintThreshold = 0.85f;

        private Vector2 startPos;
        private Canvas parentCanvas;

        private void Awake()
        {
            parentCanvas = GetComponentInParent<Canvas>();
            if (background != null)
            {
                startPos = background.anchoredPosition;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (background == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)transform,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint);

            background.anchoredPosition = localPoint;
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (background == null || handle == null) return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 pos);

            Vector2 clamped = Vector2.ClampMagnitude(pos, handleRange);
            handle.anchoredPosition = clamped;

            Vector2 normalized = clamped / handleRange;
            if (InputReader.Instance != null)
            {
                InputReader.Instance.SetTouchMove(normalized);
                InputReader.Instance.SetTouchSprint(normalized.y >= sprintThreshold);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (handle != null) handle.anchoredPosition = Vector2.zero;
            if (background != null) background.anchoredPosition = startPos;

            if (InputReader.Instance != null)
            {
                InputReader.Instance.SetTouchMove(Vector2.zero);
                InputReader.Instance.SetTouchSprint(false);
            }
        }
    }
}
