using UnityEngine;

namespace Faultline.Weapons
{
    [CreateAssetMenu(fileName = "NewWeaponData", menuName = "Faultline/Weapon Data")]
    public class WeaponData : ScriptableObject
    {

        [Header("Ballistics")]
        [SerializeField] private float bulletSpeed = 1250f;
        [SerializeField] private float gravityScale = 1f;
        [SerializeField] private float drag = 0.15f;
        [SerializeField] private float projectileMaxLifetime = 3f;

        public float BulletSpeed => bulletSpeed;
        public float GravityScale => gravityScale;
        public float Drag => drag;
        public float ProjectileMaxLifetime => projectileMaxLifetime;

        [Header("Identity")]
        [SerializeField] private string weaponKey = "WEAPON_RIFLE";
        [SerializeField] private bool isAutomatic = true;

        [Header("Combat Stats")]
        [SerializeField] private float baseDamage = 25f;
        [SerializeField] private float fireRate = 600f;
        [SerializeField] private float range = 100f;
        [SerializeField] private int magazineSize = 30;
        [SerializeField] private float reloadDuration = 1.8f;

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
        public GameObject WeaponPrefab => weaponPrefab;
        public AudioClip FireClip => fireClip;
        public AudioClip ReloadClip => reloadClip;
    }
}
