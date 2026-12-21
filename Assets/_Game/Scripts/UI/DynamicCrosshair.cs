using Faultline.Core;
using Faultline.Weapons;
using UnityEngine;

namespace Faultline.UI
{
    public class DynamicCrosshair : MonoBehaviour
    {
        [SerializeField] private RectTransform topTick;
        [SerializeField] private RectTransform bottomTick;
        [SerializeField] private RectTransform leftTick;
        [SerializeField] private RectTransform rightTick;
        [SerializeField] private float baseGap = 7f;
        [SerializeField] private float moveSpread = 5f;
        [SerializeField] private float shootKick = 6f;
        [SerializeField] private float recoverySpeed = 14f;

        private WeaponBase subscribedWeapon;
        private float currentRecoilGap;

        public void BindWeapon(WeaponController controller)
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= AddShootKick;
            }

            if (controller != null && controller.CurrentWeapon != null)
            {
                subscribedWeapon = controller.CurrentWeapon;
                subscribedWeapon.OnFired += AddShootKick;
            }
        }

        private void OnDestroy()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= AddShootKick;
            }
        }

        private void Update()
        {
            if (subscribedWeapon == null)
            {
                WeaponController wc = FindFirstObjectByType<WeaponController>();
                if (wc != null && wc.enabled && wc.CurrentWeapon != null)
                {
                    BindWeapon(wc);
                }
            }

            currentRecoilGap = Mathf.Lerp(currentRecoilGap, 0f, Time.deltaTime * recoverySpeed);

            float moveOffset = 0f;
            if (InputReader.Instance != null && InputReader.Instance.MoveInput.sqrMagnitude > 0.05f)
            {
                moveOffset = InputReader.Instance.IsSprinting ? moveSpread * 1.5f : moveSpread;
            }

            float totalGap = baseGap + moveOffset + currentRecoilGap;

            if (topTick != null) topTick.anchoredPosition = new Vector2(0f, totalGap);
            if (bottomTick != null) bottomTick.anchoredPosition = new Vector2(0f, -totalGap);
            if (leftTick != null) leftTick.anchoredPosition = new Vector2(-totalGap, 0f);
            if (rightTick != null) rightTick.anchoredPosition = new Vector2(totalGap, 0f);
        }

        private void AddShootKick()
        {
            currentRecoilGap = Mathf.Min(currentRecoilGap + shootKick, 18f);
        }
    }
}
