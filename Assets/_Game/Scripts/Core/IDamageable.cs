using UnityEngine;

namespace Faultline.Core
{
    public struct DamageInfo
    {
        public float Amount;
        public HitZone Zone;
        public Vector3 HitPoint;
        public Vector3 HitNormal;
        public uint AttackerNetId;
    }

    public interface IDamageable
    {
        TeamSide Team { get; }
        bool IsAlive { get; }
        void TakeDamage(DamageInfo info);
    }
}
