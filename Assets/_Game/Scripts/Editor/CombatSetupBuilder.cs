using Faultline.Core;
using Faultline.Player;
using Faultline.UI;
using Faultline.Weapons;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Faultline.Editor
{
    public static class CombatSetupBuilder
    {
        [MenuItem("Tools/Faultline/Setup HUD & Target Dummy")]
        public static void SetupCombatPrototype()
        {
            EnsureEventSystem();
            CreateHUD();
            CreateTargetDummy();
            Debug.Log("Тактический HUD, хитмаркеры и мишень успешно собраны!");
        }

        private static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esObj.AddComponent<InputSystemUIInputModule>();

            string[] guids = AssetDatabase.FindAssets("t:InputActionAsset");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                uiModule.actionsAsset = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>(path);
            }
        }

        private static TMP_FontAsset FindProjectFont()
        {
            string[] onestGuids = AssetDatabase.FindAssets("Onest t:TMP_FontAsset");
            if (onestGuids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(onestGuids[0]));
            }
            return TMP_Settings.defaultFontAsset;
        }

        private static void SafeSetProperty(SerializedObject so, string name, Object value)
        {
            SerializedProperty prop = so.FindProperty(name);
            if (prop != null)
                prop.objectReferenceValue = value;
            else
                Debug.LogWarning($"Property '{name}' not found in {so.targetObject.GetType().Name}");
        }

        private static void CreateHUD()
        {
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
            foreach (Canvas c in canvases)
            {
                if (c.name == "StaticHUD_Canvas" || c.name == "DynamicHUD_Canvas")
                {
                    Object.DestroyImmediate(c.gameObject);
                }
            }

            Sprite panelSprite = UISpriteGenerator.GetRoundedPanelSprite();
            Sprite hitSprite = UISpriteGenerator.GetHitmarkerSprite();
            Sprite dotSprite = UISpriteGenerator.GetCircleDotSprite();
            TMP_FontAsset font = FindProjectFont();

            GameObject staticCanvasObj = new GameObject("StaticHUD_Canvas");
            Canvas staticCanvas = staticCanvasObj.AddComponent<Canvas>();
            staticCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            staticCanvas.sortingOrder = 0;
            CanvasScaler staticScaler = staticCanvasObj.AddComponent<CanvasScaler>();
            staticScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            staticScaler.referenceResolution = new Vector2(1920, 1080);
            staticScaler.matchWidthOrHeight = 0.5f;

            RectTransform staticSafe = CreateSafeContainer(staticCanvasObj.transform);
            CreateTacticalCrosshair(staticSafe, dotSprite);

            GameObject dynamicCanvasObj = new GameObject("DynamicHUD_Canvas");
            Canvas dynamicCanvas = dynamicCanvasObj.AddComponent<Canvas>();
            dynamicCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            dynamicCanvas.sortingOrder = 1;
            CanvasScaler dynScaler = dynamicCanvasObj.AddComponent<CanvasScaler>();
            dynScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            dynScaler.referenceResolution = new Vector2(1920, 1080);
            dynScaler.matchWidthOrHeight = 0.5f;
            dynamicCanvasObj.AddComponent<GraphicRaycaster>();

            RectTransform dynSafe = CreateSafeContainer(dynamicCanvasObj.transform);

            GameObject hitObj = new GameObject("Hitmarker");
            RectTransform hitRt = hitObj.AddComponent<RectTransform>();
            hitRt.SetParent(dynSafe, false);
            hitRt.anchoredPosition = Vector2.zero;
            hitRt.sizeDelta = new Vector2(38, 38);
            Image hitImg = hitObj.AddComponent<Image>();
            hitImg.sprite = hitSprite;
            hitImg.raycastTarget = false;
            CanvasGroup hitGroup = hitObj.AddComponent<CanvasGroup>();
            hitGroup.alpha = 0f;
            hitGroup.blocksRaycasts = false;
            hitGroup.interactable = false;

            RectTransform hpCard = CreateCard("Health_Card", dynSafe, panelSprite, new Vector2(0, 0), new Vector2(0, 0), new Vector2(44, 36), new Vector2(240, 76));
            CreateTMPText("HP_Label", hpCard, font, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(80, 22), "hp", 16, FontStyles.Normal, new Color(0.6f, 0.64f, 0.7f), TextAlignmentOptions.TopLeft);
            TMP_Text hpText = CreateTMPText("HP_Value", hpCard, font, new Vector2(0, 0), new Vector2(0, 0), new Vector2(18, 14), new Vector2(140, 44), "100", 40, FontStyles.Bold, new Color(0.95f, 0.96f, 0.98f), TextAlignmentOptions.BottomLeft);

            Image barBg = CreateUIImage("HP_BarBg", hpCard, panelSprite, new Vector2(0, 0), new Vector2(0, 0), new Vector2(18, 8), new Vector2(204, 6), new Color(1f, 1f, 1f, 0.12f));
            barBg.type = Image.Type.Sliced;

            Image hpFill = CreateUIImage("HP_BarFill", barBg.rectTransform, null, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(204, 6), new Color(0.28f, 0.82f, 0.56f));
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillAmount = 1f;

            RectTransform ammoCard = CreateCard("Ammo_Card", dynSafe, panelSprite, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-44, 36), new Vector2(220, 76));
            CreateTMPText("Ammo_Label", ammoCard, font, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-18, -10), new Vector2(100, 22), "ammo", 16, FontStyles.Normal, new Color(0.6f, 0.64f, 0.7f), TextAlignmentOptions.TopRight);
            TMP_Text ammoCurrent = CreateTMPText("Ammo_Current", ammoCard, font, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-78, 12), new Vector2(120, 46), "30", 42, FontStyles.Bold, new Color(0.95f, 0.96f, 0.98f), TextAlignmentOptions.BottomRight);
            TMP_Text ammoMax = CreateTMPText("Ammo_Max", ammoCard, font, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-18, 15), new Vector2(65, 30), "/ 30", 22, FontStyles.Normal, new Color(0.55f, 0.59f, 0.66f), TextAlignmentOptions.BottomRight);

            PlayerHUD hud = dynamicCanvasObj.AddComponent<PlayerHUD>();
            SerializedObject so = new SerializedObject(hud);
            SafeSetProperty(so, "healthText", hpText);
            SafeSetProperty(so, "healthFillBar", hpFill);
            SafeSetProperty(so, "ammoCurrentText", ammoCurrent);
            SafeSetProperty(so, "ammoMaxText", ammoMax);
            SafeSetProperty(so, "hitmarkerImage", hitImg);
            // hitmarkerGroup отсутствует в PlayerHUD — не назначаем

            RigidController player = Object.FindFirstObjectByType<RigidController>();
            if (player != null)
            {
                SafeSetProperty(so, "targetHealth", player.GetComponent<PlayerHealth>());
                SafeSetProperty(so, "targetWeapons", player.GetComponent<WeaponController>());
            }
            so.ApplyModifiedProperties();

            CreateQuickLobbyPanel(dynSafe, panelSprite, font);
        }

        private static void CreateTacticalCrosshair(RectTransform parent, Sprite dotSprite)
        {
            GameObject root = new GameObject("Crosshair");
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(32, 32);

            Color lineCol = new Color(0.96f, 0.98f, 1f, 0.92f);
            AddCrosshairTick(rt, "Dot", dotSprite, Vector2.zero, new Vector2(3, 3), lineCol);
            AddCrosshairTick(rt, "Top", null, new Vector2(0, 8), new Vector2(2, 7), lineCol);
            AddCrosshairTick(rt, "Bottom", null, new Vector2(0, -8), new Vector2(2, 7), lineCol);
            AddCrosshairTick(rt, "Left", null, new Vector2(-8, 0), new Vector2(7, 2), lineCol);
            AddCrosshairTick(rt, "Right", null, new Vector2(8, 0), new Vector2(7, 2), lineCol);
        }

        private static void AddCrosshairTick(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            Image img = CreateUIImage(name, parent, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, color);
            Outline outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.65f);
            outline.effectDistance = new Vector2(1f, -1f);
        }

        private static void CreateQuickLobbyPanel(RectTransform parent, Sprite panelSprite, TMP_FontAsset font)
        {
            RectTransform card = CreateCard("QuickLobby_Panel", parent, panelSprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(380, 240));
            card.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.11f, 0.92f);

            CreateTMPText("Title", card, font, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(320, 34), "faultline // 1v1", 22, FontStyles.Bold, new Color(0.92f, 0.94f, 0.97f), TextAlignmentOptions.Center);

            Button hostBtn = CreateButton("Host_Button", card, panelSprite, font, new Vector2(0, 14), new Vector2(316, 54), "host match", new Color(0.22f, 0.72f, 0.48f));
            Button joinBtn = CreateButton("Join_Button", card, panelSprite, font, new Vector2(0, -54), new Vector2(316, 54), "join localhost", new Color(0.22f, 0.25f, 0.31f));
            QuickLobbyUI lobby = card.gameObject.AddComponent<QuickLobbyUI>();
            SerializedObject lobbySo = new SerializedObject(lobby);
            SafeSetProperty(lobbySo, "hostButton", hostBtn);
            SafeSetProperty(lobbySo, "joinButton", joinBtn);
            lobbySo.ApplyModifiedProperties();
        }

        private static RectTransform CreateCard(string name, RectTransform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            Image img = CreateUIImage(name, parent, sprite, anchor, pivot, pos, size, new Color(0.08f, 0.09f, 0.12f, 0.76f));
            img.type = Image.Type.Sliced;
            return img.rectTransform;
        }

        private static Button CreateButton(string name, RectTransform parent, Sprite sprite, TMP_FontAsset font, Vector2 pos, Vector2 size, string label, Color color)
        {
            Image img = CreateUIImage(name, parent, sprite, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size, color);
            img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            Button btn = img.gameObject.AddComponent<Button>();
            ColorBlock colors = btn.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            CreateTMPText("Label", img.rectTransform, font, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, label, 22, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            return btn;
        }

        private static RectTransform CreateSafeContainer(Transform parent)
        {
            GameObject safeObj = new GameObject("SafeArea");
            RectTransform rt = safeObj.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            safeObj.AddComponent<SafeAreaFitter>();
            return rt;
        }

        private static Image CreateUIImage(string name, RectTransform parent, Sprite sprite, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            GameObject obj = new GameObject(name);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = obj.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateTMPText(string name, RectTransform parent, TMP_FontAsset font, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string text, float fontSize, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject obj = new GameObject(name);
            RectTransform rt = obj.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CreateTargetDummy()
        {
            if (Object.FindFirstObjectByType<PlayerHealth>() != null) return;
            GameObject dummy = new GameObject("TargetDummy_Blue");
            dummy.transform.position = new Vector3(9.5f, 0f, 0f);
            dummy.AddComponent<CharacterController>();
            PlayerHealth health = dummy.AddComponent<PlayerHealth>();
            health.SetTeam(TeamSide.Blue);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body_Hitbox";
            body.transform.SetParent(dummy.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.8f, 0.7f, 0.8f);
            Hitbox bodyHitbox = body.AddComponent<Hitbox>();
            SerializedObject bodySo = new SerializedObject(bodyHitbox);
            bodySo.FindProperty("hitZone").enumValueIndex = (int)HitZone.Body;
            bodySo.FindProperty("damageMultiplier").floatValue = 1f;
            bodySo.FindProperty("damageableTarget").objectReferenceValue = health;
            bodySo.ApplyModifiedProperties();
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head_Hitbox";
            head.transform.SetParent(dummy.transform, false);
            head.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            head.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            Hitbox headHitbox = head.AddComponent<Hitbox>();
            SerializedObject headSo = new SerializedObject(headHitbox);
            headSo.FindProperty("hitZone").enumValueIndex = (int)HitZone.Head;
            headSo.FindProperty("damageMultiplier").floatValue = 2f;
            headSo.FindProperty("damageableTarget").objectReferenceValue = health;
            headSo.ApplyModifiedProperties();
        }
    }
}