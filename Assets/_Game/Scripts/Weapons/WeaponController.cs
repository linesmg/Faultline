using Faultline.Core;
using UnityEngine;

namespace Faultline.Weapons
{
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponBase currentWeapon;
        [SerializeField] private Transform fireOrigin;
        [SerializeField] private SimpleObjectPool impactPool;
        [SerializeField] private TeamSide ownerTeam = TeamSide.Red;

        public WeaponBase CurrentWeapon => currentWeapon;

        private void OnEnable()
        {
            if (currentWeapon == null)
            {
                currentWeapon = GetComponent<WeaponBase>();
            }

            if (fireOrigin == null && Camera.main != null)
            {
                fireOrigin = Camera.main.transform;
            }

            if (currentWeapon != null)
            {
                currentWeapon.enabled = true;
                currentWeapon.Initialize(fireOrigin, ownerTeam, impactPool);
            }

            if (InputReader.Instance != null)
            {
                InputReader.Instance.OnReloadPressed += HandleReload;
            }
        }

        private void OnDisable()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.OnReloadPressed -= HandleReload;
            }
        }

        private void Update()
        {
            if (InputReader.Instance == null || currentWeapon == null || currentWeapon.Data == null) return;

            bool fireInput = currentWeapon.Data.IsAutomatic
                ? InputReader.Instance.IsFiring
                : InputReader.Instance.FirePressedThisFrame;

            if (fireInput)
            {
                currentWeapon.TryFire();
            }
        }

        public void SetFireOrigin(Transform origin)
        {
            fireOrigin = origin;
            if (currentWeapon != null)
            {
                currentWeapon.Initialize(fireOrigin, ownerTeam, impactPool);
            }
        }

        public void SetOwnerTeam(TeamSide team)
        {
            ownerTeam = team;
            if (currentWeapon != null)
            {
                currentWeapon.Initialize(fireOrigin, ownerTeam, impactPool);
            }
        }

        private void HandleReload()
        {
            if (currentWeapon != null)
            {
                currentWeapon.StartReload();
            }
        }
    }
}
