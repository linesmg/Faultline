using Faultline.Core;
using Faultline.Player;
using Faultline.Weapons;
using UnityEngine;

namespace Faultline.Level1
{
    [RequireComponent(typeof(LevelActorMarker), typeof(AudioSource))]
    public class LevelEnemyAI : MonoBehaviour
    {
        [Header("Pro Combat Stats")]
        [SerializeField] private float detectionRange = 25f;
        [SerializeField] private float moveSpeed = 4.6f;
        [SerializeField] private float burstFireRate = 0.13f;
        [SerializeField] private float burstPause = 0.65f;
        [SerializeField] private int shotsPerBurst = 3;
        [SerializeField] private float damagePerShot = 16f;
        [SerializeField] private float aimSpread = 0.028f;
        [SerializeField] private LayerMask visionMask = ~0;

        [Header("Effects")]
        [SerializeField] private SimpleObjectPool tracerPool;

        private LevelActorMarker marker;
        private AudioSource audioSource;
        private AudioClip enemyShotClip;
        private Transform playerTransform;
        private IDamageable playerDamageable;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[8];

        private Vector3 lastKnownPlayerPos;
        private bool hasLastKnownPos;
        private bool isAggro;

        private float nextFireTime;
        private int burstRemaining;
        private float strafeTimer;
        private int strafeDir = 1;
        private float crouchTimer;
        private bool isCrouching;
        private float baseScaleY;

        private void Awake()
        {
            marker = GetComponent<LevelActorMarker>();
            audioSource = GetComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 3f;
            audioSource.maxDistance = 30f;
            audioSource.playOnAwake = false;

            baseScaleY = transform.localScale.y;
            enemyShotClip = GenerateEnemyShotClip();
            strafeDir = Random.value > 0.5f ? 1 : -1;
            burstRemaining = shotsPerBurst;

            marker.OnProvoked += _ => AlertSelfAndAllies();
        }

        public void SetTracerPool(SimpleObjectPool pool)
        {
            tracerPool = pool;
        }

        public void AlertFromAlly(Vector3 targetPos)
        {
            isAggro = true;
            lastKnownPlayerPos = targetPos;
            hasLastKnownPos = true;
        }

        private void AlertSelfAndAllies()
        {
            isAggro = true;
            if (playerTransform != null)
            {
                lastKnownPlayerPos = playerTransform.position;
                hasLastKnownPos = true;
            }

            LevelEnemyAI[] allies = FindObjectsByType<LevelEnemyAI>(FindObjectsSortMode.None);
            foreach (LevelEnemyAI ally in allies)
            {
                if (ally != this && ally != null && ally.isActiveAndEnabled)
                {
                    ally.AlertFromAlly(lastKnownPlayerPos);
                }
            }
        }

        private void Update()
        {
            if (marker == null || !marker.IsAlive || marker.Alignment != ActorAlignment.Enemy) return;

            if (playerTransform == null)
            {
                RigidController player = FindFirstObjectByType<RigidController>();
                if (player != null)
                {
                    playerTransform = player.transform;
                    playerDamageable = player.GetComponent<IDamageable>();
                }
                return;
            }

            if (playerDamageable != null && !playerDamageable.IsAlive) return;

            Vector3 eyePos = transform.position + Vector3.up * 0.55f;
            Vector3 targetPos = playerTransform.position + Vector3.up * 0.35f;
            Vector3 toPlayer = targetPos - eyePos;
            float dist = toPlayer.magnitude;

            bool canSee = dist <= detectionRange && HasLineOfSight(eyePos, toPlayer.normalized, dist);
            if (canSee)
            {
                if (!isAggro) AlertSelfAndAllies();
                lastKnownPlayerPos = playerTransform.position;
                hasLastKnownPos = true;
            }

            if (!isAggro) return;

            Vector3 lookTarget = canSee ? targetPos : (hasLastKnownPos ? lastKnownPlayerPos : targetPos);
            Vector3 flatDir = new Vector3(lookTarget.x - transform.position.x, 0f, lookTarget.z - transform.position.z);
            if (flatDir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDir.normalized), Time.deltaTime * 15f);
            }

            HandleProMovement(flatDir.normalized, dist, canSee);
            HandleTacticalCrouch(canSee);

