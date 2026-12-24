using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class LoadingScreenManager : MonoBehaviour
    {
        public static LoadingScreenManager Instance { get; private set; }

        private Canvas _canvas;
        private CanvasGroup _canvasGroup;
        private TMP_Text _sectorTitleText;
        private TMP_Text _statusText;
        private TMP_Text _tipText;
        private Image _progressFill;

        private bool _isLoading;

        private static readonly string[] TacticalTips =
        {
            "Tip // Death in the Faultline forfeits all unbanked items in your backpack.",
            "Tip // Subsonic ammunition reduces acoustic signature and tracer visibility.",
            "Tip // Ballistic drop engages past 25 meters, so compensate elevation at long range.",
            "Tip // Hold [F] to search containers and check visibility before looting.",
            "Tip // Stand inside the Extraction Beacon for 7 seconds to secure your Shards.",
            "Tip // Headshots deal critical damage and bypass standard armor plating.",
            "Tip // Anomaly rifts distort local gravity near the Null Point perimeter.",
            "Tip // Sell surplus scrap and electronics in your Stash to fund future deployments.",
            "Tip // Stepping out of the extraction zone resets your evacuation timer.",
            "Tip // Each weapon slot tracks its own remaining magazine capacity."
        };



        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoInit()
        {
            if (Instance != null) return;
            var go = new GameObject("[LoadingScreen]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LoadingScreenManager>();
            Instance.BuildUI();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void BuildUI()
        {
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 9999; // Поверх любого HUD и меню

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = false;

            // Фоновая картинка арта
            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var bgImg = bgGo.GetComponent<Image>();
            Sprite bgSprite = Resources.Load<Sprite>("UI/LoadingBg");
            if (bgSprite != null)
            {
                bgImg.sprite = bgSprite;
                bgImg.preserveAspect = false;
                bgImg.color = new Color32(215, 225, 235, 255); // Лёгкое приглушение яркости под текст
            }
            else
            {
                bgImg.color = new Color32(8, 13, 19, 255);
            }

            // Нижний градиент/затенение, чтобы прогресс-бар и подсказка читались на 100%
            var bottomShadeGo = new GameObject("BottomShade", typeof(RectTransform), typeof(Image));
            bottomShadeGo.transform.SetParent(transform, false);
            var shadeRt = bottomShadeGo.GetComponent<RectTransform>();
            shadeRt.anchorMin = new Vector2(0f, 0f);
            shadeRt.anchorMax = new Vector2(1f, 0f);
            shadeRt.pivot = new Vector2(0.5f, 0f);
            shadeRt.anchoredPosition = Vector2.zero;
            shadeRt.sizeDelta = new Vector2(0f, 340f);
            bottomShadeGo.GetComponent<Image>().color = new Color32(6, 10, 16, 190);

            // Заголовок сектора
            _sectorTitleText = CreateTMP("SectorTitle", new Vector2(118f, 195f), new Vector2(900f, 56f), 42f, FontStyles.Bold, Color.white);
            _sectorTitleText.text = "<i>SECTOR 04</i> // Deploying";

            // Статус загрузки
            _statusText = CreateTMP("StatusText", new Vector2(118f, 150f), new Vector2(900f, 32f), 18f, FontStyles.Normal, new Color32(56, 189, 248, 255));
            _statusText.text = "Establishing uplink to dedicated server...";

            // Подсказка внизу
            _tipText = CreateTMP("TipText", new Vector2(96f, 48f), new Vector2(1600f, 38f), 20f, FontStyles.Italic, new Color32(148, 163, 184, 220));

            // Подложка прогресс-бара
            var barBgGo = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            barBgGo.transform.SetParent(transform, false);
            var barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0f, 0f);
            barBgRt.anchorMax = new Vector2(1f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = new Vector2(0f, 95f);
            barBgRt.sizeDelta = new Vector2(-192f, 4f);
            barBgGo.GetComponent<Image>().color = new Color32(30, 41, 59, 255);

            // Заполнение прогресс-бара
            var fillGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBgGo.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 1f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            _progressFill = fillGo.GetComponent<Image>();
            _progressFill.color = new Color32(56, 189, 248, 255);
            _progressFill.type = Image.Type.Filled;
            _progressFill.fillMethod = Image.FillMethod.Horizontal;
            _progressFill.fillAmount = 0f;
        }

        private TMP_Text CreateTMP(string name, Vector2 pos, Vector2 size, float fontSize, FontStyles style, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            return tmp;
        }

        public void Show(string sectorName = "<i>SECTOR 04</i> // RAID ZONE")
        {
            if (_isLoading) return;
            StopAllCoroutines();
            _isLoading = true;

            _sectorTitleText.text = $"<i>{sectorName.ToUpperInvariant()}</i>";
            _tipText.text = TacticalTips[Random.Range(0, TacticalTips.Length)];
            _progressFill.fillAmount = 0.15f;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;

            StartCoroutine(AnimateFakeProgress());
        }

        private IEnumerator AnimateFakeProgress()
        {
            float t = 0f;
            while (_isLoading)
            {
                t += Time.unscaledDeltaTime;
                float target = Mathf.Clamp01(0.15f + (1f - Mathf.Exp(-t * 1.4f)) * 0.8f);
                _progressFill.fillAmount = target;

                if (t < 0.5f) _statusText.text = "Establishing uplink to server...";
                else if (t < 1.1f) _statusText.text = "Syncing ballistics and loot tables...";
                else _statusText.text = "Deploying operator...";

                yield return null;
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_isLoading)
            {
                StartCoroutine(FadeOutRoutine());
            }
        }

        private IEnumerator FadeOutRoutine()
        {
            float extraWait = 7.2f;
            float elapsed = 0f;
            float startFill = _progressFill.fillAmount;

            while (elapsed < extraWait)
            {
                elapsed += Time.unscaledDeltaTime;
                _progressFill.fillAmount = Mathf.Lerp(startFill, 1f, elapsed / extraWait);

                if (elapsed > 5.0f)
                    _statusText.text = "Calibrating ballistics and spawnpoints...";
                else if (elapsed > 2.5f)
                    _statusText.text = "Syncing loot containers...";

                yield return null;
            }

            _progressFill.fillAmount = 1f;
            _statusText.text = "Link established.";
            yield return new WaitForSecondsRealtime(0.8f);

            float alpha = 1f;
            while (alpha > 0f)
            {
                alpha -= Time.unscaledDeltaTime * 3.5f;
                _canvasGroup.alpha = Mathf.Clamp01(alpha);
                yield return null;
            }

            _canvasGroup.blocksRaycasts = false;
            _isLoading = false;
        }
    }
}
