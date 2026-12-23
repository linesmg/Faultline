using System;
using Faultline.Core;
using UnityEngine;

namespace Faultline.Weapons
{
    public abstract class WeaponBase : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;
        [SerializeField] protected LayerMask hitMask = ~0;

        protected Transform fireOrigin;
        protected TeamSide ownerTeam;
        protected SimpleObjectPool impactPool;

        protected int currentAmmo;
        protected bool isReloading;
        private float nextFireTime;
        private float reloadEndTime;

        public WeaponData Data => data;
        public int CurrentAmmo => currentAmmo;
        public int MaxAmmo => data != null ? data.MagazineSize : 0;
        public bool IsReloading => isReloading;

        public event Action<int, int> OnAmmoChanged;
        public event Action OnFired;
        public event Action<HitZone, bool> OnHitConfirmed;

        public virtual void Initialize(Transform origin, TeamSide team, SimpleObjectPool pool)
        {
            fireOrigin = origin;
            ownerTeam = team;
            impactPool = pool;

            if (data != null)
            {
                currentAmmo = data.MagazineSize;
                OnAmmoChanged?.Invoke(currentAmmo, data.MagazineSize);
            }
        }

        public virtual void SetCurrentAmmo(int ammo)
        {
            int max = MaxAmmo;
            currentAmmo = Mathf.Clamp(ammo, 0, max);
            OnAmmoChanged?.Invoke(currentAmmo, max);
        }

        public virtual void SetWeaponData(WeaponData newData, bool refillAmmo = true)
        {
            data = newData;
            isReloading = false;
            nextFireTime = 0f;

            if (data != null)
            {
                if (refillAmmo || currentAmmo > data.MagazineSize)
                {
                    currentAmmo = data.MagazineSize;
                }
                OnAmmoChanged?.Invoke(currentAmmo, data.MagazineSize);
            }
            else
            {
                currentAmmo = 0;
                OnAmmoChanged?.Invoke(0, 0);
            }
        }

        public static Vector3 ApplySpread(Vector3 direction, float spreadAngleDegrees)
        {
            Vector3 forward = direction.normalized;
            if (spreadAngleDegrees <= 0.0001f)
            {
                return forward;
            }

            Vector2 circle = UnityEngine.Random.insideUnitCircle * Mathf.Tan(spreadAngleDegrees * Mathf.Deg2Rad);
            Vector3 upRef = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.99f ? Vector3.right : Vector3.up;
            Vector3 right = Vector3.Cross(upRef, forward).normalized;
            Vector3 up = Vector3.Cross(forward, right).normalized;

            return (forward + right * circle.x + up * circle.y).normalized;
        }

        protected virtual void Update()
        {
            if (isReloading && Time.time >= reloadEndTime)
            {
                FinishReload();
            }
        }

        public bool TryFire()
        {
            if (data == null || isReloading || Time.time < nextFireTime) return false;

            if (currentAmmo <= 0)
            {
                StartReload();
                return false;
            }

            nextFireTime = Time.time + data.FireInterval;
            currentAmmo--;
            OnAmmoChanged?.Invoke(currentAmmo, data.MagazineSize);
            OnFired?.Invoke();

            PerformShot();
            return true;
        }

        public void StartReload()
        {
            if (data == null || isReloading || currentAmmo >= data.MagazineSize) return;
            isReloading = true;
            reloadEndTime = Time.time + data.ReloadDuration;
        }

        private void FinishReload()
        {
            isReloading = false;
            currentAmmo = data.MagazineSize;
            OnAmmoChanged?.Invoke(currentAmmo, data.MagazineSize);
        }

        protected void NotifyHit(HitZone zone, bool isKill)
        {
            OnHitConfirmed?.Invoke(zone, isKill);
        }

        protected abstract void PerformShot();
    }
}
