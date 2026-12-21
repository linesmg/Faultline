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
