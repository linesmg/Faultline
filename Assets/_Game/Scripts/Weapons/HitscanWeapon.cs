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
            if (fireOrigin == null || data == null) return;

            if (networkCombat != null)
            {
                if (!networkCombat.isLocalPlayer) return;
                networkCombat.CmdRequestFire(fireOrigin.position, fireOrigin.forward);
            }

            int pellets = Mathf.Max(1, data.PelletsPerShot);
            float spreadAngle = data.SpreadAngle;

            for (int p = 0; p < pellets; p++)
            {
                Vector3 shotDir = ApplySpread(fireOrigin.forward, spreadAngle);
                Ray ray = new Ray(fireOrigin.position, shotDir);
                int hitCount = Physics.RaycastNonAlloc(ray, hitBuffer, data.Range, hitMask, QueryTriggerInteraction.Ignore);

                if (hitCount <= 0) continue;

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

                if (closestIndex < 0) continue;

                RaycastHit hit = hitBuffer[closestIndex];

                if (networkCombat == null)
                {
                    SpawnImpact(hit.point, hit.normal);
                }

                string hitName = hit.collider.gameObject.name;
                if (hitName.IndexOf("DropGrid", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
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
        }

        private void HandleHitResult(IDamageable target, HitZone zone, float multiplier, Vector3 point, Vector3 normal)
        {
            bool allowTeamHit = networkCombat != null && networkCombat.AllowFriendlyFire;
            if (!target.IsAlive || (!allowTeamHit && target.Team == ownerTeam)) return;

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