            if (canSee && Time.time >= nextFireTime)
            {
                ShootAtPlayer(eyePos, toPlayer.normalized);
                burstRemaining--;
                if (burstRemaining <= 0)
                {
                    burstRemaining = shotsPerBurst;
                    nextFireTime = Time.time + burstPause;
                }
                else
                {
                    nextFireTime = Time.time + burstFireRate;
                }
            }
        }

        private void HandleProMovement(Vector3 dirToTarget, float dist, bool canSee)
        {
            Vector3 moveDir = Vector3.zero;

            if (!canSee && hasLastKnownPos)
            {
                moveDir = dirToTarget;
                if (Vector3.Distance(transform.position, lastKnownPlayerPos) < 1.5f)
                {
                    hasLastKnownPos = false;
                }
            }
            else if (canSee)
            {
                strafeTimer -= Time.deltaTime;
                if (strafeTimer <= 0f)
                {
                    strafeDir = -strafeDir;
                    strafeTimer = Random.Range(0.45f, 0.95f);
                }

                moveDir += transform.right * strafeDir;
                if (dist > 7.5f)
                {
                    moveDir += dirToTarget * 0.65f;
                }
                else if (dist < 3.0f)
                {
                    moveDir -= dirToTarget * 0.5f;
                }
            }

            moveDir.y = 0f;
            if (moveDir.sqrMagnitude < 0.01f) return;
            moveDir.Normalize();

            Vector3 origin = transform.position;
            if (!Physics.Raycast(origin, moveDir, 1.1f, visionMask, QueryTriggerInteraction.Ignore))
            {
                transform.position += moveDir * (moveSpeed * Time.deltaTime);
            }
            else
            {
                Vector3 left = Quaternion.Euler(0f, -60f, 0f) * moveDir;
                Vector3 right = Quaternion.Euler(0f, 60f, 0f) * moveDir;

                if (!Physics.Raycast(origin, left, 1.1f, visionMask, QueryTriggerInteraction.Ignore))
                {
                    transform.position += left * (moveSpeed * Time.deltaTime);
                }
                else if (!Physics.Raycast(origin, right, 1.1f, visionMask, QueryTriggerInteraction.Ignore))
                {
                    transform.position += right * (moveSpeed * Time.deltaTime);
                }
                else
                {
                    strafeDir = -strafeDir;
                }
            }
        }

        private void HandleTacticalCrouch(bool canSee)
        {
            if (!canSee)
            {
                isCrouching = false;
            }
            else
            {
                crouchTimer -= Time.deltaTime;
                if (crouchTimer <= 0f)
                {
                    isCrouching = !isCrouching && Random.value > 0.45f;
                    crouchTimer = Random.Range(0.6f, 1.4f);
                }
            }

            Vector3 scale = transform.localScale;
            float targetY = isCrouching ? baseScaleY * 0.65f : baseScaleY;
            scale.y = Mathf.Lerp(scale.y, targetY, Time.deltaTime * 14f);
            transform.localScale = scale;
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 dir, float maxDist)
        {
            int hits = Physics.RaycastNonAlloc(origin, dir, hitBuffer, maxDist, visionMask, QueryTriggerInteraction.Ignore);
            float closestDist = float.MaxValue;
            Transform closest = null;

            for (int i = 0; i < hits; i++)
            {
                if (hitBuffer[i].transform.IsChildOf(transform)) continue;
                if (hitBuffer[i].distance < closestDist)
                {
                    closestDist = hitBuffer[i].distance;
                    closest = hitBuffer[i].transform;
                }
            }

            return closest != null && closest.GetComponentInParent<RigidController>() != null;
        }

        private void ShootAtPlayer(Vector3 origin, Vector3 baseDir)
        {
            audioSource.pitch = Random.Range(0.95f, 1.08f);
            audioSource.PlayOneShot(enemyShotClip, 0.75f);

            Vector3 spreadDir = (baseDir + Random.insideUnitSphere * aimSpread).normalized;
            Vector3 endPoint = origin + spreadDir * detectionRange;

            int hits = Physics.RaycastNonAlloc(origin, spreadDir, hitBuffer, detectionRange, visionMask, QueryTriggerInteraction.Ignore);
            float closestDist = float.MaxValue;
            RaycastHit bestHit = default;
            bool found = false;

            for (int i = 0; i < hits; i++)
            {
                if (hitBuffer[i].transform.IsChildOf(transform)) continue;
                if (hitBuffer[i].distance < closestDist)
                {
                    closestDist = hitBuffer[i].distance;
                    bestHit = hitBuffer[i];
                    found = true;
                }
            }

            if (found)
            {
                endPoint = bestHit.point;
                IDamageable target = bestHit.collider.GetComponentInParent<IDamageable>();
if (target != null && target.IsAlive)
{
target.TakeDamage(new DamageInfo
{
Amount = damagePerShot,
Zone = HitZone.Body,
HitPoint = bestHit.point,
HitNormal = bestHit.normal
});
}
}
if (tracerPool != null)
{
GameObject tracerObj = tracerPool.Spawn(origin, Quaternion.identity);
if (tracerObj != null && tracerObj.TryGetComponent(out BulletTracer tracer))
{
tracer.Initialize(tracerPool, origin + transform.forward * 0.4f, endPoint, new Color(1f, 0.42f, 0.12f));
}
}
}
private AudioClip GenerateEnemyShotClip()
{
int sampleRate = 22050;
int length = sampleRate / 7;
float[] samples = new float[length];
System.Random rng = new System.Random(108);
for (int i = 0; i < length; i++)
{
float t = (float)i / length;
float env = Mathf.Pow(1f - t, 2.8f);
float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
float thump = Mathf.Sin(2f * Mathf.PI * 85f * (1f - t * 0.6f) * (i / (float)sampleRate));
samples[i] = (noise * 0.75f + thump * 0.55f) * env;
}
AudioClip clip = AudioClip.Create("EnemyShot", length, 1, sampleRate, false);
clip.SetData(samples, 0);
return clip;
}
}
}