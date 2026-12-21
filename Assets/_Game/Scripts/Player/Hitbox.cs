using Faultline.Core;
using UnityEngine;

namespace Faultline.Player
{
    public class Hitbox : MonoBehaviour
    {
        [SerializeField] private HitZone hitZone = HitZone.Body;
        [SerializeField] private float damageMultiplier = 1f;
        [SerializeField] private MonoBehaviour damageableTarget;

        private IDamageable cachedTarget;

        public HitZone Zone => hitZone;
        public float Multiplier => damageMultiplier;
        public IDamageable Target => cachedTarget ??= damageableTarget as IDamageable;

        private void OnValidate()
        {
            if (damageableTarget == null)
            {
                damageableTarget = GetComponentInParent<IDamageable>() as MonoBehaviour;
            }
        }
    }
}
