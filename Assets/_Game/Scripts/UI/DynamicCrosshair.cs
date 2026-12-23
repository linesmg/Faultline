using Faultline.Core;
using Faultline.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class DynamicCrosshair : MonoBehaviour
    {
        [Header("Crosshair Ticks")]
        [SerializeField] private RectTransform topTick;
        [SerializeField] private RectTransform bottomTick;
        [SerializeField] private RectTransform leftTick;
        [SerializeField] private RectTransform rightTick;
        [SerializeField] private float baseGap = 7f;
        [SerializeField] private float moveSpread = 5f;
        [SerializeField] private float shootKick = 6f;
        [SerializeField] private float recoverySpeed = 14f;

        [Header("Hitmarker")]
        [SerializeField] private CanvasGroup hitmarkerGroup;
        [SerializeField] private Graphic[] hitmarkerGraphics;
        [SerializeField] private Color normalHitColor = Color.white;
        [SerializeField] private Color headshotHitColor = Color.red;
        [SerializeField] private Color killHitColor = Color.red;
        [SerializeField] private float hitmarkerDuration = 0.25f;
        [SerializeField] private float killHitmarkerDuration = 0.35f;
        [SerializeField] private float hitmarkerPopScale = 1.25f;

        private const int HitmarkerSortingOrder = 999;
        private static readonly Vector2 HitmarkerTickSize = new Vector2(16f, 3f);
        private const float HitmarkerTickOffset = 14f;

        private WeaponBase subscribedWeapon;
        private float currentRecoilGap;

        private float hitmarkerTimer;
        private float hitmarkerTotalDuration;
        private float currentHitmarkerPopScale = 1f;
        private bool runtimeHitmarkerBuilt;

        public void BindWeapon(WeaponController controller)
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= AddShootKick;
            }

            if (controller != null && controller.CurrentWeapon != null)
            {
                subscribedWeapon = controller.CurrentWeapon;
                subscribedWeapon.OnFired += AddShootKick;
            }
        }

        public void ShowHitmarker(bool isHeadshot, bool isKill)
        {
            if (!enabled)
            {
                enabled = true;
            }

            EnsureHitmarkerVisuals();

            Color targetColor = isKill ? killHitColor : (isHeadshot ? headshotHitColor : normalHitColor);
            targetColor.a = 1f;

            if (hitmarkerGraphics != null)
            {
                for (int i = 0; i < hitmarkerGraphics.Length; i++)
                {
                    Graphic graphic = hitmarkerGraphics[i];
                    if (graphic == null) continue;

                    graphic.gameObject.SetActive(true);
                    graphic.enabled = true;
                    graphic.raycastTarget = false;
                    graphic.color = targetColor;
                }
            }

            float rawDuration = (isKill || isHeadshot) ? killHitmarkerDuration : hitmarkerDuration;
            hitmarkerTotalDuration = Mathf.Max(0.12f, rawDuration);
            hitmarkerTimer = hitmarkerTotalDuration;
            currentHitmarkerPopScale = Mathf.Max(1f, hitmarkerPopScale) * (isKill ? 1.1f : 1f);

            if (hitmarkerGroup != null)
            {
                hitmarkerGroup.gameObject.SetActive(true);
                hitmarkerGroup.enabled = true;
                hitmarkerGroup.ignoreParentGroups = true;
                Canvas overlayCanvas = hitmarkerGroup.GetComponent<Canvas>();
                if (overlayCanvas != null)
                {
                    overlayCanvas.enabled = true;
                }
                hitmarkerGroup.transform.SetAsLastSibling();
                hitmarkerGroup.alpha = 1f;
                hitmarkerGroup.transform.localScale = Vector3.one * currentHitmarkerPopScale;
            }
        }

        private void Awake()
        {
            AutoWireCrosshairTicks();

            if (hitmarkerGroup != null && hitmarkerTimer <= 0f)
            {
                hitmarkerGroup.alpha = 0f;
            }
        }

        private void AutoWireCrosshairTicks()
        {
            if (topTick == null) topTick = transform.Find("Top") as RectTransform;
            if (bottomTick == null) bottomTick = transform.Find("Bottom") as RectTransform;
            if (leftTick == null) leftTick = transform.Find("Left") as RectTransform;
            if (rightTick == null) rightTick = transform.Find("Right") as RectTransform;
        }

        private void OnDestroy()
        {
            if (subscribedWeapon != null)
            {
                subscribedWeapon.OnFired -= AddShootKick;
            }
        }

        private void Update()
        {
            if (subscribedWeapon == null)
            {
                WeaponController wc = FindFirstObjectByType<WeaponController>();
                if (wc != null && wc.enabled && wc.CurrentWeapon != null)
                {
                    BindWeapon(wc);
                }
            }

            currentRecoilGap = Mathf.Lerp(currentRecoilGap, 0f, Time.deltaTime * recoverySpeed);

            float moveOffset = 0f;
            if (InputReader.Instance != null && InputReader.Instance.MoveInput.sqrMagnitude > 0.05f)
            {
                moveOffset = InputReader.Instance.IsSprinting ? moveSpread * 1.5f : moveSpread;
            }

            float totalGap = baseGap + moveOffset + currentRecoilGap;

            if (topTick != null) topTick.anchoredPosition = new Vector2(0f, totalGap);
            if (bottomTick != null) bottomTick.anchoredPosition = new Vector2(0f, -totalGap);
            if (leftTick != null) leftTick.anchoredPosition = new Vector2(-totalGap, 0f);
            if (rightTick != null) rightTick.anchoredPosition = new Vector2(totalGap, 0f);

            UpdateHitmarker();
        }

        private void UpdateHitmarker()
        {
            if (hitmarkerGroup == null || hitmarkerTimer <= 0f) return;

            float dt = Time.unscaledDeltaTime > 0f ? Time.unscaledDeltaTime : Time.deltaTime;
            hitmarkerTimer = Mathf.Max(0f, hitmarkerTimer - dt);
            float t = hitmarkerTotalDuration > 0f ? hitmarkerTimer / hitmarkerTotalDuration : 0f;

            hitmarkerGroup.alpha = t;
            float scale = Mathf.Lerp(1f, currentHitmarkerPopScale, t);
            hitmarkerGroup.transform.localScale = Vector3.one * scale;
        }

        private void EnsureHitmarkerVisuals()
        {
            Transform targetParent = ResolveHitmarkerParent();
            if (targetParent == null) return;

            if (runtimeHitmarkerBuilt &&
                hitmarkerGroup != null &&
                hitmarkerGraphics != null &&
                hitmarkerGraphics.Length == 4)
            {
                if (hitmarkerGroup.transform.parent != targetParent)
                {
                    hitmarkerGroup.transform.SetParent(targetParent, false);
                }

                hitmarkerGroup.transform.SetAsLastSibling();
                return;
            }

            // Если в инспекторе был назначен старый/нерабочий объект хитмаркера — скрываем его, не трогая сам объект DynamicCrosshair
            if (hitmarkerGroup != null &&
                hitmarkerGroup.gameObject != gameObject &&
                hitmarkerGroup.name != "RuntimeHitmarkerOverlay")
            {
                hitmarkerGroup.gameObject.SetActive(false);
            }

            GameObject container = new GameObject("RuntimeHitmarkerOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            container.transform.SetParent(targetParent, false);
            container.transform.SetAsLastSibling();

            Canvas overlayCanvas = container.GetComponent<Canvas>();
            overlayCanvas.overrideSorting = true;
            overlayCanvas.sortingOrder = HitmarkerSortingOrder;

            RectTransform rect = container.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;

            hitmarkerGroup = container.GetComponent<CanvasGroup>();
            hitmarkerGroup.alpha = 0f;
            hitmarkerGroup.interactable = false;
            hitmarkerGroup.blocksRaycasts = false;
            hitmarkerGroup.ignoreParentGroups = true;

            float[] angles = { 45f, 135f, 225f, 315f };
            hitmarkerGraphics = new Graphic[angles.Length];

            for (int i = 0; i < angles.Length; i++)
            {
                GameObject tick = new GameObject($"HitTick_{i}", typeof(RectTransform), typeof(Image));
                tick.transform.SetParent(container.transform, false);

                RectTransform tickRect = tick.GetComponent<RectTransform>();
                tickRect.anchorMin = new Vector2(0.5f, 0.5f);
                tickRect.anchorMax = new Vector2(0.5f, 0.5f);
                tickRect.pivot = new Vector2(0.5f, 0.5f);
                tickRect.sizeDelta = HitmarkerTickSize;
                tickRect.localScale = Vector3.one;
                tickRect.localRotation = Quaternion.Euler(0f, 0f, angles[i]);

                float rad = angles[i] * Mathf.Deg2Rad;
                tickRect.anchoredPosition = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * HitmarkerTickOffset;

                Image img = tick.GetComponent<Image>();
                img.sprite = null;
                img.type = Image.Type.Simple;
                img.color = Color.white;
                img.raycastTarget = false;
                hitmarkerGraphics[i] = img;
            }

            runtimeHitmarkerBuilt = true;
        }

        private Transform ResolveHitmarkerParent()
        {
            if (topTick != null && topTick.parent != null)
            {
                Canvas tickCanvas = topTick.parent.GetComponentInParent<Canvas>();
                if (tickCanvas != null && tickCanvas.gameObject.activeInHierarchy && tickCanvas.enabled)
                {
                    return topTick.parent;
                }
            }

            Canvas selfCanvas = GetComponentInParent<Canvas>();
            if (selfCanvas != null && selfCanvas.gameObject.activeInHierarchy && selfCanvas.enabled)
            {
                return transform;
            }

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] != null && canvases[i].enabled && canvases[i].isRootCanvas)
                {
                    return canvases[i].transform;
                }
            }

            return canvases.Length > 0 && canvases[0] != null ? canvases[0].transform : transform;
        }

        private void AddShootKick()
        {
            float kick = (subscribedWeapon != null && subscribedWeapon.Data != null)
                ? subscribedWeapon.Data.CrosshairShootKick
                : shootKick;
            currentRecoilGap = Mathf.Min(currentRecoilGap + kick, 26f);
        }
    }
}