using Faultline.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class MobileControlsUI : MonoBehaviour
    {
        [Header("Visibility")]
        [SerializeField] private bool forceShowInEditor = false;

        [Header("Action Buttons")]
        [SerializeField] private EventTrigger fireRightTrigger;
        [SerializeField] private EventTrigger fireLeftTrigger;
        [SerializeField] private Button jumpButton;
        [SerializeField] private Button crouchButton;
        [SerializeField] private Button reloadButton;
        [SerializeField] private Button interactButton;
        [SerializeField] private Image crouchBgImage;

        private bool isCrouchToggled;

        private void Start()
        {
            bool shouldShow = Application.isMobilePlatform || (Application.isEditor && forceShowInEditor);
            gameObject.SetActive(shouldShow);

            if (!shouldShow) return;
            BindButtons();
        }

        private void BindButtons()
        {
            BindFireTrigger(fireRightTrigger);
            BindFireTrigger(fireLeftTrigger);

            if (jumpButton != null)
            {
                jumpButton.onClick.AddListener(() =>
                {
                    if (InputReader.Instance != null) InputReader.Instance.TriggerJump();
                });
            }

            if (crouchButton != null)
            {
                crouchButton.onClick.AddListener(() =>
                {
                    isCrouchToggled = !isCrouchToggled;
                    if (InputReader.Instance != null) InputReader.Instance.SetTouchCrouch(isCrouchToggled);
                    if (crouchBgImage != null)
                    {
                        crouchBgImage.color = isCrouchToggled
                            ? new Color(0.28f, 0.82f, 0.56f, 0.45f)
                            : new Color(0.08f, 0.09f, 0.12f, 0.55f);
                    }
                });
            }

            if (reloadButton != null)
            {
                reloadButton.onClick.AddListener(() =>
                {
                    if (InputReader.Instance != null) InputReader.Instance.TriggerReload();
                });
            }

            if (interactButton != null)
            {
                interactButton.onClick.AddListener(() =>
                {
                    if (InputReader.Instance != null) InputReader.Instance.TriggerInteract();
                });
            }
        }

        private void BindFireTrigger(EventTrigger trigger)
        {
            if (trigger == null) return;

            AddTriggerEntry(trigger, EventTriggerType.PointerDown, _ =>
            {
                if (InputReader.Instance != null) InputReader.Instance.SetTouchFire(true);
            });

            AddTriggerEntry(trigger, EventTriggerType.PointerUp, _ =>
            {
                if (InputReader.Instance != null) InputReader.Instance.SetTouchFire(false);
            });
        }

        private void AddTriggerEntry(EventTrigger trigger, EventTriggerType type, UnityEngine.Events.UnityAction<BaseEventData> callback)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(callback);
            trigger.triggers.Add(entry);
        }
    }
}
