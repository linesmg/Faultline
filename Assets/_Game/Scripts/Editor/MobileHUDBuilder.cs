using Faultline.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Faultline.Editor
{
    public static class MobileHUDBuilder
    {
        [MenuItem("Tools/Faultline/Build Mobile Touch HUD")]
        public static void BuildTouchHUD()
        {
            PlayerHUD hud = (PlayerHUD)Object.FindFirstObjectByType(typeof(PlayerHUD));
            if (hud == null)
            {
                Debug.LogWarning("PlayerHUD не найден на текущей сцене!");
                return;
            }

            Transform safeArea = hud.transform.Find("SafeArea") ?? hud.transform;

            MobileControlsUI old = (MobileControlsUI)Object.FindFirstObjectByType(typeof(MobileControlsUI));
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Sprite circleSprite = UISpriteGenerator.GetCircleDotSprite();
            TMP_FontAsset font = FindFont();

            GameObject root = new GameObject("MobileControls_Root");
            RectTransform rootRt = (RectTransform)root.AddComponent(typeof(RectTransform));
            rootRt.SetParent(safeArea, false);
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.SetAsFirstSibling();

            // 1. Правая зона для поворота камеры пальцем
            GameObject lookZone = new GameObject("TouchLook_Zone");
            RectTransform lookRt = (RectTransform)lookZone.AddComponent(typeof(RectTransform));
            lookRt.SetParent(rootRt, false);
            lookRt.anchorMin = new Vector2(0.38f, 0f);
            lookRt.anchorMax = Vector2.one;
            lookRt.offsetMin = Vector2.zero;
            lookRt.offsetMax = Vector2.zero;
            Image lookImg = (Image)lookZone.AddComponent(typeof(Image));
            lookImg.color = new Color(0f, 0f, 0f, 0f);
            lookZone.AddComponent(typeof(TouchLookZone));

            // 2. Левая зона виртуального джойстика
            GameObject joyArea = new GameObject("Joystick_Zone");
            RectTransform joyAreaRt = (RectTransform)joyArea.AddComponent(typeof(RectTransform));
            joyAreaRt.SetParent(rootRt, false);
            joyAreaRt.anchorMin = Vector2.zero;
            joyAreaRt.anchorMax = new Vector2(0.38f, 0.75f);
            joyAreaRt.offsetMin = Vector2.zero;
            joyAreaRt.offsetMax = Vector2.zero;
            Image joyAreaImg = (Image)joyArea.AddComponent(typeof(Image));
            joyAreaImg.color = new Color(0f, 0f, 0f, 0f);

            RectTransform joyBg = CreateCircle("Joystick_Bg", joyAreaRt, circleSprite, new Vector2(0f, 0f), new Vector2(180f, 180f), new Vector2(140f, 140f), new Color(1f, 1f, 1f, 0.14f));
            RectTransform joyHandle = CreateCircle("Joystick_Handle", joyBg, circleSprite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f), new Color(1f, 1f, 1f, 0.45f));

            VirtualJoystick joystick = (VirtualJoystick)joyArea.AddComponent(typeof(VirtualJoystick));
            SerializedObject joySo = new SerializedObject(joystick);
            joySo.FindProperty("background").objectReferenceValue = joyBg;
            joySo.FindProperty("handle").objectReferenceValue = joyHandle;
            joySo.ApplyModifiedProperties();

            // 3. Тактические кнопки справа
            RectTransform fireRt = CreateCircle("Btn_Fire", rootRt, circleSprite, new Vector2(1f, 0f), new Vector2(-135f, 155f), new Vector2(108f, 108f), new Color(0.95f, 0.25f, 0.28f, 0.45f));
            CreateBtnLabel(fireRt, font, "fire", 20);
            EventTrigger fireTrigger = (EventTrigger)fireRt.gameObject.AddComponent(typeof(EventTrigger));

            Button jumpBtn = CreateActionButton("Btn_Jump", rootRt, circleSprite, font, new Vector2(-115f, 295f), 74f, "jump", new Color(1f, 1f, 1f, 0.18f));
            Button crouchBtn = CreateActionButton("Btn_Crouch", rootRt, circleSprite, font, new Vector2(-245f, 125f), 70f, "crouch", new Color(1f, 1f, 1f, 0.18f));
            Button reloadBtn = CreateActionButton("Btn_Reload", rootRt, circleSprite, font, new Vector2(-220f, 235f), 68f, "reload", new Color(1f, 1f, 1f, 0.18f));

            MobileControlsUI controls = (MobileControlsUI)root.AddComponent(typeof(MobileControlsUI));
            SerializedObject ctrlSo = new SerializedObject(controls);
            ctrlSo.FindProperty("fireButtonTrigger").objectReferenceValue = fireTrigger;
            ctrlSo.FindProperty("jumpButton").objectReferenceValue = jumpBtn;
            ctrlSo.FindProperty("crouchButton").objectReferenceValue = crouchBtn;
            ctrlSo.FindProperty("reloadButton").objectReferenceValue = reloadBtn;
            ctrlSo.ApplyModifiedProperties();

            Debug.Log("Мобильный Touch HUD с джойстиком и кнопками создан!");
        }

        private static Button CreateActionButton(string name, RectTransform parent, Sprite sprite, TMP_FontAsset font, Vector2 pos, float size, string label, Color color)
        {
            RectTransform rt = CreateCircle(name, parent, sprite, new Vector2(1f, 0f), pos, new Vector2(size, size), color);
            CreateBtnLabel(rt, font, label, 15);
            return (Button)rt.gameObject.AddComponent(typeof(Button));
        }

        private static RectTransform CreateCircle(string name, RectTransform parent, Sprite sprite, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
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
            return rt;
        }

        private static void CreateBtnLabel(RectTransform parent, TMP_FontAsset font, string text, float size)
        {
            GameObject go = new GameObject("Label");
            RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TextMeshProUGUI tmp = (TextMeshProUGUI)go.AddComponent(typeof(TextMeshProUGUI));
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        private static TMP_FontAsset FindFont()
        {
            string[] guids = AssetDatabase.FindAssets("Onest-SemiBold t:TMP_FontAsset");
            return guids.Length > 0 ? (TMP_FontAsset)AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[0]), typeof(TMP_FontAsset)) : TMP_Settings.defaultFontAsset;
        }
    }
}
