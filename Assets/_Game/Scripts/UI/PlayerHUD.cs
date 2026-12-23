using Faultline.Core;
using Faultline.Player;
using Faultline.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class PlayerHUD : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerHealth targetHealth;
        [SerializeField] private WeaponController targetWeapons;

        [Header("Health UI")]
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private Image healthFillBar;
        [SerializeField] private Color normalHpColor = new Color(0.92f, 0.94f, 0.96f);
        [SerializeField] private Color lowHpColor = new Color(0.95f, 0.24f, 0.28f);

        [Header("Ammo UI")]
        [SerializeField] private TMP_Text ammoCurrentText;
        [SerializeField] private TMP_Text ammoMaxText;
        [SerializeField] private Color normalAmmoColor = new Color(0.95f, 0.96f, 0.98f);
        [SerializeField] private Color lowAmmoColor = new Color(0.98f, 0.65f, 0.18f);

        [Header("Hitmarker")]
        [SerializeField] private Image hitmarkerImage;
        [SerializeField] private float hitFadeSpeed = 7.5f;

        private WeaponBase subscribedWeapon;
        private float targetHpFill = 1f;
        private float hitAlpha;
        private float hitScale = 1f;
        private Color baseHitColor = Color.white;

        private void OnEnable()
        {
            SubscribeAll();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        public void BindPlayer(PlayerHealth health, WeaponController weapons)
        {
            UnsubscribeAll();
            targetHealth = health;
            targetWeapons = weapons;
            SubscribeAll();
        }

        private void SubscribeAll()
        {
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged += UpdateHealthUI;
                float hp = targetHealth.CurrentHealth > 0f ? targetHealth.CurrentHealth : targetHealth.MaxHealth;
                UpdateHealthUI(hp, targetHealth.MaxHealth);
            }

            if (targetWeapons != null && targetWeapons.enabled && targetWeapons.CurrentWeapon != null)
            {
                subscribedWeapon = targetWeapons.CurrentWeapon;
                subscribedWeapon.OnAmmoChanged += UpdateAmmoUI;
                subscribedWeapon.OnHitConfirmed += ShowHitmarker;
                targetWeapons.OnWeaponSlotChanged += HandleWeaponSlotChanged;
                UpdateAmmoUI(subscribedWeapon.CurrentAmmo, subscribedWeapon.MaxAmmo);
            }
            else if (ammoCurrentText != null && ammoMaxText != null)
            {
                ammoCurrentText.text = "-";
                ammoMaxText.text = "/ -";
            }
        }

        private void UnsubscribeAll()
        {
            if (targetHealth != null)
            {
                targetHealth.OnHealthChanged -= UpdateHealthUI;
            }

            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnAmmoChanged -= UpdateAmmoUI;
                subscribedWeapon.OnHitConfirmed -= ShowHitmarker;
                subscribedWeapon = null;
            }

            if (targetWeapons != null)
            {
                targetWeapons.OnWeaponSlotChanged -= HandleWeaponSlotChanged;
            }
        }

        private void Update()
        {
            if (subscribedWeapon == null && targetWeapons != null && targetWeapons.enabled && targetWeapons.CurrentWeapon != null)
            {
                SubscribeAll();
            }

            if (healthFillBar != null)
            {
                healthFillBar.fillAmount = Mathf.Lerp(healthFillBar.fillAmount, targetHpFill, Time.deltaTime * 14f);
            }

            if (hitmarkerImage != null)
            {
                if (hitAlpha > 0f)
                {
                    hitAlpha = Mathf.Max(0f, hitAlpha - Time.deltaTime * hitFadeSpeed);
                    hitScale = Mathf.Lerp(hitScale, 1f, Time.deltaTime * 18f);

                    Color c = baseHitColor;
                    c.a = hitAlpha;
                    hitmarkerImage.color = c;
                    hitmarkerImage.rectTransform.localScale = Vector3.one * hitScale;
                }
                else if (hitmarkerImage.enabled)
                {
                    hitmarkerImage.enabled = false;
                }
            }

            if (subscribedWeapon != null && subscribedWeapon.IsReloading && ammoCurrentText != null)
            {
                ammoCurrentText.text = "...";
                ammoCurrentText.color = lowAmmoColor;
            }
        }

        private void UpdateHealthUI(float current, float max)
        {
            int hpInt = Mathf.CeilToInt(current);
            targetHpFill = max > 0f ? Mathf.Clamp01(current / max) : 0f;

            if (healthText != null)
            {
                healthText.text = hpInt.ToString();
                healthText.color = hpInt <= 30 ? lowHpColor : normalHpColor;
            }

            if (healthFillBar != null)
            {
                healthFillBar.color = hpInt <= 30 ? lowHpColor : new Color(0.28f, 0.82f, 0.56f);
            }
        }

        private void HandleWeaponSlotChanged(int slotIndex, WeaponData weaponData)
        {
            if (subscribedWeapon != null)
            {
                UpdateAmmoUI(subscribedWeapon.CurrentAmmo, subscribedWeapon.MaxAmmo);
            }
        }

        private void UpdateAmmoUI(int current, int max)
        {
            if (ammoCurrentText != null)
            {
                ammoCurrentText.text = current.ToString();
                bool isLow = max > 0 && current <= Mathf.CeilToInt(max * 0.25f);
                ammoCurrentText.color = isLow ? lowAmmoColor : normalAmmoColor;
            }

            if (ammoMaxText != null)
            {
                ammoMaxText.text = $"/ {max}";
            }
        }

        private void ShowHitmarker(HitZone zone, bool isKill)
        {
            if (hitmarkerImage == null) return;

            hitAlpha = 1f;
            hitScale = isKill ? 1.65f : (zone == HitZone.Head ? 1.45f : 1.28f);

            if (isKill)
                baseHitColor = new Color(0.96f, 0.22f, 0.26f, 1f);
            else if (zone == HitZone.Head)
                baseHitColor = new Color(1f, 0.82f, 0.22f, 1f);
            else
                baseHitColor = new Color(0.96f, 0.97f, 0.99f, 1f);

            hitmarkerImage.enabled = true;
            hitmarkerImage.color = baseHitColor;
            hitmarkerImage.rectTransform.localScale = Vector3.one * hitScale;
        }
    }
}
