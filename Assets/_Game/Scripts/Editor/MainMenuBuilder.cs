using Faultline.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Faultline.Editor
{
    public static class MainMenuBuilder
    {
        [MenuItem("Tools/Faultline/Build Main Menu UI")]
        public static void BuildMenu()
        {
            EnsureEventSystem();

            MainMenuUI old = Object.FindFirstObjectByType<MainMenuUI>();
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Sprite panelSprite = UISpriteGenerator.GetRoundedPanelSprite();
            TMP_FontAsset boldFont = FindFont("Onest-Bold");
            TMP_FontAsset semiFont = FindFont("Onest-SemiBold") ?? boldFont;
            TMP_FontAsset medFont = FindFont("Onest-Medium") ?? semiFont;

            GameObject canvasObj = new GameObject("MainMenu_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            Image bg = CreateImage("Background", canvasObj.transform, null, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.06f, 0.07f, 0.09f));
            RectTransform safe = CreateSafeArea(bg.rectTransform);

            RectTransform mainPanel = CreatePanel("Main_Panel", safe, panelSprite, new Vector2(460, 440));
            CreateLocalizedText("Title", mainPanel, boldFont, new Vector2(0, 160), new Vector2(380, 56), "UI_TITLE", 44, Color.white);

            Button spBtn = CreateMenuButton("Btn_Singleplayer", mainPanel, panelSprite, semiFont, new Vector2(0, 65), "UI_PLAY_SP", new Color(0.22f, 0.72f, 0.48f));
            Button mpBtn = CreateMenuButton("Btn_Multiplayer", mainPanel, panelSprite, semiFont, new Vector2(0, -10), "UI_PLAY_MP", new Color(0.22f, 0.48f, 0.92f));
            Button setBtn = CreateMenuButton("Btn_Settings", mainPanel, panelSprite, semiFont, new Vector2(0, -85), "UI_SETTINGS", new Color(0.20f, 0.22f, 0.27f));
            Button quitBtn = CreateMenuButton("Btn_Quit", mainPanel, panelSprite, semiFont, new Vector2(0, -160), "UI_QUIT", new Color(0.16f, 0.17f, 0.21f));

            RectTransform settingsPanel = CreatePanel("Settings_Panel", safe, panelSprite, new Vector2(540, 480));
            CreateLocalizedText("Settings_Title", settingsPanel, boldFont, new Vector2(0, 185), new Vector2(400, 44), "UI_SETTINGS", 32, Color.white);

            Slider mouseSlider = CreateSliderRow("MouseSens", settingsPanel, panelSprite, medFont, boldFont, 110, "UI_MOUSE_SENS", 0.01f, 0.3f, 0.05f, out TMP_Text mouseVal);
            Slider touchSlider = CreateSliderRow("TouchSens", settingsPanel, panelSprite, medFont, boldFont, 35, "UI_TOUCH_SENS", 0.05f, 0.6f, 0.15f, out TMP_Text touchVal);

            Button fpsBtn = CreateToggleRow("TargetFPS", settingsPanel, panelSprite, medFont, boldFont, -40, "UI_TARGET_FPS", "60", out TMP_Text fpsVal);
            Button langBtn = CreateToggleRow("Language", settingsPanel, panelSprite, medFont, boldFont, -110, "UI_LANGUAGE", "EN", out TMP_Text langVal);
            Button backBtn = CreateMenuButton("Btn_Back", settingsPanel, panelSprite, semiFont, new Vector2(0, -185), "UI_BACK", new Color(0.22f, 0.25f, 0.31f));

            MainMenuUI ui = canvasObj.AddComponent<MainMenuUI>();
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("mainPanel").objectReferenceValue = mainPanel.gameObject;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel.gameObject;
            so.FindProperty("playSingleplayerBtn").objectReferenceValue = spBtn;
            so.FindProperty("playMultiplayerBtn").objectReferenceValue = mpBtn;
            so.FindProperty("settingsBtn").objectReferenceValue = setBtn;
            so.FindProperty("quitBtn").objectReferenceValue = quitBtn;
            so.FindProperty("mouseSensSlider").objectReferenceValue = mouseSlider;
            so.FindProperty("mouseSensValueText").objectReferenceValue = mouseVal;
            so.FindProperty("touchSensSlider").objectReferenceValue = touchSlider;
            so.FindProperty("touchSensValueText").objectReferenceValue = touchVal;
            so.FindProperty("fpsToggleBtn").objectReferenceValue = fpsBtn;
            so.FindProperty("fpsValueText").objectReferenceValue = fpsVal;
            so.FindProperty("langToggleBtn").objectReferenceValue = langBtn;
            so.FindProperty("langValueText").objectReferenceValue = langVal;
            so.FindProperty("backBtn").objectReferenceValue = backBtn;
            so.ApplyModifiedProperties();

            Debug.Log("Главное меню Faultline с настройками и локализацией (EN/RU) создано!");
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esObj.AddComponent<InputSystemUIInputModule>();

            string[] guids = AssetDatabase.FindAssets("t:InputActionAsset");
            if (guids.Length > 0)
            {
                uiModule.actionsAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        private static TMP_FontAsset FindFont(string filter)
        {
            string[] guids = AssetDatabase.FindAssets($"{filter} t:TMP_FontAsset");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0])) : TMP_Settings.defaultFontAsset;
        }

        private static RectTransform CreateSafeArea(Transform parent)
        {
            GameObject go = new GameObject("SafeArea");
            RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private static RectTransform CreatePanel(string name, Transform parent, Sprite sprite, Vector2 size)
        {
            Image img = CreateImage(name, parent, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(0.10f, 0.11f, 0.14f, 0.95f));
            img.type = Image.Type.Sliced;
            return img.rectTransform;
        }

        private static Button CreateMenuButton(string name, Transform parent, Sprite sprite, TMP_FontAsset font, Vector2 pos, string locKey, Color color)
        {
            Image img = CreateImage(name, parent, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(380, 56), color);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;

            Button btn = img.gameObject.AddComponent<Button>();
            CreateLocalizedText("Label", img.rectTransform, font, Vector2.zero, new Vector2(360, 50), locKey, 22, Color.white);
            return btn;
        }

        private static Slider CreateSliderRow(string name, Transform parent, Sprite sprite, TMP_FontAsset labelFont, TMP_FontAsset valFont, float y, string key, float min, float max, float def, out TMP_Text valText)
        {
            CreateLocalizedText($"{name}_Label", parent, labelFont, new Vector2(-60, y + 18), new Vector2(320, 26), key, 18, new Color(0.75f, 0.78f, 0.84f), TextAlignmentOptions.Left);
            valText = CreateRawText($"{name}_Val", parent, valFont, new Vector2(180, y + 18), new Vector2(80, 26), def.ToString("F2"), 18, Color.white, TextAlignmentOptions.Right);

            GameObject sliderObj = new GameObject($"{name}_Slider");
            RectTransform rt = (RectTransform)sliderObj.AddComponent(typeof(RectTransform));
            rt.SetParent(parent, false);
            rt.anchoredPosition = new Vector2(0, y - 10);
            rt.sizeDelta = new Vector2(440, 22);

            Slider slider = sliderObj.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = def;

            Image bg = CreateImage("Bg", rt, sprite, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.12f));
            bg.type = Image.Type.Sliced;

            Image fill = CreateImage("Fill", rt, sprite, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.28f, 0.82f, 0.56f));
            fill.type = Image.Type.Sliced;
            slider.fillRect = fill.rectTransform;

            return slider;
        }

        private static Button CreateToggleRow(string name, Transform parent, Sprite sprite, TMP_FontAsset labelFont, TMP_FontAsset valFont, float y, string key, string defVal, out TMP_Text valText)
        {
            CreateLocalizedText($"{name}_Label", parent, labelFont, new Vector2(-70, y), new Vector2(300, 36), key, 20, new Color(0.82f, 0.85f, 0.90f), TextAlignmentOptions.Left);

            Image btnImg = CreateImage($"{name}_Btn", parent, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150, y), new Vector2(140, 44), new Color(0.20f, 0.23f, 0.29f));
            btnImg.type = Image.Type.Sliced;
            btnImg.raycastTarget = true;

            Button btn = btnImg.gameObject.AddComponent<Button>();
valText = CreateRawText("Value", btnImg.rectTransform, valFont, Vector2.zero, new Vector2(120, 40), defVal, 20, Color.white, TextAlignmentOptions.Center);
return btn;
}
private static void CreateLocalizedText(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 size, string key, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Center)
{
TMP_Text tmp = CreateRawText(name, parent, font, pos, size, key, fontSize, color, align);
LocalizedTMPText loc = (LocalizedTMPText)tmp.gameObject.AddComponent(typeof(LocalizedTMPText));
loc.SetKey(key);
}
private static TMP_Text CreateRawText(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 size, string text, float fontSize, Color color, TextAlignmentOptions align)
{
GameObject go = new GameObject(name);
RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
rt.SetParent(parent, false);
rt.anchoredPosition = pos;
rt.sizeDelta = size;
TextMeshProUGUI tmp = (TextMeshProUGUI)go.AddComponent(typeof(TextMeshProUGUI));
if (font != null) tmp.font = font;
tmp.text = text;
tmp.fontSize = fontSize;
tmp.color = color;
tmp.alignment = align;
tmp.raycastTarget = false;
return tmp;
}
private static Image CreateImage(string name, Transform parent, Sprite sprite, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
{
GameObject go = new GameObject(name);
RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
rt.SetParent(parent, false);
rt.anchorMin = anchorMin;
rt.anchorMax = anchorMax;
rt.anchoredPosition = pos;
rt.sizeDelta = size;
Image img = (Image)go.AddComponent(typeof(Image));
img.sprite = sprite;
img.color = color;
img.raycastTarget = false;
return img;
}
}
}