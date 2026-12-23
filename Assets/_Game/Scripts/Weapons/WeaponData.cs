using UnityEngine;

namespace Faultline.Weapons
{
    [CreateAssetMenu(fileName = "NewWeaponData", menuName = "Faultline/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string weaponKey = "WEAPON_RIFLE";
        [SerializeField] private bool isAutomatic = true;

        [Header("Combat Stats")]
        [SerializeField] private float baseDamage = 25f;
        [SerializeField] private float fireRate = 600f;
        [SerializeField] private float range = 300f;
        [SerializeField] private int magazineSize = 30;
        [SerializeField] private float reloadDuration = 1.8f;

        [Header("Ballistics")]
        [SerializeField] private float bulletSpeed = 850f;
        [SerializeField] private float gravityMultiplier = 1f;
        [SerializeField] private float airDrag = 0.001f;
        [SerializeField] private bool isSubsonic;
        [SerializeField] private float projectileMaxLifetime = 3f;

        [Header("Spread / Shotgun")]
        [SerializeField] private int pelletsPerShot = 1;
        [SerializeField] private float spreadAngle = 0f;

        [Header("Recoil")]
        [SerializeField] private float recoilKickBack = 0.08f;
        [SerializeField] private float recoilPitch = 3.5f;
        [SerializeField] private float recoilHorizontal = 0.6f;
        [SerializeField] private float crosshairShootKick = 6f;

        [Header("Visuals & Audio")]
        [SerializeField] private GameObject weaponPrefab;
        [SerializeField] private AudioClip fireClip;
        [SerializeField] private AudioClip reloadClip;

        public string WeaponKey => weaponKey;
        public bool IsAutomatic => isAutomatic;
        public float BaseDamage => baseDamage;
        public float FireInterval => 60f / Mathf.Max(1f, fireRate);
        public float Range => range;
        public int MagazineSize => magazineSize;
        public float ReloadDuration => reloadDuration;

        public float BulletSpeed => bulletSpeed;
        public float GravityMultiplier => gravityMultiplier;
        public float AirDrag => airDrag;
        public bool IsSubsonic => isSubsonic || bulletSpeed < 343f;
        public float ProjectileMaxLifetime => projectileMaxLifetime;

        public int PelletsPerShot => Mathf.Max(1, pelletsPerShot);
        public float SpreadAngle => Mathf.Max(0f, spreadAngle);

        public float RecoilKickBack => recoilKickBack;
        public float RecoilPitch => recoilPitch;
        public float RecoilHorizontal => recoilHorizontal;
        public float CrosshairShootKick => crosshairShootKick;

        public GameObject WeaponPrefab => weaponPrefab;
        public AudioClip FireClip => fireClip;
        public AudioClip ReloadClip => reloadClip;

        private void OnValidate()
        {
            bulletSpeed = Mathf.Max(1f, bulletSpeed);
            gravityMultiplier = Mathf.Max(0f, gravityMultiplier);
            airDrag = Mathf.Max(0f, airDrag);
            projectileMaxLifetime = Mathf.Max(0.1f, projectileMaxLifetime);
            range = Mathf.Max(1f, range);
            pelletsPerShot = Mathf.Max(1, pelletsPerShot);
            spreadAngle = Mathf.Max(0f, spreadAngle);
            recoilKickBack = Mathf.Max(0f, recoilKickBack);
            recoilPitch = Mathf.Max(0f, recoilPitch);
            recoilHorizontal = Mathf.Max(0f, recoilHorizontal);
            crosshairShootKick = Mathf.Max(0f, crosshairShootKick);
            isSubsonic = bulletSpeed < 343f;
        }
    }
}