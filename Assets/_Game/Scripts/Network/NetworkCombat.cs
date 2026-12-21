using System.Collections.Generic;
using Faultline.Core;
using Faultline.Player;
using Faultline.Weapons;
using Mirror;
using UnityEngine;

namespace Faultline.Network
{
    public class NetworkCombat : NetworkBehaviour
    {
        [Header("Weapon & Hit Detection")]
        [SerializeField] private WeaponData activeWeaponData;
        [SerializeField] private LayerMask hitMask = ~0;
        [SerializeField] private bool allowFriendlyFire = true;

        [Header("Server Validation (Anti-Cheat)")]
        [SerializeField] private Transform serverEyeTransform;
        [SerializeField] private float serverEyeHeightFallback = 1.6f;
        [SerializeField] private float maxOriginDeviation = 1.8f;
        [SerializeField] private float fireRateTolerance = 0.03f;
        [SerializeField] private int maxActiveProjectiles = 64;

        [Header("Client Visuals (Ignored on Dedicated Server)")]
        [SerializeField] private Transform muzzleTransform;
        [SerializeField] private SimpleObjectPool impactPool;
        [SerializeField] private SimpleObjectPool tracerPool;
        [SerializeField] private Color tracerColor = new Color(1f, 0.85f, 0.45f, 1f);

        private struct ActiveProjectile
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public float DistanceTraveled;
            public float MaxRange;
            public float BaseDamage;
            public float GravityScale;
            public float Drag;
            public float Lifetime;
            public float MaxLifetime;
        }

        private readonly RaycastHit[] serverHitBuffer = new RaycastHit[32];
        private readonly List<ActiveProjectile> activeProjectiles = new List<ActiveProjectile>(32);

        private float serverNextFireTime;

        public override void OnStartClient()
        {
            base.OnStartClient();

            if (!isClient) return;

            // Рекомендуется назначать impactPool и tracerPool вручную в инспекторе,
            // чтобы они не указывали на один и тот же SimpleObjectPool.
            if (impactPool == null)
            {
                impactPool = FindFirstObjectByType<SimpleObjectPool>();
            }
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            activeProjectiles.Clear();
        }

        [Command]
        public void CmdRequestFire(Vector3 clientOrigin, Vector3 direction)
        {
            if (activeWeaponData == null) return;
            if (!IsFinite(clientOrigin) || !IsFinite(direction)) return;
            if (direction.sqrMagnitude < 0.0001f) return;

            if (TryGetComponent(out IDamageable selfDamageable) && !selfDamageable.IsAlive)
            {
                return;
            }

            if (Time.time < serverNextFireTime - fireRateTolerance)
            {
                return;
            }

            Vector3 serverEyePos = serverEyeTransform != null
                ? serverEyeTransform.position
                : transform.position + Vector3.up * serverEyeHeightFallback;

            float originDeviationSqr = (clientOrigin - serverEyePos).sqrMagnitude;
            if (originDeviationSqr > maxOriginDeviation * maxOriginDeviation)
            {
                Debug.LogWarning(
                    $"[NetworkCombat] Rejected shot from netId={netId}: origin deviation " +
                    $"{Mathf.Sqrt(originDeviationSqr):F2}m > {maxOriginDeviation:F2}m."
                );
                return;
            }

            serverNextFireTime = Time.time + activeWeaponData.FireInterval;

            Vector3 normalizedDir = direction.normalized;
            float bulletSpeed = Mathf.Max(1f, activeWeaponData.BulletSpeed);
            float maxRange = Mathf.Max(1f, activeWeaponData.Range);
            float gravityScale = activeWeaponData.GravityScale;
            float drag = Mathf.Max(0f, activeWeaponData.Drag);
            float maxLifetime = Mathf.Max(0.1f, activeWeaponData.ProjectileMaxLifetime);
            float baseDamage = activeWeaponData.BaseDamage;

            // Этап 1: мгновенный хитскан на дистанцию первого физического тика (~25-30 м при 1250-1500 м/с и 50Hz)
            float hitscanDist = Mathf.Min(bulletSpeed * Time.fixedDeltaTime, maxRange);

            if (ServerRaycastSegment(clientOrigin, normalizedDir, hitscanDist, out RaycastHit firstHit))
            {
                ServerProcessHit(firstHit, baseDamage);
                RpcSpawnImpact(firstHit.point, firstHit.normal);
                RpcSpawnTracer(
                    clientOrigin,
                    normalizedDir,
                    bulletSpeed,
                    gravityScale,
                    drag,
                    maxRange,
                    maxLifetime,
                    firstHit.point,
                    true
                );
                return;
            }

            // Если дальность оружия уложилась в первый тик — виртуальный снаряд не нужен
            if (hitscanDist >= maxRange)
            {
                Vector3 endPoint = clientOrigin + normalizedDir * maxRange;
                RpcSpawnTracer(
                    clientOrigin,
                    normalizedDir,
                    bulletSpeed,
                    gravityScale,
                    drag,
                    maxRange,
                    maxLifetime,
                    endPoint,
                    true
                );
                return;
            }

            // Этап 2: спавн серверного виртуального снаряда без Rigidbody в конце первого луча
            if (activeProjectiles.Count >= maxActiveProjectiles)
            {
                activeProjectiles.RemoveAt(0);
            }

            Vector3 stageTwoStart = clientOrigin + normalizedDir * hitscanDist;
            activeProjectiles.Add(new ActiveProjectile
            {
                Position = stageTwoStart,
                Velocity = normalizedDir * bulletSpeed,
                DistanceTraveled = hitscanDist,
                MaxRange = maxRange,
                BaseDamage = baseDamage,
                GravityScale = gravityScale,
                Drag = drag,
                Lifetime = Time.fixedDeltaTime,
                MaxLifetime = maxLifetime
            });

            RpcSpawnTracer(
                clientOrigin,
                normalizedDir,
                bulletSpeed,
                gravityScale,
                drag,
                maxRange,
                maxLifetime,
                Vector3.zero,
                false
            );
        }

