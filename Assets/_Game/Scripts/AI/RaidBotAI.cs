using System;
using System.Collections;
using Faultline.Core;
using Faultline.Inventory;
using Faultline.Player;
using Faultline.Weapons;
using Mirror;
using UnityEngine;
using UnityEngine.AI;

namespace Faultline.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(PlayerHealth))]
    public class RaidBotAI : NetworkBehaviour
    {
        public enum BotState
        {
            Patrol,
            Alert,
            Combat
        }

        [Header("Navigation & Speeds")]
        [SerializeField] private float patrolRadius = 15f;
        [SerializeField] private float patrolMinWait = 4f;
        [SerializeField] private float patrolMaxWait = 6f;
        [SerializeField] private float patrolSpeed = 2.8f;
        [SerializeField] private float alertSpeed = 4.8f;
        [SerializeField] private float alertHoldDuration = 4f;
        [SerializeField] private float navMeshSampleDistance = 4f;

        [Header("Perception & Combat")]
        [SerializeField] private float scanInterval = 0.25f;
        [SerializeField] private float detectionRange = 45f;
        [SerializeField] private float preferredMinDistance = 12f;
        [SerializeField] private float preferredMaxDistance = 22f;
        [SerializeField] private float turnSpeed = 8f;
        [SerializeField] private float maxFireAngle = 25f;
        [SerializeField] private float targetAimHeight = 1.4f;
        [SerializeField] private LayerMask wallMask = ~0;
        [SerializeField] private LayerMask shotHitMask = ~0;

        [Header("Weapon Settings")]
        [SerializeField] private Transform eyePoint;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private float eyeHeightFallback = 1.6f;
        [SerializeField] private float bulletDamage = 18f;
        [SerializeField] private int burstCount = 3;
        [SerializeField] private float burstShotInterval = 0.13f;
        [SerializeField] private float burstPause = 1.1f;
        [SerializeField] private float spreadAngle = 3.5f;

        [Header("Death & Loot")]
        [SerializeField] private GameObject lootDropPrefab;
        [SerializeField] private int minLootItems = 2;
        [SerializeField] private int maxLootItems = 3;
        [SerializeField] private float corpseDestroyDelay = 3f;

        [Header("Client Visuals")]
        [SerializeField] private SimpleObjectPool impactPool;
        [SerializeField] private SimpleObjectPool tracerPool;
        [SerializeField] private Color tracerColor = new Color(1f, 0.72f, 0.35f, 1f);
        [SerializeField] private float tracerSpeed = 850f;

        public BotState CurrentState => currentState;
        public event Action<RaidBotAI> OnBotDied;

        private readonly RaycastHit[] hitBuffer = new RaycastHit[32];

        private NavMeshAgent agent;
        private PlayerHealth playerHealth;
        private Collider[] cachedColliders;

        private BotState currentState = BotState.Patrol;
        private PlayerHealth currentTarget;
        private Vector3 alertPosition;
        private Vector3 lastKnownTargetPos;
        private bool hasLineOfSight;
        private bool isDead;

        private float nextPatrolPickTime;
        private float nextScanTime;
        private float alertArrivedTime = -1f;
        private float nextShotTime;
        private int shotsFiredInBurst;

        private Coroutine destroyCoroutine;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            playerHealth = GetComponent<PlayerHealth>();
            cachedColliders = GetComponentsInChildren<Collider>(true);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();

            isDead = false;
            currentState = BotState.Patrol;
            currentTarget = null;
            shotsFiredInBurst = 0;
            alertArrivedTime = -1f;
            nextScanTime = Time.time + UnityEngine.Random.Range(0f, scanInterval);
            nextPatrolPickTime = Time.time + 0.25f;

            if (agent != null)
            {
                agent.enabled = true;
                agent.speed = patrolSpeed;
                agent.stoppingDistance = 0.5f;
                agent.updateRotation = true;

                if (!agent.isOnNavMesh &&
                    NavMesh.SamplePosition(transform.position, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
                {
                    agent.Warp(hit.position);
                }
            }

            if (playerHealth != null)
            {
                playerHealth.OnDamaged += HandleServerDamaged;
                playerHealth.OnDied += HandleServerDied;
            }
        }

        public override void OnStopServer()
        {
            base.OnStopServer();

            if (playerHealth != null)
            {
                playerHealth.OnDamaged -= HandleServerDamaged;
                playerHealth.OnDied -= HandleServerDied;
            }

            if (destroyCoroutine != null)
            {
                StopCoroutine(destroyCoroutine);
                destroyCoroutine = null;
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();

            if (!isServer && agent != null)
            {
                // На клиентах движением управляет сервер/NetworkTransform
                agent.enabled = false;
            }

            if (isClient)
            {
                ResolveClientPools();
            }
        }

        private void Update()
        {
            if (!isServer || isDead) return;

            if (Time.time >= nextScanTime)
            {
                nextScanTime = Time.time + scanInterval;
                ScanForTargets();
            }

            switch (currentState)
            {
                case BotState.Patrol:
                    UpdatePatrol();
                    break;
                case BotState.Alert:
                    UpdateAlert();
                    break;
                case BotState.Combat:
                    UpdateCombat();
                    break;
            }
        }

        [Server]
        public void AlertToPosition(Vector3 pos)
        {
            if (!isServer || isDead) return;

            // Не срываем активный бой, если бот уже видит свою цель
            if (currentState == BotState.Combat && currentTarget != null && currentTarget.IsAlive && hasLineOfSight)
            {
                return;
            }

            alertPosition = SampleNavMeshOrFallback(pos);
            alertArrivedTime = -1f;
            currentState = BotState.Alert;

            SetAgentMovement(alertSpeed, true, alertPosition, 1f);
        }

        private void HandleServerDamaged(DamageInfo info)
        {
            if (!isServer || isDead) return;

            Vector3 threatPos;
            if (info.AttackerNetId != 0 &&
                NetworkServer.spawned.TryGetValue(info.AttackerNetId, out NetworkIdentity attackerIdentity) &&
                attackerIdentity != null)
            {
                threatPos = attackerIdentity.transform.position;
            }
            else
            {
                Vector3 fallbackDir = info.HitNormal.sqrMagnitude > 0.0001f ? info.HitNormal.normalized : transform.forward;
                threatPos = info.HitPoint + fallbackDir * 12f;
            }

            AlertToPosition(threatPos);
        }

        private void HandleServerDied()
        {
            if (!isServer || isDead) return;
            isDead = true;

            // Защита от авто-респавна, если на префабе бота забыли выключить autoRespawnForTesting
            if (playerHealth != null)
            {
                playerHealth.CancelInvoke(nameof(PlayerHealth.ResetHealth));
            }

            if (agent != null)
            {
                if (agent.isActiveAndEnabled && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }

                agent.enabled = false;
            }

            DisableColliders();
            RpcDisableCollidersOnDeath();

            SpawnLootContainer();
            OnBotDied?.Invoke(this);

            destroyCoroutine = StartCoroutine(DestroyAfterDelay());
        }

        private IEnumerator DestroyAfterDelay()
        {
            yield return new WaitForSeconds(Mathf.Max(0f, corpseDestroyDelay));
            destroyCoroutine = null;

            if (isServer && gameObject != null)
            {
                NetworkServer.Destroy(gameObject);
            }
        }

        private void DisableColliders()
        {
            if (cachedColliders == null) return;

            for (int i = 0; i < cachedColliders.Length; i++)
            {
                if (cachedColliders[i] != null)
                {
                    cachedColliders[i].enabled = false;
                }
            }
        }

        [ClientRpc]
        private void RpcDisableCollidersOnDeath()
        {
            if (isServer) return;
            DisableColliders();
        }

                private void ScanForTargets()
        {
            Vector3 eyePos = GetEyePosition();
            float bestDistSqr = detectionRange * detectionRange;
            PlayerHealth bestTarget = null;

            foreach (NetworkIdentity identity in NetworkServer.spawned.Values)
            {
                if (identity == null || identity.gameObject == gameObject) continue;
                // Целимся только в реальных игроков (у которых есть NetworkCombat)
                if (!identity.TryGetComponent(out NetworkInventory _)) continue;
                if (!identity.TryGetComponent(out PlayerHealth candidate)) continue;
                if (!candidate.IsAlive) continue;

                Vector3 targetPoint = candidate.transform.position + Vector3.up * 1.25f;
                float distSqr = (targetPoint - eyePos).sqrMagnitude;
                if (distSqr > bestDistSqr) continue;

                if (!HasLineOfSight(eyePos, targetPoint, candidate.transform)) continue;

                bestDistSqr = distSqr;
                bestTarget = candidate;
            }

            if (bestTarget != null)
            {
                currentTarget = bestTarget;
                hasLineOfSight = true;
                lastKnownTargetPos = bestTarget.transform.position;

                if (currentState != BotState.Combat)
                {
                    currentState = BotState.Combat;
                    shotsFiredInBurst = 0;
                    nextShotTime = Mathf.Max(nextShotTime, Time.time + 0.35f);
                }
                return;
            }

            hasLineOfSight = false;

            if (currentState == BotState.Combat)
            {
                if (currentTarget != null && currentTarget.IsAlive)
                {
                    currentState = BotState.Alert;
                    alertPosition = SampleNavMeshOrFallback(lastKnownTargetPos);
                    alertArrivedTime = -1f;
                    shotsFiredInBurst = 0;
                    SetAgentMovement(alertSpeed, true, alertPosition, 1f);
                }
                else
                {
                    currentTarget = null;
                    shotsFiredInBurst = 0;
                    EnterPatrol();
                }
            }
        }

        private void UpdatePatrol()
        {
            if (Time.time < nextPatrolPickTime) return;

            nextPatrolPickTime = Time.time + UnityEngine.Random.Range(patrolMinWait, patrolMaxWait);

            Vector2 circle = UnityEngine.Random.insideUnitCircle * patrolRadius;
            Vector3 randomPoint = transform.position + new Vector3(circle.x, 0f, circle.y);

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas))
            {
                SetAgentMovement(patrolSpeed, true, hit.position, 0.5f);
            }
        }

        private void UpdateAlert()
        {
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
            {
                EnterPatrol();
                return;
            }

            if (agent.speed != alertSpeed)
            {
                agent.speed = alertSpeed;
            }

            if (agent.pathPending) return;

            if (agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 1.25f))
            {
                if (alertArrivedTime < 0f)
                {
                    alertArrivedTime = Time.time;
                    agent.isStopped = true;
                }
                else if (Time.time - alertArrivedTime >= alertHoldDuration)
                {
                    EnterPatrol();
                }
            }
        }

        private void UpdateCombat()
        {
            if (currentTarget == null || !currentTarget.IsAlive)
            {
                currentTarget = null;
                shotsFiredInBurst = 0;
                EnterPatrol();
                return;
            }

            Vector3 targetPos = currentTarget.transform.position;
            Vector3 toTargetFlat = targetPos - transform.position;
            toTargetFlat.y = 0f;

            float distance = toTargetFlat.magnitude;

            // Удержание дистанции 12–22 м
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
            {
                agent.updateRotation = false;

                if (distance > preferredMaxDistance)
                {
                    Vector3 desired = targetPos - toTargetFlat.normalized * (preferredMaxDistance - 2f);
                    SetAgentMovement(alertSpeed, true, SampleNavMeshOrFallback(desired), 0.5f);
                }
                else if (distance < preferredMinDistance && distance > 0.01f)
                {
                    Vector3 retreatPoint = transform.position - toTargetFlat.normalized * (preferredMinDistance - distance + 3f);
                    SetAgentMovement(patrolSpeed, true, SampleNavMeshOrFallback(retreatPoint), 0.5f);
                }
                else
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                }
            }

            // Плавный поворот к цели
            if (toTargetFlat.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toTargetFlat.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSpeed * Time.deltaTime);

                if (hasLineOfSight &&
                    Time.time >= nextShotTime &&
                    Vector3.Angle(transform.forward, toTargetFlat.normalized) <= maxFireAngle)
                {
                    FireBurstShot();
                }
            }
        }

        private void EnterPatrol()
        {
            currentState = BotState.Patrol;
            alertArrivedTime = -1f;
            shotsFiredInBurst = 0;

            if (agent != null && agent.isActiveAndEnabled)
            {
                agent.speed = patrolSpeed;
                agent.updateRotation = true;
            }

            nextPatrolPickTime = Time.time + UnityEngine.Random.Range(0.5f, 1.5f);
        }

        private void SetAgentMovement(float speed, bool allowMove, Vector3 destination, float stoppingDistance)
        {
            if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

            agent.speed = speed;
            agent.stoppingDistance = stoppingDistance;
            agent.isStopped = !allowMove;

            if (allowMove)
            {
                agent.SetDestination(destination);
            }
        }

                private void FireBurstShot()
        {
            Vector3 origin = GetEyePosition();

            // Берём реальный физический центр коллайдера игрока, а не смещение на глаз
            Vector3 aimPoint = currentTarget.transform.position + Vector3.up * 1.0f;
            if (currentTarget.TryGetComponent(out Collider targetCol))
            {
                aimPoint = targetCol.bounds.center;
            }

            Vector3 baseDir = (aimPoint - origin).normalized;
            Vector3 shotDir = ApplySpread(baseDir, spreadAngle);

            bool didHit = ServerRaycastShot(origin, shotDir, detectionRange, out RaycastHit hit);
            Vector3 endPoint = didHit ? hit.point : origin + shotDir * detectionRange;

            if (didHit)
            {
                ServerProcessHit(hit);
            }

            RpcBotFire(origin, endPoint, didHit);

            shotsFiredInBurst++;
            if (shotsFiredInBurst >= Mathf.Max(1, burstCount))
            {
                shotsFiredInBurst = 0;
                nextShotTime = Time.time + burstPause;
            }
            else
            {
                nextShotTime = Time.time + burstShotInterval;
            }
        }


        private bool ServerRaycastShot(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit closestHit)
        {
            int hitCount = Physics.RaycastNonAlloc(
                origin,
                direction,
                hitBuffer,
                maxDistance,
                shotHitMask,
                QueryTriggerInteraction.Ignore
            );

            int closestIndex = -1;
            float closestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = hitBuffer[i].transform;
                if (hitTransform == null || hitTransform.IsChildOf(transform)) continue;

                if (hitBuffer[i].distance < closestDist)
                {
                    closestDist = hitBuffer[i].distance;
                    closestIndex = i;
                }
            }

            if (closestIndex < 0)
            {
                closestHit = default;
                return false;
            }

            closestHit = hitBuffer[closestIndex];
            return true;
        }

        private void ServerProcessHit(RaycastHit hit)
        {
            if (hit.collider == null) return;

            if (hit.collider.TryGetComponent(out Hitbox hitbox) && hitbox.Target != null)
            {
                ApplyDamage(hitbox.Target, hitbox.Zone, hitbox.Multiplier, hit.point, hit.normal);
                return;
            }

            if (hit.collider.TryGetComponent(out IDamageable directDamageable))
            {
                ApplyDamage(directDamageable, HitZone.Body, 1f, hit.point, hit.normal);
            }
        }

        private void ApplyDamage(IDamageable target, HitZone zone, float multiplier, Vector3 point, Vector3 normal)
        {
            if (!target.IsAlive || target.Team == playerHealth.Team) return;

            DamageInfo info = new DamageInfo
            {
                Amount = bulletDamage * multiplier,
                Zone = zone,
                HitPoint = point,
                HitNormal = normal,
                AttackerNetId = netId
            };

            target.TakeDamage(info);
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 targetPoint, Transform targetRoot)
        {
            if (!Physics.Linecast(origin, targetPoint, out RaycastHit hit, wallMask, QueryTriggerInteraction.Ignore))
            {
                return true;
            }

            if (hit.transform == null) return true;
            return hit.transform.IsChildOf(transform) || hit.transform.IsChildOf(targetRoot);
        }

        private void SpawnLootContainer()
        {
            if (lootDropPrefab == null) return;

            Vector3 spawnPos = transform.position + transform.right * 0.6f + Vector3.up * 0.25f;
            if (Physics.Raycast(spawnPos + Vector3.up * 1f, Vector3.down, out RaycastHit groundHit, 4f, wallMask, QueryTriggerInteraction.Ignore))
            {
                spawnPos = groundHit.point + Vector3.up * 0.05f;
            }

            GameObject lootGo = Instantiate(lootDropPrefab, spawnPos, Quaternion.identity);

            if (lootGo.TryGetComponent(out LootContainer container))
            {
                PopulateLootContainer(container);
            }

            NetworkServer.Spawn(lootGo);
        }

        private void PopulateLootContainer(LootContainer container)
        {
            // Примечание: если ItemDatabase хранит предметы не в Resources/Items,
            // замените эту загрузку прямым обращением к вашему ItemDatabase.
            ItemData[] items = Resources.LoadAll<ItemData>("Items");
            if (items == null || items.Length == 0)
            {
                // Оставляем Items пустым, чтобы LootContainer.OnStartServer() использовал свой possibleLoot
                return;
            }

            container.Items.Clear();

            int minCount = Mathf.Clamp(minLootItems, 1, 12);
            int maxCount = Mathf.Clamp(maxLootItems, minCount, 12);
            int count = UnityEngine.Random.Range(minCount, maxCount + 1);

            for (int i = 0; i < count; i++)
            {
                ItemData data = items[UnityEngine.Random.Range(0, items.Length)];
                if (data == null) continue;

                int stackAmount = data.MaxStack > 1
                    ? UnityEngine.Random.Range(1, Mathf.Min(data.MaxStack, data.ItemType == ItemType.Ammo ? 30 : 3) + 1)
                    : 1;

                container.Items.Add(ItemInstance.Create(data.ItemId, stackAmount));
            }
        }

        [ClientRpc]
        private void RpcBotFire(Vector3 start, Vector3 end, bool hit)
        {
            if (!isClient) return;

            Vector3 delta = end - start;
            float distance = delta.magnitude;
            if (distance < 0.001f) return;

            Vector3 direction = delta / distance;

            if (tracerPool != null)
            {
                Vector3 visualMuzzlePos = muzzlePoint != null ? muzzlePoint.position : start;
                Vector3 visualOffset = visualMuzzlePos - start;
                float speed = Mathf.Max(50f, tracerSpeed);
                float maxLifetime = Mathf.Max(0.25f, distance / speed + 0.25f);

                GameObject tracerObj = tracerPool.Spawn(visualMuzzlePos, Quaternion.LookRotation(direction));
                if (tracerObj != null && tracerObj.TryGetComponent(out BulletTracer tracer))
                {
                    tracer.InitializeBallistic(
                        tracerPool,
                        start,
                        visualOffset,
                        direction * speed,
                        0f,
                        0f,
                        distance,
                        maxLifetime,
                        tracerColor,
                        shotHitMask,
                        transform,
                        true,
                        end
                    );
                }
            }

            if (hit && impactPool != null)
            {
                Vector3 normal = -direction;
                Quaternion rot = Quaternion.LookRotation(normal);
                GameObject impactObj = impactPool.Spawn(end + normal * 0.01f, rot);
                if (impactObj != null && impactObj.TryGetComponent(out PooledImpact pooled))
                {
                    pooled.Initialize(impactPool);
                }
            }
        }

        private void ResolveClientPools()
        {
            if (tracerPool != null && impactPool != null) return;

            SimpleObjectPool[] pools = FindObjectsByType<SimpleObjectPool>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            if (pools == null || pools.Length == 0) return;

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

        private Vector3 GetEyePosition()
        {
            return eyePoint != null
                ? eyePoint.position
                : transform.position + Vector3.up * eyeHeightFallback;
        }

        private Vector3 SampleNavMeshOrFallback(Vector3 position)
        {
            return NavMesh.SamplePosition(position, out NavMeshHit hit, navMeshSampleDistance, NavMesh.AllAreas)
                ? hit.position
                : position;
        }

        private static Vector3 ApplySpread(Vector3 direction, float angleDegrees)
        {
            if (angleDegrees <= 0f) return direction;
            Quaternion spreadRot = Quaternion.Euler(
                UnityEngine.Random.Range(-angleDegrees, angleDegrees),
                UnityEngine.Random.Range(-angleDegrees, angleDegrees),
                0f
            );
            return (spreadRot * direction).normalized;
        }
    }
}