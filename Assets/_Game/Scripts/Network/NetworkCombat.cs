using System;
using System.Collections.Generic;
using Faultline.Core;
using Faultline.Player;
using Faultline.UI;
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

        [Header("Ballistics Defaults")]
        [SerializeField] private float defaultBulletSpeed = 1250f;
        [SerializeField] private float maxHitscanDistance = 25f;
        [SerializeField] private float minEffectiveRange = 350f;
        [SerializeField] private float defaultMaxProjectileLifetime = 5f;

        [Header("Server Validation (Anti-Cheat)")]
        [SerializeField] private Transform serverEyeTransform;
        [SerializeField] private float serverEyeHeightFallback = 1.6f;
        [SerializeField] private float maxOriginDeviation = 1.8f;
        [SerializeField] private float fireRateTolerance = 0.03f;
        [SerializeField] private int maxActiveProjectiles = 128;

        [Header("Client Visuals (Ignored on Dedicated Server)")]
        [SerializeField] private Transform muzzleTransform;
        [SerializeField] private SimpleObjectPool impactPool;
        [SerializeField] private SimpleObjectPool tracerPool;
        [SerializeField] private Color tracerColor = new Color(1f, 0.85f, 0.45f, 1f);

        public WeaponData ActiveWeaponData => activeWeaponData;
        public bool AllowFriendlyFire => allowFriendlyFire;

        private struct ActiveProjectile
        {
            public Vector3 Position;
            public Vector3 Velocity;
            public float DistanceTraveled;
            public float MaxRange;
            public float BaseDamage;
            public float GravityMultiplier;
            public float AirDrag;
            public float Lifetime;
            public float MaxLifetime;
            public LayerMask HitMask;
        }

        private readonly RaycastHit[] serverHitBuffer = new RaycastHit[64];
        private readonly List<ActiveProjectile> activeProjectiles = new List<ActiveProjectile>(32);

        private float serverNextFireTime;
        private DynamicCrosshair cachedCrosshair;

        public override void OnStartServer()
        {
            base.OnStartServer();
            // Гарантируем, что FixedUpdate будет выполняться на сервере, даже если компонент отключили при спавне
            enabled = true;

            if (activeWeaponData == null && TryGetComponent(out WeaponController wc))
            {
                WeaponData slotData = wc.GetSlotData(wc.ActiveSlotIndex);
                if (slotData != null)
                {
                    activeWeaponData = slotData;
                }
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();

            if (!isClient) return;

            ResolveClientPools();
        }

        private void ResolveClientPools()
        {
            if (tracerPool != null && impactPool != null) return;

            SimpleObjectPool[] pools = FindObjectsByType<SimpleObjectPool>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            if (pools == null || pools.Length == 0) return;

            // 1. Точное совпадение имён объектов: TracerPool / ImpactPool
            for (int i = 0; i < pools.Length; i++)
            {
                SimpleObjectPool pool = pools[i];
                if (pool == null) continue;

                if (tracerPool == null &&
                    string.Equals(pool.name, "TracerPool", StringComparison.OrdinalIgnoreCase))
                {
                    tracerPool = pool;
                }
                else if (impactPool == null &&
                    string.Equals(pool.name, "ImpactPool", StringComparison.OrdinalIgnoreCase))
                {
                    impactPool = pool;
                }
            }

            // 2. Поиск по подстроке в имени объекта (на случай префиксов/суффиксов)
            for (int i = 0; i < pools.Length; i++)
            {
                SimpleObjectPool pool = pools[i];
                if (pool == null) continue;

                if (tracerPool == null &&
                    pool != impactPool &&
                    pool.name.IndexOf("tracer", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    tracerPool = pool;
                }
                else if (impactPool == null &&
                    pool != tracerPool &&
                    pool.name.IndexOf("impact", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    impactPool = pool;
                }
            }

            // 3. Запасной вариант для impactPool, если на сцене только один общий пул
            if (impactPool == null)
            {
                for (int i = 0; i < pools.Length; i++)
                {
                    SimpleObjectPool pool = pools[i];
                    if (pool == null || pool == tracerPool) continue;
                    if (pool.name.IndexOf("tracer", StringComparison.OrdinalIgnoreCase) >= 0) continue;

                    impactPool = pool;
                    break;
                }
            }
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            activeProjectiles.Clear();
        }

        [Server]
        public void ServerSetWeaponData(WeaponData weaponData)
        {
            activeWeaponData = weaponData;
        }

        [Command]
        public void CmdSelectWeaponSlot(int slotIndex)
        {
            if (!TryGetComponent(out WeaponController wc)) return;
            WeaponData slotData = wc.GetSlotData(slotIndex);
            if (slotData != null)
            {
                wc.ServerSyncActiveSlotIndex(slotIndex);
                activeWeaponData = slotData;
                serverNextFireTime = 0f;
            }
        }

        [Command]
        public void CmdRequestFire(Vector3 origin, Vector3 direction)
        {
            if (activeWeaponData == null) return;
            if (!IsFinite(origin) || !IsFinite(direction)) return;
            if (direction.sqrMagnitude < 0.0001f) return;

            if (!enabled)
            {
                enabled = true;
            }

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

            float originDeviationSqr = (origin - serverEyePos).sqrMagnitude;
            if (originDeviationSqr > maxOriginDeviation * maxOriginDeviation)
            {
                Debug.LogWarning(
                    $"[NetworkCombat] Rejected shot from netId={netId}: origin deviation " +
                    $"{Mathf.Sqrt(originDeviationSqr):F2}m > {maxOriginDeviation:F2}m."
                );
                return;
            }

            serverNextFireTime = Time.time + activeWeaponData.FireInterval;

            Vector3 baseDir = direction.normalized;
            float bulletSpeed = activeWeaponData.BulletSpeed >= 50f
                ? activeWeaponData.BulletSpeed
                : Mathf.Max(50f, defaultBulletSpeed);
            float maxRange = Mathf.Max(minEffectiveRange, activeWeaponData.Range);
            float gravityMultiplier = Mathf.Max(0f, activeWeaponData.GravityMultiplier);
            float airDrag = Mathf.Max(0f, activeWeaponData.AirDrag);

            // Гарантируем время жизни достаточное для пролёта 350+ метров без преждевременного удаления
            float minLifetimeForRange = (maxRange / bulletSpeed) * 3f;
            float maxLifetime = Mathf.Max(
                defaultMaxProjectileLifetime,
                activeWeaponData.ProjectileMaxLifetime,
                minLifetimeForRange
            );
            float baseDamage = activeWeaponData.BaseDamage;
            LayerMask shotHitMask = hitMask;

            // Этап 1: мгновенный хитскан ограничен дистанцией первого физического тика и maxHitscanDistance (25 м)
            float stageOneLimit = maxHitscanDistance > 0f ? maxHitscanDistance : float.MaxValue;
            float hitscanDist = Mathf.Min(stageOneLimit, bulletSpeed * Time.fixedDeltaTime, maxRange);
            float stageOneElapsed = bulletSpeed > 0.0001f ? hitscanDist / bulletSpeed : Time.fixedDeltaTime;

            int pellets = Mathf.Max(1, activeWeaponData.PelletsPerShot);
            float spreadAngle = activeWeaponData.SpreadAngle;

            bool anyInstantTargetHit = false;
            bool anyInstantHeadshot = false;
            bool anyInstantKill = false;

            for (int p = 0; p < pellets; p++)
            {
                Vector3 pelletDir = WeaponBase.ApplySpread(baseDir, spreadAngle);

                if (ServerRaycastSegment(origin, pelletDir, hitscanDist, shotHitMask, out RaycastHit firstHit))
                {
                    if (ServerProcessHit(firstHit, baseDamage, out HitZone hitZone, out bool isKill, notifyClientImmediately: pellets == 1))
                    {
                        anyInstantTargetHit = true;
                        if (hitZone == HitZone.Head) anyInstantHeadshot = true;
                        if (isKill) anyInstantKill = true;
                    }

                    RpcSpawnImpact(firstHit.point, firstHit.normal);
                    RpcSpawnTracer(
                        origin,
                        pelletDir,
                        bulletSpeed,
                        gravityMultiplier,
                        airDrag,
                        maxRange,
                        maxLifetime,
                        firstHit.point,
                        true
                    );
                    continue;
                }

                // Если дальность оружия уложилась в первый тик — виртуальный снаряд не создаём
                if (hitscanDist >= maxRange)
                {
                    Vector3 endPoint = origin + pelletDir * maxRange;
                    RpcSpawnTracer(
                        origin,
                        pelletDir,
                        bulletSpeed,
                        gravityMultiplier,
                        airDrag,
                        maxRange,
                        maxLifetime,
                        endPoint,
                        true
                    );
                    continue;
                }

                // Этап 2: виртуальный снаряд без Rigidbody на дистанцию свыше первого тика / 25 м
                if (activeProjectiles.Count >= maxActiveProjectiles)
                {
                    activeProjectiles.RemoveAt(0);
                }

                Vector3 stageTwoStart = origin + pelletDir * hitscanDist;
                activeProjectiles.Add(new ActiveProjectile
                {
                    Position = stageTwoStart,
                    Velocity = pelletDir * bulletSpeed,
                    DistanceTraveled = hitscanDist,
                    MaxRange = maxRange,
                    BaseDamage = baseDamage,
                    GravityMultiplier = gravityMultiplier,
                    AirDrag = airDrag,
                    Lifetime = stageOneElapsed,
                    MaxLifetime = maxLifetime,
                    HitMask = shotHitMask
                });

                RpcSpawnTracer(
                    origin,
                    pelletDir,
                    bulletSpeed,
                    gravityMultiplier,
                    airDrag,
                    maxRange,
                    maxLifetime,
                    Vector3.zero,
                    false
                );
            }

            if (pellets > 1 && anyInstantTargetHit && connectionToClient != null)
            {
                TargetNotifyHit(connectionToClient, anyInstantHeadshot ? HitZone.Head : HitZone.Body, anyInstantKill);
            }
        }

        private void FixedUpdate()
        {
            if (!isServer || activeProjectiles.Count == 0) return;

            float dt = Time.fixedDeltaTime;
            Vector3 gravity = Physics.gravity;

            for (int i = activeProjectiles.Count - 1; i >= 0; i--)
            {
                ActiveProjectile proj = activeProjectiles[i];
                float remainingRange = proj.MaxRange - proj.DistanceTraveled;
                if (remainingRange <= 0.0001f || proj.Lifetime >= proj.MaxLifetime)
                {
                    SwapRemoveProjectileAt(i);
                    continue;
                }

                Vector3 prevPos = proj.Position;

                proj.Velocity += gravity * (proj.GravityMultiplier * dt);

                float speed = proj.Velocity.magnitude;
                if (proj.AirDrag > 0f && speed > 0.0001f)
                {
                    proj.Velocity /= (1f + proj.AirDrag * speed * dt);
                }

                Vector3 currentPos = prevPos + proj.Velocity * dt;
                float rawStepDist = Vector3.Distance(prevPos, currentPos);

                if (rawStepDist <= 0.0001f)
                {
                    SwapRemoveProjectileAt(i);
                    continue;
                }

                bool reachedMaxRange = rawStepDist >= remainingRange;
                if (reachedMaxRange)
                {
                    currentPos = prevPos + (currentPos - prevPos).normalized * remainingRange;
                }

                Vector3 stepDelta = currentPos - prevPos;
                float stepDist = stepDelta.magnitude;
                Vector3 stepDir = stepDist > 0.0001f ? stepDelta / stepDist : proj.Velocity.normalized;

                if (ServerRaycastSegment(prevPos, stepDir, stepDist, proj.HitMask, out RaycastHit hit))
                {
                    ServerProcessHit(hit, proj.BaseDamage, out _, out _, notifyClientImmediately: true);
                    RpcSpawnImpact(hit.point, hit.normal);
                    SwapRemoveProjectileAt(i);
                    continue;
                }

                proj.Position = currentPos;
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
        private bool ServerRaycastSegment(Vector3 origin, Vector3 direction, float distance, LayerMask mask, out RaycastHit closestHit)
        {
            if (distance <= 0.0001f || direction.sqrMagnitude <= 0.0001f)
            {
                closestHit = default;
                return false;
            }

            int hitCount = Physics.RaycastNonAlloc(
                origin,
                direction.normalized,
                serverHitBuffer,
                distance,
                mask,
                QueryTriggerInteraction.Ignore
            );

            int closestIndex = -1;
            float closestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = serverHitBuffer[i].transform;
                if (hitTransform == null || hitTransform.IsChildOf(transform)) continue;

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
        private bool ServerProcessHit(RaycastHit hit, float baseDamage, out HitZone hitZone, out bool isKill, bool notifyClientImmediately = true)
        {
            hitZone = HitZone.Body;
            isKill = false;

            if (hit.collider == null || IsIgnoredTargetCollider(hit.collider))
            {
                return false;
            }

            // Строгая проверка: хитбокс должен находиться на самом коллайдере (без подъёма к родителю на декоративные щиты/подставки)
            if (hit.collider.TryGetComponent(out Hitbox hitbox) && hitbox.Target != null)
            {
                hitZone = hitbox.Zone;
                return ServerApplyDamage(hitbox.Target, hitbox.Zone, hitbox.Multiplier, baseDamage, hit.point, hit.normal, out isKill, notifyClientImmediately);
            }

            // Прямой IDamageable (например, капсула NetworkPlayer без отдельного Hitbox)
            if (hit.collider.TryGetComponent(out IDamageable directDamageable))
            {
                return ServerApplyDamage(directDamageable, HitZone.Body, 1f, baseDamage, hit.point, hit.normal, out isKill, notifyClientImmediately);
            }

            return false;
        }

        private static bool IsIgnoredTargetCollider(Collider col)
        {
            string objName = col.gameObject.name;
            return objName.StartsWith("DropGrid_", StringComparison.OrdinalIgnoreCase)
                || objName.Equals("Target_DropGrid", StringComparison.OrdinalIgnoreCase)
                || objName.IndexOf("DropGrid", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        [Server]
        private bool ServerApplyDamage(
            IDamageable target,
            HitZone zone,
            float multiplier,
            float baseDamage,
            Vector3 point,
            Vector3 normal,
            out bool isKill,
            bool notifyClientImmediately = true)
        {
            isKill = false;
            if (!target.IsAlive) return false;

            if (!allowFriendlyFire &&
                TryGetComponent(out NetworkPlayerSetup mySetup) &&
                target.Team == mySetup.Team)
            {
                return false;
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
            isKill = !target.IsAlive;

            if (notifyClientImmediately && connectionToClient != null)
            {
                TargetNotifyHit(connectionToClient, zone, isKill);
            }

            return true;
        }

        [TargetRpc]
        private void TargetNotifyHit(NetworkConnectionToClient target, HitZone zone, bool isKill)
        {
            if (!isClient) return;

            DynamicCrosshair crosshair = ResolveActiveCrosshair();
            if (crosshair != null)
            {
                crosshair.ShowHitmarker(zone == HitZone.Head, isKill);
            }
        }

        private DynamicCrosshair ResolveActiveCrosshair()
        {
            if (IsCrosshairUsable(cachedCrosshair))
            {
                return cachedCrosshair;
            }

            DynamicCrosshair first = FindFirstObjectByType<DynamicCrosshair>();
            if (IsCrosshairUsable(first))
            {
                cachedCrosshair = first;
                return cachedCrosshair;
            }

            DynamicCrosshair[] all = FindObjectsByType<DynamicCrosshair>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < all.Length; i++)
            {
                if (IsCrosshairUsable(all[i]))
                {
                    cachedCrosshair = all[i];
                    return cachedCrosshair;
                }
            }

            // Fallback: если на сцене есть объект Crosshair без компонента DynamicCrosshair (например, TestRange)
            Canvas[] canvases = FindObjectsByType<Canvas>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

            Canvas bestCanvas = null;
            int bestOrder = int.MinValue;

            for (int i = 0; i < canvases.Length; i++)
            {
                Canvas c = canvases[i];
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;

                Transform existingCrosshair = FindChildRecursive(c.transform, "Crosshair");
                if (existingCrosshair != null)
                {
                    DynamicCrosshair attached = existingCrosshair.GetComponent<DynamicCrosshair>();
                    if (attached == null)
                    {
                        attached = existingCrosshair.gameObject.AddComponent<DynamicCrosshair>();
                    }
                    cachedCrosshair = attached;
                    return cachedCrosshair;
                }

                if (c.isRootCanvas && c.sortingOrder >= bestOrder)
                {
                    bestOrder = c.sortingOrder;
                    bestCanvas = c;
                }
            }

            if (bestCanvas != null)
            {
                GameObject fallbackGo = new GameObject("RuntimeDynamicCrosshair", typeof(RectTransform), typeof(DynamicCrosshair));
                fallbackGo.transform.SetParent(bestCanvas.transform, false);
                RectTransform rt = fallbackGo.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = Vector2.zero;

                cachedCrosshair = fallbackGo.GetComponent<DynamicCrosshair>();
                return cachedCrosshair;
            }

            cachedCrosshair = first;
            return cachedCrosshair;
        }

        private static Transform FindChildRecursive(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (string.Equals(child.name, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    return child;
                }

                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null) return nested;
            }

            return null;
        }

        private static bool IsCrosshairUsable(DynamicCrosshair crosshair)
        {
            if (crosshair == null || !crosshair.gameObject.activeInHierarchy) return false;

            Canvas canvas = crosshair.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                return canvas.gameObject.activeInHierarchy && canvas.enabled;
            }

            return true;
        }

        [ClientRpc]
        private void RpcSpawnImpact(Vector3 point, Vector3 normal)
        {
            if (!isClient || impactPool == null) return;

            Quaternion rot = normal.sqrMagnitude > 0.0001f
                ? Quaternion.LookRotation(normal)
                : Quaternion.identity;

            GameObject obj = impactPool.Spawn(point + normal * 0.01f, rot);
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
            float gravityMultiplier,
            float airDrag,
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
                    gravityMultiplier,
                    airDrag,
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