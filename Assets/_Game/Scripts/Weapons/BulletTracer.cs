using Faultline.Core;
using UnityEngine;

namespace Faultline.Weapons
{
    [RequireComponent(typeof(LineRenderer))]
    public class BulletTracer : MonoBehaviour
    {
        [SerializeField] private float fadeDuration = 0.12f;
        [SerializeField] private float hitFadeDuration = 0.06f;
        [SerializeField] private float tracerLength = 3.5f;
        [SerializeField] private float muzzleConvergeDistance = 12f;

        private LineRenderer line;
        private SimpleObjectPool ownerPool;
        private float timer;
        private float activeFadeDuration;
        private Color startColor;

        private bool isBallistic;
        private bool hasInstantHit;
        private Vector3 flightPos;
        private Vector3 velocity;
        private Vector3 visualOffset;
        private Vector3 instantHitPoint;
        private float gravityMultiplier;
        private float airDrag;
        private float distanceTraveled;
        private float maxRange;
        private float lifetime;
        private float maxLifetime;
        private LayerMask collisionMask;
        private Transform ignoreRoot;
        private readonly RaycastHit[] hitBuffer = new RaycastHit[4];

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.startWidth = 0.035f;
            line.endWidth = 0.015f;
            line.useWorldSpace = true;

            if (line.sharedMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                line.material = new Material(shader);
            }
        }

        public void Initialize(SimpleObjectPool pool, Vector3 start, Vector3 end, Color color)
        {
            isBallistic = false;
            ownerPool = pool;
            startColor = color;
            activeFadeDuration = Mathf.Max(0.01f, fadeDuration);
            timer = activeFadeDuration;

            line.SetPosition(0, start);
            line.SetPosition(1, end);
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0.2f);
        }

        public void InitializeBallistic(
            SimpleObjectPool pool,
            Vector3 flightOrigin,
            Vector3 initialVisualOffset,
            Vector3 initialVelocity,
            float bulletGravityMultiplier,
            float bulletAirDrag,
            float bulletMaxRange,
            float bulletMaxLifetime,
            Color color,
            LayerMask mask,
            Transform shooterRoot,
            bool instantHit,
            Vector3 hitPoint)
        {
            ownerPool = pool;
            startColor = color;
            isBallistic = true;
            hasInstantHit = instantHit;
            instantHitPoint = hitPoint;

            flightPos = flightOrigin;
            visualOffset = initialVisualOffset;
            velocity = initialVelocity;
            gravityMultiplier = bulletGravityMultiplier;
            airDrag = bulletAirDrag;
            maxRange = instantHit ? Vector3.Distance(flightOrigin, hitPoint) : bulletMaxRange;
            maxLifetime = bulletMaxLifetime;
            distanceTraveled = 0f;
            lifetime = 0f;
            collisionMask = mask;
            ignoreRoot = shooterRoot;

            Vector3 startVis = flightPos + visualOffset;
            line.SetPosition(0, startVis);
            line.SetPosition(1, startVis);
            line.startColor = color;
            line.endColor = new Color(color.r, color.g, color.b, 0.15f);
        }

        private void Update()
        {
            if (isBallistic)
            {
                UpdateBallistic(Time.deltaTime);
                return;
            }

            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                ReturnToPool();
                return;
            }

            float alpha = Mathf.Clamp01(timer / activeFadeDuration);
            Color c = startColor;
            c.a = alpha;
            line.startColor = c;
            c.a = alpha * 0.2f;
            line.endColor = c;
        }

        private void UpdateBallistic(float dt)
        {
            Vector3 prevFlightPos = flightPos;
            float prevDist = distanceTraveled;

            if (hasInstantHit)
            {
                float hitscanSpeed = Mathf.Max(1f, velocity.magnitude);
                float step = hitscanSpeed * dt;
                Vector3 toTarget = instantHitPoint - prevFlightPos;
                float remaining = toTarget.magnitude;

                if (remaining <= step || remaining <= 0.001f)
                {
                    flightPos = instantHitPoint;
                    distanceTraveled = maxRange;
                    DrawSegment(prevFlightPos, prevDist, flightPos, distanceTraveled);
                    StartFadeOut(hitFadeDuration);
                    return;
                }

                flightPos = prevFlightPos + (toTarget / remaining) * step;
                distanceTraveled += step;
                DrawSegment(prevFlightPos, prevDist, flightPos, distanceTraveled);
                return;
            }

            velocity += Physics.gravity * (gravityMultiplier * dt);

            float speed = velocity.magnitude;
            if (airDrag > 0f && speed > 0.0001f)
            {
                velocity /= (1f + airDrag * speed * dt);
            }

            Vector3 delta = velocity * dt;
            float stepDist = delta.magnitude;
            if (stepDist <= 0.0001f)
            {
                ReturnToPool();
                return;
            }

            Vector3 stepDir = delta / stepDist;
            if (CheckVisualHit(prevFlightPos, stepDir, stepDist, out Vector3 hitPoint))
            {
                float hitDist = Vector3.Distance(prevFlightPos, hitPoint);
                DrawSegment(prevFlightPos, prevDist, hitPoint, prevDist + hitDist);
                StartFadeOut(hitFadeDuration);
                return;
            }

            flightPos = prevFlightPos + delta;
            distanceTraveled += stepDist;
            lifetime += dt;

            DrawSegment(prevFlightPos, prevDist, flightPos, distanceTraveled);

            if (distanceTraveled >= maxRange || lifetime >= maxLifetime)
            {
                StartFadeOut(hitFadeDuration);
            }
        }

        private void DrawSegment(Vector3 prevPos, float prevDist, Vector3 headPos, float headDist)
        {
            Vector3 dir = headPos - prevPos;
            float dist = dir.magnitude;
            if (dist > 0.0001f)
            {
                dir /= dist;
            }

            float tailBack = Mathf.Min(tracerLength, headDist);
            Vector3 tailPos = headPos - dir * tailBack;
            float tailDist = Mathf.Max(0f, headDist - tailBack);

            float headBlend = muzzleConvergeDistance > 0.01f ? Mathf.Clamp01(1f - headDist / muzzleConvergeDistance) : 0f;
            float tailBlend = muzzleConvergeDistance > 0.01f ? Mathf.Clamp01(1f - tailDist / muzzleConvergeDistance) : 0f;

            line.SetPosition(0, tailPos + visualOffset * tailBlend);
            line.SetPosition(1, headPos + visualOffset * headBlend);
        }

        private bool CheckVisualHit(Vector3 origin, Vector3 dir, float distance, out Vector3 hitPoint)
        {
            int count = Physics.RaycastNonAlloc(origin, dir, hitBuffer, distance, collisionMask, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            int bestIndex = -1;

            for (int i = 0; i < count; i++)
            {
                if (ignoreRoot != null && hitBuffer[i].transform.IsChildOf(ignoreRoot)) continue;

                if (hitBuffer[i].distance < closest)
                {
                    closest = hitBuffer[i].distance;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0)
            {
                hitPoint = hitBuffer[bestIndex].point;
                return true;
            }

            hitPoint = default;
            return false;
        }

        private void StartFadeOut(float duration)
        {
            isBallistic = false;
            ignoreRoot = null;
            activeFadeDuration = Mathf.Max(0.01f, duration);
            timer = activeFadeDuration;
        }

        private void ReturnToPool()
        {
            isBallistic = false;
            ignoreRoot = null;

            if (ownerPool != null)
                ownerPool.Return(gameObject);
            else
                gameObject.SetActive(false);
        }
    }
}