using Faultline.Player;
using Faultline.UI;
using Faultline.Weapons;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Faultline.Editor
{
    public static class FullHUDPolishBuilder
    {
        [MenuItem("Tools/Faultline/Polish Full Game & Mobile HUD")]
        public static void PolishAllHUD()
        {
            PlayerHUD hud = (PlayerHUD)Object.FindFirstObjectByType(typeof(PlayerHUD));
            if (hud == null)
            {
                Debug.LogError("PlayerHUD не найден на сцене!");
                return;
            }

            Transform safeArea = hud.transform.Find("SafeArea") ?? hud.transform;

            CleanupOldElement(safeArea, "HP_Card");
            CleanupOldElement(safeArea, "Ammo_Card");
            CleanupOldElement(safeArea, "MobileControls_Root");
            CleanupOldElement(safeArea, "MatchScore_Card");

            Sprite panelSprite = UISpriteGenerator.GetRoundedPanelSprite();
            Sprite circleSprite = UISpriteGenerator.GetCircleDotSprite();
            TMP_FontAsset boldFont = FindFont("Onest-Bold");
            TMP_FontAsset medFont = FindFont("Onest-Medium") ?? boldFont;

            // 1. Чистая карточка HP (верхний левый угол на мобильных или аккуратный нижний без наездов)
            RectTransform hpCard = CreateCard("HP_Card", safeArea, panelSprite, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(32f, 28f), new Vector2(210f, 76f));
            CreateText("HP_Label", hpCard, medFont, new Vector2(-58f, 20f), new Vector2(60f, 20f), "hp", 13, new Color(0.60f, 0.65f, 0.72f), TextAlignmentOptions.Left);
            TMP_Text hpVal = CreateText("HP_Value", hpCard, boldFont, new Vector2(0f, -4f), new Vector2(176f, 38f), "100", 32, Color.white, TextAlignmentOptions.Left);

            Image barBg = CreateRawImage("Bar_Bg", hpCard, panelSprite, new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(176f, 5f), new Color(1f, 1f, 1f, 0.14f));
            barBg.type = Image.Type.Sliced;
            Image barFill = CreateRawImage("Bar_Fill", barBg.rectTransform, panelSprite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(176f, 5f), new Color(0.28f, 0.85f, 0.56f));
            barFill.type = Image.Type.Filled;
            barFill.fillMethod = Image.FillMethod.Horizontal;

            // 2. Чистая карточка AMMO (справа вверху под киллфидом, чтобы не мешать большим пальцам внизу)
            RectTransform ammoCard = CreateCard("Ammo_Card", safeArea, panelSprite, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-32f, -86f), new Vector2(190f, 68f));
            CreateText("Ammo_Label", ammoCard, medFont, new Vector2(46f, 18f), new Vector2(64f, 18f), "ammo", 13, new Color(0.60f, 0.65f, 0.72f), TextAlignmentOptions.Right);
            TMP_Text ammoCur = CreateText("Ammo_Cur", ammoCard, boldFont, new Vector2(-26f, -6f), new Vector2(90f, 36f), "30", 30, Color.white, TextAlignmentOptions.Right);
            TMP_Text ammoMax = CreateText("Ammo_Max", ammoCard, medFont, new Vector2(48f, -9f), new Vector2(64f, 26f), "/ 30", 18, new Color(0.65f, 0.70f, 0.78f), TextAlignmentOptions.Left);

            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("healthText").objectReferenceValue = hpVal;
            hudSo.FindProperty("healthFillBar").objectReferenceValue = barFill;
            hudSo.FindProperty("ammoCurrentText").objectReferenceValue = ammoCur;
            hudSo.FindProperty("ammoMaxText").objectReferenceValue = ammoMax;
            hudSo.ApplyModifiedProperties();

            // 3. Если это PvP арена — пересобираем счёт с фиксированными цифрами без скачков
            Match1v1HUD matchHud = (Match1v1HUD)hud.GetComponent(typeof(Match1v1HUD));
            if (matchHud != null)
            {
                BuildFixedMatchScoreboard(safeArea, panelSprite, boldFont, medFont, matchHud);
            }

            // 4. Крупный PUBG-стиль Mobile HUD с твоими векторными иконками
            BuildPubgMobileControls(safeArea, circleSprite, boldFont);

            Debug.Log("Весь боевой и мобильный HUD пересобран в стиле PUBG Mobile без наездов текста!");
        }

        private static void BuildFixedMatchScoreboard(Transform safeArea, Sprite panelSprite, TMP_FontAsset boldFont, TMP_FontAsset medFont, Match1v1HUD matchHud)
        {
            RectTransform card = CreateCard("MatchScore_Card", safeArea, panelSprite, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(230f, 74f));

            TMP_Text redTxt = CreateText("Red_Score", card, boldFont, new Vector2(-52f, 13f), new Vector2(70f, 38f), "0", 30, new Color(1f, 0.32f, 0.35f), TextAlignmentOptions.Center);
            CreateText("Colon", card, boldFont, new Vector2(0f, 15f), new Vector2(24f, 38f), ":", 28, new Color(0.8f, 0.84f, 0.9f), TextAlignmentOptions.Center);
            TMP_Text blueTxt = CreateText("Blue_Score", card, boldFont, new Vector2(52f, 13f), new Vector2(70f, 38f), "0", 30, new Color(0.32f, 0.62f, 1f), TextAlignmentOptions.Center);

            TMP_Text timerTxt = CreateText("Timer_Text", card, medFont, new Vector2(0f, -18f), new Vector2(160f, 24f), "01:30", 17, new Color(0.75f, 0.80f, 0.88f), TextAlignmentOptions.Center);
            TMP_Text statusTxt = CreateText("Status_Text", card, boldFont, new Vector2(0f, -62f), new Vector2(460f, 34f), "waiting for opponent...", 22, new Color(0.98f, 0.78f, 0.24f), TextAlignmentOptions.Center);

            SerializedObject so = new SerializedObject(matchHud);
            so.FindProperty("redScoreText").objectReferenceValue = redTxt;
            so.FindProperty("blueScoreText").objectReferenceValue = blueTxt;
            so.FindProperty("timerText").objectReferenceValue = timerTxt;
            so.FindProperty("statusText").objectReferenceValue = statusTxt;
            so.ApplyModifiedProperties();
        }

        private static void BuildPubgMobileControls(Transform safeArea, Sprite circleSprite, TMP_FontAsset font)
        {
            Sprite fireIcon = LoadSprite("icon_fire");
            Sprite jumpIcon = LoadSprite("icon_jump");
            Sprite crouchIcon = LoadSprite("icon_crouch");
            Sprite reloadIcon = LoadSprite("icon_reload");

            GameObject root = new GameObject("MobileControls_Root");
            RectTransform rootRt = (RectTransform)root.AddComponent(typeof(RectTransform));
            rootRt.SetParent(safeArea, false);
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.SetAsFirstSibling();

            // Зона обзора справа
            GameObject lookZone = new GameObject("TouchLook_Zone");
            RectTransform lookRt = (RectTransform)lookZone.AddComponent(typeof(RectTransform));
            lookRt.SetParent(rootRt, false);
            lookRt.anchorMin = new Vector2(0.36f, 0f);
            lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = Vector2.zero;
            lookRt.offsetMax = Vector2.zero;
            Image lookImg = (Image)lookZone.AddComponent(typeof(Image));
            lookImg.color = Color.clear;
            lookZone.AddComponent(typeof(TouchLookZone));

            // Левый джойстик
            GameObject joyArea = new GameObject("Joystick_Zone");
            RectTransform joyAreaRt = (RectTransform)joyArea.AddComponent(typeof(RectTransform));
            joyAreaRt.SetParent(rootRt, false);
            joyAreaRt.anchorMin = Vector2.zero;
            joyAreaRt.anchorMax = new Vector2(0.36f, 0.72f);
            joyAreaRt.offsetMin = Vector2.zero;
            joyAreaRt.offsetMax = Vector2.zero;
            Image joyAreaImg = (Image)joyArea.AddComponent(typeof(Image));
            joyAreaImg.color = Color.clear;

            RectTransform joyBg = CreatePubgCircle("Joystick_Bg", joyAreaRt, circleSprite, Vector2.zero, new Vector2(210f, 210f), 175f, new Color(0.08f, 0.09f, 0.12f, 0.38f));
            RectTransform joyHandle = CreatePubgCircle("Joystick_Handle", joyBg, circleSprite, new Vector2(0.5f, 0.5f), Vector2.zero, 68f, new Color(1f, 1f, 1f, 0.45f));

            VirtualJoystick joystick = (VirtualJoystick)joyArea.AddComponent(typeof(VirtualJoystick));
            SerializedObject joySo = new SerializedObject(joystick);
            joySo.FindProperty("background").objectReferenceValue = joyBg;
            joySo.FindProperty("handle").objectReferenceValue = joyHandle;
            joySo.FindProperty("handleRange").floatValue = 75f;
            joySo.ApplyModifiedProperties();

            // 1. Большая кнопка стрельбы справа (под большой палец)
            RectTransform fireRightRt = CreatePubgCircle("Btn_Fire_Right", rootRt, circleSprite, new Vector2(1f, 0f), new Vector2(-175f, 195f), 146f, new Color(0.92f, 0.24f, 0.28f, 0.48f));
            AttachIcon(fireRightRt, fireIcon, font, "FIRE", 82f);
            EventTrigger fireRightTrig = (EventTrigger)fireRightRt.gameObject.AddComponent(typeof(EventTrigger));

            // 2. Дополнительная кнопка стрельбы слева сверху (для игры в 3-4 пальца как в PUBG)
            RectTransform fireLeftRt = CreatePubgCircle("Btn_Fire_Left", rootRt, circleSprite, new Vector2(0f, 1f), new Vector2(130f, -150f), 116f, new Color(0.92f, 0.24f, 0.28f, 0.42f));
            AttachIcon(fireLeftRt, fireIcon, font, "FIRE", 64f);
            EventTrigger fireLeftTrig = (EventTrigger)fireLeftRt.gameObject.AddComponent(typeof(EventTrigger));

            // 3. Кнопки Прыжок, Присяд, Перезарядка дугой вокруг правой кнопки огня
            Button jumpBtn = CreateIconActionBtn("Btn_Jump", rootRt, circleSprite, jumpIcon, font, "JUMP", new Vector2(-120f, 365f), 94f, out _);
            Button crouchBtn = CreateIconActionBtn("Btn_Crouch", rootRt, circleSprite, crouchIcon, font, "CROUCH", new Vector2(-335f, 145f), 94f, out Image crouchBg);
Button reloadBtn = CreateIconActionBtn("Btn_Reload", rootRt, circleSprite, reloadIcon, font, "RELOAD", new Vector2(-285f, 295f), 88f, out _);
MobileControlsUI controls = (MobileControlsUI)root.AddComponent(typeof(MobileControlsUI));
SerializedObject ctrlSo = new SerializedObject(controls);
ctrlSo.FindProperty("fireRightTrigger").objectReferenceValue = fireRightTrig;
ctrlSo.FindProperty("fireLeftTrigger").objectReferenceValue = fireLeftTrig;
ctrlSo.FindProperty("jumpButton").objectReferenceValue = jumpBtn;
ctrlSo.FindProperty("crouchButton").objectReferenceValue = crouchBtn;
ctrlSo.FindProperty("reloadButton").objectReferenceValue = reloadBtn;
ctrlSo.FindProperty("crouchBgImage").objectReferenceValue = crouchBg;
ctrlSo.ApplyModifiedProperties();
}
private static Button CreateIconActionBtn(string name, RectTransform parent, Sprite circle, Sprite icon, TMP_FontAsset font, string fallback, Vector2 pos, float size, out Image bgImg)
{
RectTransform rt = CreatePubgCircle(name, parent, circle, new Vector2(1f, 0f), pos, size, new Color(0.08f, 0.09f, 0.12f, 0.55f));
bgImg = (Image)rt.GetComponent(typeof(Image));
AttachIcon(rt, icon, font, fallback, size * 0.56f);
return (Button)rt.gameObject.AddComponent(typeof(Button));
}
private static void AttachIcon(RectTransform parent, Sprite icon, TMP_FontAsset font, string fallback, float iconSize)
{
if (icon != null)
{
Image img = CreateRawImage("Icon", parent, icon, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(iconSize, iconSize), new Color(1f, 1f, 1f, 0.92f));
img.preserveAspect = true;
}
else
{
CreateText("Label", parent, font, Vector2.zero, new Vector2(iconSize * 1.4f, 36f), fallback, 16, Color.white, TextAlignmentOptions.Center);
}
}
private static RectTransform CreatePubgCircle(string name, RectTransform parent, Sprite circle, Vector2 anchor, Vector2 pos, float size, Color bgColor)
{
Image img = CreateRawImage(name, parent, circle, anchor, pos, new Vector2(size, size), bgColor);
img.raycastTarget = true;
Outline outline = (Outline)img.gameObject.AddComponent(typeof(Outline));
outline.effectColor = new Color(1f, 1f, 1f, 0.35f);
outline.effectDistance = new Vector2(2f, -2f);
return img.rectTransform;
}
private static RectTransform CreateCard(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
{
Image img = CreateRawImage(name, parent, sprite, anchor, pos, size, new Color(0.08f, 0.09f, 0.12f, 0.82f));
img.type = Image.Type.Sliced;
img.rectTransform.pivot = pivot;
return img.rectTransform;
}
private static Image CreateRawImage(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
{
GameObject go = new GameObject(name);
RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
rt.SetParent(parent, false);
rt.anchorMin = anchor;
rt.anchorMax = anchor;
rt.anchoredPosition = pos;
rt.sizeDelta = size;
Image img = (Image)go.AddComponent(typeof(Image));
img.sprite = sprite;
img.color = color;
img.raycastTarget = false;
return img;
}
private static TMP_Text CreateText(string name, Transform parent, TMP_FontAsset font, Vector2 pos, Vector2 size, string text, float fontSize, Color color, TextAlignmentOptions align)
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
private static void CleanupOldElement(Transform parent, string name)
{
Transform existing = parent.Find(name);
if (existing != null) Object.DestroyImmediate(existing.gameObject);
}
private static Sprite LoadSprite(string spriteName)
{
string[] guids = AssetDatabase.FindAssets($"{spriteName} t:Sprite", new[] { "Assets/_Game/Art/UI" });
return guids.Length > 0 ? (Sprite)AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[0]), typeof(Sprite)) : null;
}
private static TMP_FontAsset FindFont(string filter)
{
string[] guids = AssetDatabase.FindAssets($"{filter} t:TMP_FontAsset");
return guids.Length > 0 ? (TMP_FontAsset)AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[0]), typeof(TMP_FontAsset)) : TMP_Settings.defaultFontAsset;
}
}
}