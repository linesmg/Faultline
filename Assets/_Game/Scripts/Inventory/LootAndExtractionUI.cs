using System.Text;
using Mirror;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faultline.Inventory
{
    public class LootAndExtractionUI : MonoBehaviour
    {
        private static LootAndExtractionUI instance;

        private NetworkInventory boundInventory;

        private Canvas rootCanvas;
        private TextMeshProUGUI promptText;

        private GameObject panelRoot;
        private TextMeshProUGUI containerTitleText;
        private Transform containerListRoot;
        private Transform inventoryListRoot;
        private Button closePanelButton;

        private GameObject extractionBarRoot;
        private Image extractionBarFill;
        private TextMeshProUGUI extractionText;

        private GameObject successOverlay;
        private TextMeshProUGUI successSummaryText;
        private Button returnMenuButton;
        private GameObject failedOverlay;
        private TextMeshProUGUI failedSummaryText;
        private Button failedReturnMenuButton;
        private string pendingMenuScene = "MainMenu";
        private bool isShowingSuccess;
        private bool isShowingFailed;

        private int lastContainerHash;
        private int lastInventoryHash;

        public static LootAndExtractionUI GetOrCreate()
        {
            if (instance != null) return instance;

            instance = FindFirstObjectByType<LootAndExtractionUI>();
            if (instance != null) return instance;

            GameObject go = new GameObject("[LootAndExtractionUI]");
            instance = go.AddComponent<LootAndExtractionUI>();
            return instance;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            BuildUI();
        }

        private void OnDestroy()
        {
            if (boundInventory != null)
            {
                boundInventory.OnInventoryUpdated -= MarkDirty;
            }

            if (instance == this)
            {
                instance = null;
            }
        }

        public void BindInventory(NetworkInventory inventory)
        {
            if (boundInventory != null)
            {
                boundInventory.OnInventoryUpdated -= MarkDirty;
            }

            boundInventory = inventory;
            if (boundInventory != null)
            {
                boundInventory.OnInventoryUpdated += MarkDirty;
            }

            MarkDirty();
        }

        private void MarkDirty()
        {
            lastContainerHash = int.MinValue;
            lastInventoryHash = int.MinValue;
        }

        public void SetExtractionProgress(bool isExtracting, float elapsed, float duration, string zoneName)
        {
            if (extractionBarRoot == null) return;

            extractionBarRoot.SetActive(isExtracting && !isShowingSuccess);
            if (!isExtracting) return;

            float safeDuration = Mathf.Max(0.1f, duration);
            float t = Mathf.Clamp01(elapsed / safeDuration);
            float remaining = Mathf.Max(0f, safeDuration - elapsed);

            if (extractionBarFill != null)
            {
                extractionBarFill.fillAmount = t;
            }

            if (extractionText != null)
            {
                extractionText.text = $"EXTRACTION ({zoneName}): {remaining:F1}s";
            }
        }

        public void ShowExtractionSuccess(ItemInstance[] extractedItems, string zoneName, int totalStashItems, string menuSceneName)
        {
            isShowingSuccess = true;
            isShowingFailed = false;
            pendingMenuScene = string.IsNullOrWhiteSpace(menuSceneName) ? "MainMenu" : menuSceneName;

            if (extractionBarRoot != null) extractionBarRoot.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            if (promptText != null) promptText.gameObject.SetActive(false);
            if (failedOverlay != null) failedOverlay.SetActive(false);

            if (boundInventory != null && boundInventory.IsInventoryOpen)
            {
                boundInventory.CloseInventoryPanel();
            }

            SetLocalPlayerControlsEnabled(false);

#if UNITY_STANDALONE || UNITY_EDITOR
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#endif

            if (successOverlay != null)
            {
                successOverlay.SetActive(true);
            }

            if (successSummaryText != null)
            {
                StringBuilder sb = new StringBuilder();
                int count = extractedItems != null ? extractedItems.Length : 0;
                sb.AppendLine($"EXTRACTED FROM {zoneName}");
                sb.AppendLine($"Saved {count} item stack(s) to stash (Total in stash: {totalStashItems})");
                sb.AppendLine();

                if (extractedItems != null && count > 0)
                {
                    int limit = Mathf.Min(count, 8);
                    for (int i = 0; i < limit; i++)
                    {
                        ItemInstance item = extractedItems[i];
                        sb.AppendLine($"• {ItemDatabase.GetDisplayName(item.itemId)} x{item.count}");
                    }
                    if (count > limit)
                    {
                        sb.AppendLine($"... +{count - limit} more");
                    }
                }
                else
                {
                    sb.AppendLine("No loot carried.");
                }

                successSummaryText.text = sb.ToString();
            }
        }

        public void ShowRaidFailed(string menuSceneName = "MainMenu")
        {
            isShowingFailed = true;
            isShowingSuccess = false;
            pendingMenuScene = string.IsNullOrWhiteSpace(menuSceneName) ? "MainMenu" : menuSceneName;

            if (extractionBarRoot != null) extractionBarRoot.SetActive(false);
            if (panelRoot != null) panelRoot.SetActive(false);
            if (promptText != null) promptText.gameObject.SetActive(false);
            if (successOverlay != null) successOverlay.SetActive(false);

            if (boundInventory != null && boundInventory.IsInventoryOpen)
            {
                boundInventory.CloseInventoryPanel();
            }

            SetLocalPlayerControlsEnabled(false);

#if UNITY_STANDALONE || UNITY_EDITOR
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#endif

            if (failedSummaryText != null)
            {
                failedSummaryText.text = "Raid failed. // Another one lost to the Faultline's NULL POINT.";
            }

            if (failedOverlay != null)
            {
                failedOverlay.SetActive(true);
            }
        }

        private void SetLocalPlayerControlsEnabled(bool enabled)
        {
            if (Faultline.Core.InputReader.Instance != null)
            {
                Faultline.Core.InputReader.Instance.enabled = enabled;
            }

            GameObject localPlayer = boundInventory != null
                ? boundInventory.gameObject
                : (NetworkClient.localPlayer != null ? NetworkClient.localPlayer.gameObject : null);

            if (localPlayer != null)
            {
                CharacterController cc = localPlayer.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = enabled;
                }
            }
        }

        private void ReturnToMainMenu()
        {
            isShowingSuccess = false;
            isShowingFailed = false;
            SetLocalPlayerControlsEnabled(true);

            if (NetworkServer.active && NetworkClient.isConnected)
            {
                NetworkManager.singleton?.StopHost();
            }
            else if (NetworkClient.isConnected || NetworkClient.active)
            {
                NetworkManager.singleton?.StopClient();
            }
            else if (NetworkServer.active)
            {
                NetworkManager.singleton?.StopServer();
            }

#if UNITY_STANDALONE || UNITY_EDITOR
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
#endif

            SceneManager.LoadScene(pendingMenuScene);
        }

        private void Update()
        {
            if (isShowingSuccess || isShowingFailed)
            {
#if UNITY_STANDALONE || UNITY_EDITOR
                if (Cursor.lockState != CursorLockMode.None)
                {
                    Cursor.lockState = CursorLockMode.None;
                }
                if (!Cursor.visible)
                {
                    Cursor.visible = true;
                }
#endif
                return;
            }

            if (boundInventory == null) return;

            UpdatePrompt();
            UpdatePanels();
        }

        private void UpdatePrompt()
        {
            if (promptText == null) return;

            if (boundInventory.IsInventoryOpen)
            {
                promptText.gameObject.SetActive(false);
                return;
            }

            if (boundInventory.NearestWorldLoot != null)
            {
                promptText.text = $"[F] Pick up: {boundInventory.NearestWorldLoot.GetDisplayLabel()}";
                promptText.gameObject.SetActive(true);
            }
            else if (boundInventory.NearestContainer != null)
            {
                promptText.text = $"[F] Open: {boundInventory.NearestContainer.ContainerName}";
                promptText.gameObject.SetActive(true);
            }
            else
            {
                promptText.gameObject.SetActive(false);
            }
        }

        private void UpdatePanels()
        {
            if (panelRoot == null) return;

            bool shouldShow = boundInventory.IsInventoryOpen;
            if (panelRoot.activeSelf != shouldShow)
            {
                panelRoot.SetActive(shouldShow);
                MarkDirty();
            }

            if (!shouldShow) return;

            int invHash = ComputeInventoryHash(boundInventory.Items);
            if (invHash != lastInventoryHash)
            {
                lastInventoryHash = invHash;
                RebuildInventoryList();
            }

            LootContainer container = boundInventory.ActiveContainer;
            int contHash = container != null ? ComputeContainerHash(container) : 0;
            if (contHash != lastContainerHash)
            {
                lastContainerHash = contHash;
                RebuildContainerList(container);
            }
        }

        private static int ComputeInventoryHash(SyncList<ItemInstance> items)
        {
            unchecked
            {
                int hash = 17 + items.Count;
                for (int i = 0; i < items.Count; i++)
                {
                    hash = hash * 31 + items[i].GetHashCode();
                }
                return hash;
            }
        }

        private static int ComputeContainerHash(LootContainer container)
        {
            unchecked
            {
                int hash = container.GetInstanceID();
                for (int i = 0; i < container.Items.Count; i++)
                {
                    hash = hash * 31 + container.Items[i].GetHashCode();
                }
                return hash;
            }
        }

        private void RebuildContainerList(LootContainer container)
        {
            ClearChildren(containerListRoot);

            if (containerTitleText != null)
            {
                containerTitleText.text = container != null ? container.ContainerName : "NO CONTAINER NEARBY";
            }

            if (container == null)
            {
                CreateInfoLabel(containerListRoot, "Approach a crate and press F.");
                return;
            }

            if (container.Items.Count == 0)
            {
                CreateInfoLabel(containerListRoot, "Container is empty.");
                return;
            }

            for (int i = 0; i < container.Items.Count; i++)
            {
                int capturedIndex = i;
                ItemInstance item = container.Items[i];
                string label = $"{ItemDatabase.GetDisplayName(item.itemId)} x{item.count}";
                CreateActionRow(containerListRoot, label, "TAKE", new Color(0.18f, 0.58f, 0.34f), () =>
                {
                    if (boundInventory != null && container != null)
                    {
                        boundInventory.CmdLootContainer(container.netId, capturedIndex);
                    }
                });
            }
        }

        private void RebuildInventoryList()
        {
            ClearChildren(inventoryListRoot);

            if (boundInventory.Items.Count == 0)
            {
                CreateInfoLabel(inventoryListRoot, "Backpack is empty.");
                return;
            }

            for (int i = 0; i < boundInventory.Items.Count; i++)
            {
                ItemInstance item = boundInventory.Items[i];
                string guid = item.uniqueGuid;
                string label = $"{ItemDatabase.GetDisplayName(item.itemId)} x{item.count}";
                CreateActionRow(inventoryListRoot, label, "DROP", new Color(0.68f, 0.25f, 0.22f), () =>
                {
                    if (boundInventory != null)
                    {
                        boundInventory.CmdDropItem(guid);
                    }
                });
            }
        }

        private void BuildUI()
        {
            GameObject canvasGo = new GameObject("LootExtraction_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            rootCanvas = canvasGo.GetComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 150;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Interaction prompt
            GameObject promptGo = CreateUIObject("PromptText", canvasGo.transform);
            RectTransform pRt = promptGo.GetComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0.5f, 0.32f);
            pRt.anchorMax = new Vector2(0.5f, 0.32f);
            pRt.sizeDelta = new Vector2(560f, 44f);
            promptText = promptGo.AddComponent<TextMeshProUGUI>();
            promptText.alignment = TextAlignmentOptions.Center;
            promptText.fontSize = 24f;
            promptText.color = new Color(1f, 0.88f, 0.35f);
            promptText.raycastTarget = false;
            promptGo.SetActive(false);

            // Extraction bar
            extractionBarRoot = CreateUIObject("ExtractionBar", canvasGo.transform);
            RectTransform eRt = extractionBarRoot.GetComponent<RectTransform>();
            eRt.anchorMin = new Vector2(0.5f, 0.78f);
            eRt.anchorMax = new Vector2(0.5f, 0.78f);
            eRt.sizeDelta = new Vector2(460f, 54f);
            Image eBg = extractionBarRoot.AddComponent<Image>();
            eBg.color = new Color(0.06f, 0.08f, 0.10f, 0.85f);
            eBg.raycastTarget = false;

            GameObject fillBg = CreateUIObject("FillTrack", extractionBarRoot.transform);
            RectTransform ftRt = fillBg.GetComponent<RectTransform>();
            ftRt.anchorMin = new Vector2(0.04f, 0.15f);
            ftRt.anchorMax = new Vector2(0.96f, 0.42f);
            ftRt.offsetMin = Vector2.zero;
            ftRt.offsetMax = Vector2.zero;
            Image trackImg = fillBg.AddComponent<Image>();
            trackImg.color = new Color(0.16f, 0.18f, 0.22f, 1f);
            trackImg.raycastTarget = false;

            GameObject fillGo = CreateUIObject("Fill", fillBg.transform);
            RectTransform fRt = fillGo.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            extractionBarFill = fillGo.AddComponent<Image>();
            extractionBarFill.color = new Color(0.22f, 0.90f, 0.45f, 1f);
            extractionBarFill.type = Image.Type.Filled;
            extractionBarFill.fillMethod = Image.FillMethod.Horizontal;
            extractionBarFill.fillAmount = 0f;
            extractionBarFill.raycastTarget = false;

            GameObject eTextGo = CreateUIObject("ExtractionLabel", extractionBarRoot.transform);
            RectTransform etRt = eTextGo.GetComponent<RectTransform>();
            etRt.anchorMin = new Vector2(0.04f, 0.46f);
            etRt.anchorMax = new Vector2(0.96f, 0.94f);
            etRt.offsetMin = Vector2.zero;
            etRt.offsetMax = Vector2.zero;
            extractionText = eTextGo.AddComponent<TextMeshProUGUI>();
            extractionText.alignment = TextAlignmentOptions.Center;
            extractionText.fontSize = 20f;
            extractionText.color = new Color(0.75f, 1f, 0.82f);
            extractionText.raycastTarget = false;
            extractionBarRoot.SetActive(false);

            // Loot / Inventory panel
            panelRoot = CreateUIObject("InventoryPanel", canvasGo.transform);
            RectTransform panRt = panelRoot.GetComponent<RectTransform>();
            panRt.anchorMin = new Vector2(0.5f, 0.5f);
            panRt.anchorMax = new Vector2(0.5f, 0.5f);
            panRt.sizeDelta = new Vector2(820f, 520f);
            Image panBg = panelRoot.AddComponent<Image>();
            panBg.color = new Color(0.07f, 0.08f, 0.11f, 0.94f);

            GameObject leftCol = CreateColumn(panelRoot.transform, "ContainerColumn", new Vector2(0.03f, 0.14f), new Vector2(0.48f, 0.92f), out containerTitleText, out containerListRoot, "CONTAINER");
            TextMeshProUGUI invTitle;
            CreateColumn(panelRoot.transform, "InventoryColumn", new Vector2(0.52f, 0.14f), new Vector2(0.97f, 0.92f), out invTitle, out inventoryListRoot, "BACKPACK (12)");
            if (leftCol == null || invTitle == null) return;

            closePanelButton = CreateButton(panelRoot.transform, "CloseBtn", "CLOSE [F / TAB]", new Vector2(0.35f, 0.03f), new Vector2(0.65f, 0.11f), new Color(0.24f, 0.28f, 0.34f));
            closePanelButton.onClick.AddListener(() => boundInventory?.CloseInventoryPanel());
            panelRoot.SetActive(false);

            // Success overlay
            successOverlay = CreateUIObject("ExtractionSuccessOverlay", canvasGo.transform);
            RectTransform sRt = successOverlay.GetComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = Vector2.zero;
            sRt.offsetMax = Vector2.zero;
            Image sBg = successOverlay.AddComponent<Image>();
            sBg.color = new Color(0.03f, 0.08f, 0.06f, 0.92f);

            GameObject sumGo = CreateUIObject("SummaryText", successOverlay.transform);
            RectTransform sumRt = sumGo.GetComponent<RectTransform>();
            sumRt.anchorMin = new Vector2(0.2f, 0.28f);
            sumRt.anchorMax = new Vector2(0.8f, 0.80f);
            sumRt.offsetMin = Vector2.zero;
            sumRt.offsetMax = Vector2.zero;
            successSummaryText = sumGo.AddComponent<TextMeshProUGUI>();
            successSummaryText.alignment = TextAlignmentOptions.Center;
            successSummaryText.fontSize = 26f;
            successSummaryText.color = new Color(0.75f, 1f, 0.82f);

            returnMenuButton = CreateButton(successOverlay.transform, "ReturnMenuBtn", "RETURN TO MAIN MENU", new Vector2(0.36f, 0.14f), new Vector2(0.64f, 0.24f), new Color(0.18f, 0.62f, 0.36f));
            returnMenuButton.onClick.AddListener(ReturnToMainMenu);
            successOverlay.SetActive(false);

            // Failed overlay
            failedOverlay = CreateUIObject("RaidFailedOverlay", canvasGo.transform);
            RectTransform fRtOverlay = failedOverlay.GetComponent<RectTransform>();
            fRtOverlay.anchorMin = Vector2.zero;
            fRtOverlay.anchorMax = Vector2.one;
            fRtOverlay.offsetMin = Vector2.zero;
            fRtOverlay.offsetMax = Vector2.zero;
            Image fBg = failedOverlay.AddComponent<Image>();
            fBg.color = new Color(0.14f, 0.02f, 0.02f, 0.94f);

            GameObject fSumGo = CreateUIObject("FailedSummaryText", failedOverlay.transform);
            RectTransform fSumRt = fSumGo.GetComponent<RectTransform>();
            fSumRt.anchorMin = new Vector2(0.18f, 0.32f);
            fSumRt.anchorMax = new Vector2(0.82f, 0.76f);
            fSumRt.offsetMin = Vector2.zero;
            fSumRt.offsetMax = Vector2.zero;
            failedSummaryText = fSumGo.AddComponent<TextMeshProUGUI>();
            failedSummaryText.alignment = TextAlignmentOptions.Center;
            failedSummaryText.fontSize = 30f;
            failedSummaryText.fontStyle = FontStyles.Bold;
            failedSummaryText.color = new Color(1f, 0.42f, 0.42f);
            failedSummaryText.text = "Raid failed. // Another one lost to the Faultline's NULL POINT.";

            failedReturnMenuButton = CreateButton(failedOverlay.transform, "FailedReturnMenuBtn", "RETURN TO MAIN MENU", new Vector2(0.36f, 0.14f), new Vector2(0.64f, 0.24f), new Color(0.70f, 0.18f, 0.18f));
            failedReturnMenuButton.onClick.AddListener(ReturnToMainMenu);
            failedOverlay.SetActive(false);
        }

        private GameObject CreateColumn(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, out TextMeshProUGUI titleText, out Transform listRoot, string defaultTitle)
        {
            GameObject col = CreateUIObject(name, parent);
            RectTransform rt = col.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image bg = col.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.13f, 0.17f, 0.9f);

            GameObject tGo = CreateUIObject("Title", col.transform);
            RectTransform tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = new Vector2(0.04f, 0.88f);
            tRt.anchorMax = new Vector2(0.96f, 0.98f);
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            titleText = tGo.AddComponent<TextMeshProUGUI>();
            titleText.text = defaultTitle;
            titleText.fontSize = 20f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
            titleText.color = new Color(0.95f, 0.97f, 1f);

            GameObject listGo = CreateUIObject("List", col.transform);
            RectTransform lRt = listGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.04f, 0.04f);
            lRt.anchorMax = new Vector2(0.96f, 0.86f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup layout = listGo.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            listRoot = listGo.transform;
            return col;
        }

        private void CreateActionRow(Transform parent, string label, string buttonText, Color buttonColor, UnityEngine.Events.UnityAction onClick)
        {
            GameObject row = CreateUIObject("Row", parent);
            LayoutElement le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 36f;
            Image rowBg = row.AddComponent<Image>();
            rowBg.color = new Color(0.16f, 0.19f, 0.24f, 0.95f);

            GameObject lblGo = CreateUIObject("Label", row.transform);
            RectTransform lRt = lblGo.GetComponent<RectTransform>();
            lRt.anchorMin = new Vector2(0.04f, 0f);
            lRt.anchorMax = new Vector2(0.70f, 1f);
            lRt.offsetMin = Vector2.zero;
            lRt.offsetMax = Vector2.zero;
            TextMeshProUGUI txt = lblGo.AddComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 16f;
            txt.alignment = TextAlignmentOptions.MidlineLeft;
            txt.color = Color.white;

            Button btn = CreateButton(row.transform, "ActionBtn", buttonText, new Vector2(0.72f, 0.12f), new Vector2(0.97f, 0.88f), buttonColor);
            btn.onClick.AddListener(onClick);
        }

        private void CreateInfoLabel(Transform parent, string message)
        {
            GameObject go = CreateUIObject("Info", parent);
            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 36f;
            TextMeshProUGUI txt = go.AddComponent<TextMeshProUGUI>();
            txt.text = message;
            txt.fontSize = 16f;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = new Color(0.65f, 0.70f, 0.78f);
        }

        private static Button CreateButton(Transform parent, string name, string text, Vector2 anchorMin, Vector2 anchorMax, Color bgColor)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();

            GameObject tGo = CreateUIObject("Text", go.transform);
            RectTransform tRt = tGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;
            TextMeshProUGUI txt = tGo.AddComponent<TextMeshProUGUI>();
            txt.text = text;
            txt.fontSize = 15f;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;

            return btn;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void ClearChildren(Transform root)
        {
            if (root == null) return;
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Destroy(root.GetChild(i).gameObject);
            }
        }
    }
}
