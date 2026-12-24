using System.Collections.Generic;
using Faultline.Core;
using Faultline.Inventory;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Faultline.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject stashPanel;

        [Header("Main Buttons")]
        [SerializeField] private Button playSingleplayerBtn;
        [SerializeField] private Button playMultiplayerBtn;
        [SerializeField] private Button settingsBtn;
        [SerializeField] private Button quitBtn;
        [SerializeField] private Button inventoryBtn;

        [Header("Profile & Stash UI")]
        [SerializeField] private TMP_Text profileStatusText;
        [SerializeField] private Button stashCloseBtn;
        [SerializeField] private Transform stashItemsContainer;
        [SerializeField] private TMP_Text stashEmptyText;
        [SerializeField] private TMP_Text stashSummaryText;

        [Header("Settings Controls")]
        [SerializeField] private Slider mouseSensSlider;
        [SerializeField] private TMP_Text mouseSensValueText;
        [SerializeField] private Slider touchSensSlider;
        [SerializeField] private TMP_Text touchSensValueText;
        [SerializeField] private Button fpsToggleBtn;
        [SerializeField] private TMP_Text fpsValueText;
        [SerializeField] private Button langToggleBtn;
        [SerializeField] private TMP_Text langValueText;
        [SerializeField] private Button backBtn;

        [Header("Scene Names")]
        [SerializeField] private string singleplayerSceneName = "Level1";
        [SerializeField] private string multiplayerSceneName = "SampleScene";

        private readonly int[] fpsOptions = { 30, 60, 120 };
        private int fpsIndex = 1;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            LoadSavedSettings();
            BindEvents();
            RefreshProfileStatus();
            ShowMainPanel();
        }

        private void LoadSavedSettings()
        {
            float mouseSens = PlayerPrefs.GetFloat("Pref_MouseSens", 0.05f);
            float touchSens = PlayerPrefs.GetFloat("Pref_TouchSens", 0.15f);
            int savedFps = PlayerPrefs.GetInt("Pref_TargetFPS", 60);

            if (InputReader.Instance != null)
            {
                InputReader.Instance.MouseSensitivity = mouseSens;
                InputReader.Instance.TouchSensitivity = touchSens;
            }

            if (mouseSensSlider != null) mouseSensSlider.value = mouseSens;
            if (touchSensSlider != null) touchSensSlider.value = touchSens;

            for (int i = 0; i < fpsOptions.Length; i++)
            {
                if (fpsOptions[i] == savedFps) fpsIndex = i;
            }
            ApplyFPS(fpsOptions[fpsIndex]);

            UpdateSettingsLabels();
        }

        private void BindEvents()
        {
            if (playSingleplayerBtn != null) playSingleplayerBtn.onClick.AddListener(StartMultiplayerRaid);
            if (playMultiplayerBtn != null) playMultiplayerBtn.onClick.AddListener(StartMultiplayerRaid);
            if (settingsBtn != null) settingsBtn.onClick.AddListener(ShowSettingsPanel);
            if (quitBtn != null) quitBtn.onClick.AddListener(Application.Quit);
            if (backBtn != null) backBtn.onClick.AddListener(ShowMainPanel);
            if (inventoryBtn != null) inventoryBtn.onClick.AddListener(ToggleStashPanel);
            if (stashCloseBtn != null) stashCloseBtn.onClick.AddListener(CloseStashPanel);

            if (mouseSensSlider != null) mouseSensSlider.onValueChanged.AddListener(OnMouseSensChanged);
            if (touchSensSlider != null) touchSensSlider.onValueChanged.AddListener(OnTouchSensChanged);
            if (fpsToggleBtn != null) fpsToggleBtn.onClick.AddListener(CycleFPS);
            if (langToggleBtn != null) langToggleBtn.onClick.AddListener(ToggleLanguage);
        }

        private void StartMultiplayerRaid()
        {
            LoadingScreenManager.Instance?.Show("SECTOR 04 // TEST RANGE");
            var arenaNet = Faultline.Network.ArenaNetworkManager.singleton as Faultline.Network.ArenaNetworkManager;
            if (arenaNet == null)
            {
                arenaNet = FindFirstObjectByType<Faultline.Network.ArenaNetworkManager>();
            }

            if (arenaNet != null)
            {
                arenaNet.StartOrJoinRaid();
                return;
            }

            if (Mirror.NetworkManager.singleton != null)
            {
                if (!Mirror.NetworkServer.active && !Mirror.NetworkClient.active)
                {
                    Mirror.NetworkManager.singleton.StartHost();
                }
                else if (Mirror.NetworkServer.active && !Mirror.NetworkClient.active)
                {
                    Mirror.NetworkManager.singleton.StartClient();
                }
                return;
            }

            SceneManager.LoadScene(multiplayerSceneName);
        }

        private void OnMouseSensChanged(float val)
        {
            PlayerPrefs.SetFloat("Pref_MouseSens", val);
            if (InputReader.Instance != null) InputReader.Instance.MouseSensitivity = val;
            UpdateSettingsLabels();
        }

        private void OnTouchSensChanged(float val)
        {
            PlayerPrefs.SetFloat("Pref_TouchSens", val);
            if (InputReader.Instance != null) InputReader.Instance.TouchSensitivity = val;
            UpdateSettingsLabels();
        }

        private void CycleFPS()
        {
            fpsIndex = (fpsIndex + 1) % fpsOptions.Length;
            int newFps = fpsOptions[fpsIndex];
            PlayerPrefs.SetInt("Pref_TargetFPS", newFps);
            ApplyFPS(newFps);
            UpdateSettingsLabels();
        }

        private void ApplyFPS(int fps)
        {
            Application.targetFrameRate = fps;
        }

        private void ToggleLanguage()
        {
            GameLanguage next = LocalizationManager.CurrentLanguage == GameLanguage.EN ? GameLanguage.RU : GameLanguage.EN;
            LocalizationManager.SetLanguage(next);
            UpdateSettingsLabels();
        }

        private void UpdateSettingsLabels()
        {
            if (mouseSensValueText != null && mouseSensSlider != null)
                mouseSensValueText.text = mouseSensSlider.value.ToString("F2");

            if (touchSensValueText != null && touchSensSlider != null)
                touchSensValueText.text = touchSensSlider.value.ToString("F2");

            if (fpsValueText != null)
                fpsValueText.text = fpsOptions[fpsIndex].ToString();

            if (langValueText != null)
                langValueText.text = LocalizationManager.CurrentLanguage.ToString();
        }

        private void ShowMainPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (stashPanel != null) stashPanel.SetActive(false);
            RefreshProfileStatus();
        }

        private void ShowSettingsPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            if (stashPanel != null) stashPanel.SetActive(false);
        }

        private void ToggleStashPanel()
        {
            if (stashPanel == null) return;
            bool nextState = !stashPanel.activeSelf;
            if (nextState)
            {
                if (settingsPanel != null) settingsPanel.SetActive(false);
                if (mainPanel != null) mainPanel.SetActive(true);
                stashPanel.SetActive(true);
                RefreshStashUI();
            }
            else
            {
                CloseStashPanel();
            }
        }

        private void CloseStashPanel()
        {
            if (stashPanel != null) stashPanel.SetActive(false);
            RefreshProfileStatus();
        }

        public void RefreshProfileStatus()
        {
            StashSaveData stash = StashManager.LoadStash();
            int totalItems = 0;
            if (stash != null && stash.items != null)
            {
                for (int i = 0; i < stash.items.Count; i++)
                {
                    if (!stash.items[i].IsEmpty) totalItems += stash.items[i].count;
                }
            }

            int credits = StashManager.GetCredits();
            if (profileStatusText != null)
            {
                profileStatusText.text = $"CR {credits:N0} // STASH: {totalItems} ITEMS";
            }

            if (stashSummaryText != null)
            {
                stashSummaryText.text = $"CREDITS: CR {credits:N0}   //   TOTAL ITEMS: {totalItems}";
            }
        }

        public void RefreshStashUI()
        {
            RefreshProfileStatus();
            if (stashItemsContainer == null) return;

            for (int i = stashItemsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(stashItemsContainer.GetChild(i).gameObject);
            }

            StashSaveData stash = StashManager.LoadStash();
            List<ItemInstance> items = stash != null && stash.items != null ? stash.items : new List<ItemInstance>();

            int visibleCount = 0;
            for (int i = 0; i < items.Count; i++)
            {
                ItemInstance instance = items[i];
                if (instance.IsEmpty) continue;

                visibleCount++;
                CreateStashRow(instance, i);
            }

            if (stashEmptyText != null)
            {
                stashEmptyText.gameObject.SetActive(visibleCount == 0);
            }
        }

        private void CreateStashRow(ItemInstance instance, int itemIndex)
        {
            ItemData data = ItemDatabase.Get(instance.itemId);
            string displayName = data != null ? data.ItemName : instance.itemId;
            int unitPrice = data != null ? data.BasePrice : 0;
            int totalPrice = unitPrice * Mathf.Max(0, instance.count);

            GameObject row = new GameObject($"StashRow_{instance.itemId}", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(stashItemsContainer, false);

            var rowImage = row.GetComponent<Image>();
            rowImage.color = new Color(0.05f, 0.11f, 0.15f, 0.85f);

            var rowLe = row.GetComponent<LayoutElement>();
            rowLe.preferredHeight = 64f;
            rowLe.flexibleWidth = 1f;

            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 8, 8);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            // Icon
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            iconGo.transform.SetParent(row.transform, false);
            var iconLe = iconGo.GetComponent<LayoutElement>();
            iconLe.preferredWidth = 44f;
            iconLe.preferredHeight = 44f;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            if (data != null && data.Icon != null)
            {
                iconImg.sprite = data.Icon;
                iconImg.color = Color.white;
            }
            else
            {
                iconImg.color = new Color(0.18f, 0.78f, 0.88f, 0.28f);
            }

            // Name & count
            GameObject nameGo = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            nameGo.transform.SetParent(row.transform, false);
            var nameLe = nameGo.GetComponent<LayoutElement>();
            nameLe.flexibleWidth = 1f;
            nameLe.preferredHeight = 44f;
            var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
            nameTmp.text = $"{displayName.ToUpperInvariant()}  <color=#4CD7F0>x{instance.count}</color>";
            nameTmp.fontSize = 20f;
            nameTmp.alignment = TextAlignmentOptions.MidlineLeft;
            nameTmp.color = new Color(0.88f, 0.96f, 0.98f, 1f);

            // Price
            GameObject priceGo = new GameObject("Price", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(LayoutElement));
            priceGo.transform.SetParent(row.transform, false);
            var priceLe = priceGo.GetComponent<LayoutElement>();
            priceLe.preferredWidth = 140f;
            priceLe.preferredHeight = 44f;
            var priceTmp = priceGo.GetComponent<TextMeshProUGUI>();
            priceTmp.text = $"CR {totalPrice:N0}";
            priceTmp.fontSize = 18f;
            priceTmp.alignment = TextAlignmentOptions.MidlineRight;
            priceTmp.color = new Color(0.42f, 0.89f, 0.96f, 1f);

            // Sell Button
            GameObject sellGo = new GameObject("Btn_Sell", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            sellGo.transform.SetParent(row.transform, false);
            var sellLe = sellGo.GetComponent<LayoutElement>();
            sellLe.preferredWidth = 104f;
            sellLe.preferredHeight = 40f;
            var sellImg = sellGo.GetComponent<Image>();
            sellImg.color = new Color(0.08f, 0.42f, 0.50f, 0.95f);

            var sellBtn = sellGo.GetComponent<Button>();
            var colors = sellBtn.colors;
            colors.normalColor = new Color(0.08f, 0.42f, 0.50f, 0.95f);
            colors.highlightedColor = new Color(0.16f, 0.68f, 0.78f, 1f);
            colors.pressedColor = new Color(0.05f, 0.28f, 0.35f, 1f);
            sellBtn.colors = colors;

            GameObject sellLabelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            sellLabelGo.transform.SetParent(sellGo.transform, false);
            var labelRt = sellLabelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            var sellTmp = sellLabelGo.GetComponent<TextMeshProUGUI>();
            sellTmp.text = "SELL";
            sellTmp.fontSize = 16f;
            sellTmp.fontStyle = FontStyles.Bold;
            sellTmp.alignment = TextAlignmentOptions.Center;
            sellTmp.color = Color.white;

            string guidCopy = instance.uniqueGuid;
            int idxCopy = itemIndex;
            int priceCopy = unitPrice;
            sellBtn.onClick.AddListener(() =>
            {
                StashManager.SellItemStack(guidCopy, idxCopy, priceCopy);
                RefreshStashUI();
            });
        }
    }
}