        private void FixedUpdate()
        {
            if (!isServer || activeProjectiles.Count == 0) return;

            float dt = Time.fixedDeltaTime;
            Vector3 gravity = Physics.gravity;

            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                ActiveProjectile proj = activeProjectiles[i];
                Vector3 prevPos = proj.Position;

                proj.Velocity += gravity * (proj.GravityScale * dt);
                if (proj.Drag > 0f)
                {
                    proj.Velocity *= Mathf.Exp(-proj.Drag * dt);
                }

                Vector3 delta = proj.Velocity * dt;
                float rawStepDist = delta.magnitude;

                if (rawStepDist <= 0.0001f)
                {
                    SwapRemoveProjectileAt(i);
                    continue;
                }

                float remainingRange = proj.MaxRange - proj.DistanceTraveled;
                bool reachedMaxRange = rawStepDist >= remainingRange;
                float stepDist = reachedMaxRange ? remainingRange : rawStepDist;
                Vector3 stepDir = delta / rawStepDist;

                if (ServerRaycastSegment(prevPos, stepDir, stepDist, out RaycastHit hit))
                {
                    ServerProcessHit(hit, proj.BaseDamage);
                    RpcSpawnImpact(hit.point, hit.normal);
                    SwapRemoveProjectileAt(i);
                    continue;
                }

                proj.Position = prevPos + stepDir * stepDist;
                proj.DistanceTraveled += stepDist;
                proj.Lifetime += dt;

                if (reachedMaxRange || proj.Lifetime >= proj.MaxLifetime)
                {
                    SwapRemoveProjectileAt(i);
                }
                else
                {
                    activeProjectiles[i] = proj;
                }
            }
        }

        [Server]
        private void SwapRemoveProjectileAt(int index)
        {
            int lastIndex = activeProjectiles.Count - 1;
            if (index != lastIndex)
            {
                activeProjectiles[index] = activeProjectiles[lastIndex];
            }
            activeProjectiles.RemoveAt(lastIndex);
        }

        [Server]
        private bool ServerRaycastSegment(Vector3 origin, Vector3 direction, float distance, out RaycastHit closestHit)
        {
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                direction,
                serverHitBuffer,
                distance,
                hitMask,
                QueryTriggerInteraction.Ignore
            );

            int closestIndex = -1;
            float closestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                if (serverHitBuffer[i].transform.IsChildOf(transform)) continue;

                if (serverHitBuffer[i].distance < closestDist)
                {
                    closestDist = serverHitBuffer[i].distance;
                    closestIndex = i;
                }
            }

            if (closestIndex < 0)
            {
                closestHit = default;
                return false;
            }

            closestHit = serverHitBuffer[closestIndex];
            return true;
        }

        [Server]
        private void ServerProcessHit(RaycastHit hit, float baseDamage)
        {
            if (hit.collider.TryGetComponent(out Hitbox hitbox) && hitbox.Target != null)
            {
                ServerApplyDamage(hitbox.Target, hitbox.Zone, hitbox.Multiplier, baseDamage, hit.point, hit.normal);
            }
            else if (hit.collider.TryGetComponent(out IDamageable damageable))
            {
                ServerApplyDamage(damageable, HitZone.Body, 1f, baseDamage, hit.point, hit.normal);
            }
        }

        [Server]
        private void ServerApplyDamage(
            IDamageable target,
            HitZone zone,
            float multiplier,
            float baseDamage,
            Vector3 point,
            Vector3 normal)
        {
            if (!target.IsAlive) return;

            if (!allowFriendlyFire &&
                TryGetComponent(out NetworkPlayerSetup mySetup) &&
                target.Team == mySetup.Team)
            {
                return;
            }

            DamageInfo info = new DamageInfo
            {
                Amount = baseDamage * multiplier,
                Zone = zone,
                HitPoint = point,
                HitNormal = normal,
                AttackerNetId = netId
            };

            target.TakeDamage(info);
        }

        [ClientRpc]
        private void RpcSpawnImpact(Vector3 point, Vector3 normal)
        {
            if (!isClient || impactPool == null) return;

            GameObject obj = impactPool.Spawn(point + normal * 0.01f, Quaternion.LookRotation(normal));
            if (obj != null && obj.TryGetComponent(out PooledImpact pooled))
            {
                pooled.Initialize(impactPool);
            }
        }

        [ClientRpc]
        private void RpcSpawnTracer(
            Vector3 flightOrigin,
            Vector3 direction,
            float speed,
            float gravityScale,
            float drag,
            float maxRange,
            float maxLifetime,
            Vector3 instantHitPoint,
            bool hasInstantHit)
        {
            if (!isClient || tracerPool == null) return;

            Vector3 visualMuzzlePos = muzzleTransform != null ? muzzleTransform.position : flightOrigin;
            Vector3 visualOffset = visualMuzzlePos - flightOrigin;

            GameObject obj = tracerPool.Spawn(visualMuzzlePos, Quaternion.LookRotation(direction));
            if (obj != null && obj.TryGetComponent(out BulletTracer tracer))
            {
                tracer.InitializeBallistic(
                    tracerPool,
                    flightOrigin,
                    visualOffset,
                    direction * speed,
                    gravityScale,
                    drag,
                    maxRange,
                    maxLifetime,
                    tracerColor,
                    hitMask,
                    transform,
                    hasInstantHit,
                    instantHitPoint
                );
            }
        }

        private static bool IsFinite(Vector3 v)
        {
            return float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);
        }
    }
}