using Faultline.Core;
using Faultline.Network;
using Faultline.Player;
using UnityEngine;

namespace Faultline.Weapons
{
    public class HitscanWeapon : WeaponBase
    {
        private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
        private NetworkCombat networkCombat;

        public override void Initialize(Transform origin, TeamSide team, SimpleObjectPool pool)
        {
            base.Initialize(origin, team, pool);
            networkCombat = GetComponentInParent<NetworkCombat>();
        }

        protected override void PerformShot()
        {
            if (fireOrigin == null) return;

            if (networkCombat != null && networkCombat.isLocalPlayer)
            {
                networkCombat.CmdRequestFire(fireOrigin.position, fireOrigin.forward);
            }

            Ray ray = new Ray(fireOrigin.position, fireOrigin.forward);
            int hitCount = Physics.RaycastNonAlloc(ray, hitBuffer, data.Range, hitMask, QueryTriggerInteraction.Ignore);

            if (hitCount <= 0) return;

            int closestIndex = -1;
            float closestDistance = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                if (hitBuffer[i].transform.IsChildOf(transform.root)) continue;

                if (hitBuffer[i].distance < closestDistance)
                {
                    closestDistance = hitBuffer[i].distance;
                    closestIndex = i;
                }
            }

            if (closestIndex < 0) return;

            RaycastHit hit = hitBuffer[closestIndex];

            if (networkCombat == null)
            {
                SpawnImpact(hit.point, hit.normal);
            }

            if (hit.collider.TryGetComponent(out Hitbox hitbox) && hitbox.Target != null)
            {
                HandleHitResult(hitbox.Target, hitbox.Zone, hitbox.Multiplier, hit.point, hit.normal);
            }
            else if (hit.collider.TryGetComponent(out IDamageable damageable))
            {
                HandleHitResult(damageable, HitZone.Body, 1f, hit.point, hit.normal);
            }
        }

        private void HandleHitResult(IDamageable target, HitZone zone, float multiplier, Vector3 point, Vector3 normal)
        {
            if (!target.IsAlive || target.Team == ownerTeam) return;

            if (networkCombat == null)
            {
                DamageInfo info = new DamageInfo
                {
                    Amount = data.BaseDamage * multiplier,
                    Zone = zone,
                    HitPoint = point,
                    HitNormal = normal,
                    AttackerNetId = 0
                };
                target.TakeDamage(info);
            }

            bool predictedKill = (target as PlayerHealth)?.CurrentHealth <= data.BaseDamage * multiplier;
            NotifyHit(zone, predictedKill);
        }

        private void SpawnImpact(Vector3 point, Vector3 normal)
        {
            if (impactPool == null) return;

            GameObject impact = impactPool.Spawn(point + normal * 0.01f, Quaternion.LookRotation(normal));
            if (impact != null && impact.TryGetComponent(out PooledImpact pooled))
            {
                pooled.Initialize(impactPool);
            }
        }
    }
}
