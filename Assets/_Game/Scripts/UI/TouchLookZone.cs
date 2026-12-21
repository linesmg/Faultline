using Faultline.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Faultline.UI
{
    public class TouchLookZone : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private int activePointerId = -1;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (activePointerId == -1)
            {
                activePointerId = eventData.pointerId;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;

            if (InputReader.Instance != null)
            {
                InputReader.Instance.AddTouchLook(eventData.delta);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId == activePointerId)
            {
                activePointerId = -1;
            }
        }
    }
}
