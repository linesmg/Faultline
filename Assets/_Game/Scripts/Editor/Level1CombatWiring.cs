using Faultline.Core;
using Faultline.Level1;
using Faultline.UI;
using Faultline.Weapons;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Faultline.Editor
{
    public static class Level1CombatWiring
    {
        [MenuItem("Tools/Faultline/Wire Level 1 AI & Pickups")]
        public static void WireLevel1()
        {
            SimpleObjectPool tracerPool = EnsureTracerPool();

            LevelActorMarker[] actors = (LevelActorMarker[])Object.FindObjectsByType(typeof(LevelActorMarker), FindObjectsSortMode.None);
            foreach (LevelActorMarker actor in actors)
            {
                if (actor.Alignment == ActorAlignment.Enemy)
                {
                    LevelEnemyAI ai = (LevelEnemyAI)actor.GetComponent(typeof(LevelEnemyAI));
                    if (ai == null) ai = (LevelEnemyAI)actor.gameObject.AddComponent(typeof(LevelEnemyAI));
                    ai.SetTracerPool(tracerPool);
                }
            }

            Transform[] allTransforms = (Transform[])Object.FindObjectsByType(typeof(Transform), FindObjectsSortMode.None);
            foreach (Transform t in allTransforms)
            {
                if (t.name == "WeaponRack_OptionalPlaceholder")
                {
                    SetupWeaponRack(t.gameObject);
                }
                else if (t.name == "Door_03_Exit_LockedUntilObjective")
                {
                    SetupFinishZone(t);
                }
            }

            WeaponController playerWc = (WeaponController)Object.FindFirstObjectByType(typeof(WeaponController));
            if (playerWc != null)
            {
                playerWc.enabled = false;
            }

            RebuildSharpCrosshairAndHitmarker();
            SetupKillFeedAndPause();
            SetupGameStateUI();
            Debug.Log("Level 1: Прицел, расширяющийся X-хитмаркер, килл-фид, пауза и агр ботов обновлены!");
        }

        private static void RebuildSharpCrosshairAndHitmarker()
        {
            Sprite dotSprite = UISpriteGenerator.GetCircleDotSprite();
            Sprite hitSprite = UISpriteGenerator.GetHitmarkerSprite();

            GameObject oldCrosshair = GameObject.Find("Crosshair");
            if (oldCrosshair != null)
            {
                Transform safeParent = oldCrosshair.transform.parent;
                Object.DestroyImmediate(oldCrosshair);

                GameObject root = new GameObject("Crosshair");
                RectTransform rt = (RectTransform)root.AddComponent(typeof(RectTransform));
                rt.SetParent(safeParent, false);
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(40, 40);

                Color col = new Color(0.96f, 0.98f, 1f, 0.95f);
                CreateCrosshairPart(rt, "Dot", dotSprite, Vector2.zero, new Vector2(4, 4), col);
                RectTransform top = CreateCrosshairPart(rt, "Top", null, new Vector2(0, 7), new Vector2(2, 6), col);
                RectTransform bot = CreateCrosshairPart(rt, "Bottom", null, new Vector2(0, -7), new Vector2(2, 6), col);
                RectTransform left = CreateCrosshairPart(rt, "Left", null, new Vector2(-7, 0), new Vector2(6, 2), col);
                RectTransform right = CreateCrosshairPart(rt, "Right", null, new Vector2(7, 0), new Vector2(6, 2), col);

                DynamicCrosshair dyn = (DynamicCrosshair)root.AddComponent(typeof(DynamicCrosshair));
                SerializedObject so = new SerializedObject(dyn);
                so.FindProperty("topTick").objectReferenceValue = top;
                so.FindProperty("bottomTick").objectReferenceValue = bot;
                so.FindProperty("leftTick").objectReferenceValue = left;
                so.FindProperty("rightTick").objectReferenceValue = right;
                so.ApplyModifiedProperties();
            }

            GameObject hitObj = GameObject.Find("Hitmarker");
            if (hitObj != null)
            {
                Image hitImg = (Image)hitObj.GetComponent(typeof(Image));
                if (hitImg != null)
                {
                    hitImg.sprite = hitSprite;
                    hitImg.preserveAspect = true;
                    hitImg.rectTransform.sizeDelta = new Vector2(44, 44);
                    hitImg.rectTransform.localRotation = Quaternion.identity;
                }
            }
        }

        private static RectTransform CreateCrosshairPart(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = (Image)go.AddComponent(typeof(Image));
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;

            Outline outline = (Outline)go.AddComponent(typeof(Outline));
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(1f, -1f);
            return rt;
        }

        private static void SetupKillFeedAndPause()
        {
            PlayerHUD hud = (PlayerHUD)Object.FindFirstObjectByType(typeof(PlayerHUD));
            if (hud == null) return;

            Transform safeArea = hud.transform.Find("SafeArea");
            if (safeArea == null) return;

            KillFeedAndPauseUI oldUi = (KillFeedAndPauseUI)Object.FindFirstObjectByType(typeof(KillFeedAndPauseUI));
            if (oldUi != null) Object.DestroyImmediate(oldUi.gameObject);

            Sprite panelSprite = UISpriteGenerator.GetRoundedPanelSprite();
            TMP_FontAsset font = FindOnestFont();

            GameObject feedObj = new GameObject("KillFeed_Card");
            RectTransform feedRt = (RectTransform)feedObj.AddComponent(typeof(RectTransform));
            feedRt.SetParent(safeArea, false);
            feedRt.anchorMin = new Vector2(1f, 1f);
            feedRt.anchorMax = new Vector2(1f, 1f);
            feedRt.pivot = new Vector2(1f, 1f);
            feedRt.anchoredPosition = new Vector2(-36f, -32f);
            feedRt.sizeDelta = new Vector2(340f, 44f);

            Image feedBg = (Image)feedObj.AddComponent(typeof(Image));
            feedBg.sprite = panelSprite;
            feedBg.type = Image.Type.Sliced;
            feedBg.color = new Color(0.08f, 0.09f, 0.12f, 0.82f);
            feedBg.raycastTarget = false;

            CanvasGroup feedGroup = (CanvasGroup)feedObj.AddComponent(typeof(CanvasGroup));
            feedGroup.alpha = 0f;
            feedGroup.blocksRaycasts = false;

            TMP_Text feedTxt = CreateLabel("Feed_Text", feedRt, font, Vector2.zero, new Vector2(310f, 38f), "", 18, TextAlignmentOptions.Center);

            GameObject pauseObj = new GameObject("Pause_Panel");
            RectTransform pauseRt = (RectTransform)pauseObj.AddComponent(typeof(RectTransform));
            pauseRt.SetParent(safeArea, false);
            pauseRt.anchorMin = new Vector2(0.5f, 0.5f);
            pauseRt.anchorMax = new Vector2(0.5f, 0.5f);
            pauseRt.anchoredPosition = Vector2.zero;
            pauseRt.sizeDelta = new Vector2(360f, 310f);

            Image pauseBg = (Image)pauseObj.AddComponent(typeof(Image));
            pauseBg.sprite = panelSprite;
            pauseBg.type = Image.Type.Sliced;
            pauseBg.color = new Color(0.08f, 0.09f, 0.12f, 0.95f);

            CreateLabel("Pause_Title", pauseRt, font, new Vector2(0f, 110f), new Vector2(300f, 40f), "paused", 28, TextAlignmentOptions.Center);
            Button resumeBtn = CreatePauseButton("Btn_Resume", pauseRt, panelSprite, font, new Vector2(0f, 35f), "resume", new Color(0.22f, 0.72f, 0.48f));
            Button restartBtn = CreatePauseButton("Btn_Restart", pauseRt, panelSprite, font, new Vector2(0f, -35f), "restart", new Color(0.22f, 0.25f, 0.31f));
            Button menuBtn = CreatePauseButton("Btn_Menu", pauseRt, panelSprite, font, new Vector2(0f, -105f), "main menu", new Color(0.18f, 0.20f, 0.25f));

            KillFeedAndPauseUI ui = (KillFeedAndPauseUI)hud.gameObject.AddComponent(typeof(KillFeedAndPauseUI));
            SerializedObject so = new SerializedObject(ui);
            so.FindProperty("killFeedGroup").objectReferenceValue = feedGroup;
            so.FindProperty("killFeedText").objectReferenceValue = feedTxt;
            so.FindProperty("pausePanel").objectReferenceValue = pauseObj;
            so.FindProperty("resumeBtn").objectReferenceValue = resumeBtn;
            so.FindProperty("restartBtn").objectReferenceValue = restartBtn;
            so.FindProperty("menuBtn").objectReferenceValue = menuBtn;
            so.ApplyModifiedProperties();
        }

        private static Button CreatePauseButton(string name, RectTransform parent, Sprite sprite, TMP_FontAsset font, Vector2 pos, string text, Color color)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = (RectTransform)go.AddComponent(typeof(RectTransform));
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(290f, 52f);

            Image img = (Image)go.AddComponent(typeof(Image));
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;

            Button btn = (Button)go.AddComponent(typeof(Button));
            CreateLabel("Label", rt, font, Vector2.zero, new Vector2(270f, 46f), text, 20, TextAlignmentOptions.Center);
            return btn;
        }
private static TMP_Text CreateLabel(string name, RectTransform parent, TMP_FontAsset font, Vector2 pos, Vector2 size, string text, float fontSize, TextAlignmentOptions align)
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
tmp.color = Color.white;
tmp.alignment = align;
tmp.raycastTarget = false;
return tmp;
}
private static TMP_FontAsset FindOnestFont()
{
string[] guids = AssetDatabase.FindAssets("Onest-SemiBold t:TMP_FontAsset");
if (guids.Length == 0) guids = AssetDatabase.FindAssets("Onest t:TMP_FontAsset");
return guids.Length > 0 ? (TMP_FontAsset)AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[0]), typeof(TMP_FontAsset)) : TMP_Settings.defaultFontAsset;
}
private static SimpleObjectPool EnsureTracerPool()
{
string tracerPath = "Assets/_Game/Prefabs/BulletTracer.prefab";
GameObject tracerPrefab = (GameObject)AssetDatabase.LoadAssetAtPath(tracerPath, typeof(GameObject));
if (tracerPrefab == null)
{
GameObject temp = new GameObject("BulletTracer");
temp.AddComponent(typeof(LineRenderer));
temp.AddComponent(typeof(BulletTracer));
tracerPrefab = PrefabUtility.SaveAsPrefabAsset(temp, tracerPath);
Object.DestroyImmediate(temp);
}
GameObject poolObj = GameObject.Find("TracerPool");
if (poolObj == null) poolObj = new GameObject("TracerPool");
SimpleObjectPool pool = (SimpleObjectPool)poolObj.GetComponent(typeof(SimpleObjectPool));
if (pool == null) pool = (SimpleObjectPool)poolObj.AddComponent(typeof(SimpleObjectPool));
SerializedObject poolSo = new SerializedObject(pool);
poolSo.FindProperty("prefab").objectReferenceValue = tracerPrefab;
poolSo.FindProperty("initialSize").intValue = 25;
poolSo.ApplyModifiedProperties();
return pool;
}
private static void SetupGameStateUI()
{
PlayerHUD hud = (PlayerHUD)Object.FindFirstObjectByType(typeof(PlayerHUD));
if (hud == null) return;
Level1GameStateHandler existing = (Level1GameStateHandler)Object.FindFirstObjectByType(typeof(Level1GameStateHandler));
if (existing != null) Object.DestroyImmediate(existing.gameObject);
GameObject handlerObj = new GameObject("Level1_GameStateHandler");
Level1GameStateHandler handler = (Level1GameStateHandler)handlerObj.AddComponent(typeof(Level1GameStateHandler));
GameObject flashObj = new GameObject("DamageFlash_Overlay");
RectTransform flashRt = (RectTransform)flashObj.AddComponent(typeof(RectTransform));
flashRt.SetParent(hud.transform, false);
flashRt.anchorMin = Vector2.zero;
flashRt.anchorMax = Vector2.one;
flashRt.offsetMin = Vector2.zero;
flashRt.offsetMax = Vector2.zero;
Image flashImg = (Image)flashObj.AddComponent(typeof(Image));
flashImg.color = new Color(0.88f, 0.12f, 0.16f, 0f);
flashImg.raycastTarget = false;
GameObject goPanel = new GameObject("GameOver_Overlay");
RectTransform goRt = (RectTransform)goPanel.AddComponent(typeof(RectTransform));
goRt.SetParent(hud.transform, false);
goRt.anchorMin = Vector2.zero;
goRt.anchorMax = Vector2.one;
goRt.offsetMin = Vector2.zero;
goRt.offsetMax = Vector2.zero;
Image goBg = (Image)goPanel.AddComponent(typeof(Image));
goBg.color = new Color(0.05f, 0.06f, 0.08f, 0.88f);
goBg.raycastTarget = false;
CanvasGroup goGroup = (CanvasGroup)goPanel.AddComponent(typeof(CanvasGroup));
goGroup.alpha = 0f;
goGroup.blocksRaycasts = false;
TMP_Text tmp = CreateLabel("GameOver_Text", goRt, FindOnestFont(), Vector2.zero, new Vector2(700f, 90f), "you died // mission failed", 36, TextAlignmentOptions.Center);
tmp.color = new Color(0.96f, 0.24f, 0.28f);
SerializedObject so = new SerializedObject(handler);
so.FindProperty("damageFlashImage").objectReferenceValue = flashImg;
so.FindProperty("gameOverGroup").objectReferenceValue = goGroup;
so.FindProperty("gameOverText").objectReferenceValue = tmp;
so.ApplyModifiedProperties();
}
private static void SetupWeaponRack(GameObject rack)
{
if (rack.GetComponent(typeof(BoxCollider)) == null)
{
BoxCollider trigger = (BoxCollider)rack.AddComponent(typeof(BoxCollider));
trigger.isTrigger = true;
trigger.size = new Vector3(2.2f, 2.2f, 2.2f);
}
WeaponPickup pickup = (WeaponPickup)rack.GetComponent(typeof(WeaponPickup));
if (pickup == null) pickup = (WeaponPickup)rack.AddComponent(typeof(WeaponPickup));
Transform existingVisual = rack.transform.Find("PickupGun_Visual");
if (existingVisual == null)
{
GameObject gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
gun.name = "PickupGun_Visual";
Object.DestroyImmediate(gun.GetComponent(typeof(Collider)));
gun.transform.SetParent(rack.transform, false);
gun.transform.localPosition = new Vector3(0f, 0.85f, 0f);
gun.transform.localScale = new Vector3(0.12f, 0.16f, 0.75f);
existingVisual = gun.transform;
}
SerializedObject so = new SerializedObject(pickup);
so.FindProperty("visualModel").objectReferenceValue = existingVisual;
so.ApplyModifiedProperties();
}
private static void SetupFinishZone(Transform exitDoor)
{
if (Object.FindFirstObjectByType(typeof(LevelFinishTrigger)) != null) return;
GameObject finishObj = new GameObject("Level1_FinishZone");
finishObj.transform.SetParent(exitDoor.parent, false);
finishObj.transform.position = exitDoor.position + new Vector3(1.5f, 1.25f, 0f);
BoxCollider col = (BoxCollider)finishObj.AddComponent(typeof(BoxCollider));
col.isTrigger = true;
col.size = new Vector3(2.5f, 2.5f, 2.5f);
finishObj.AddComponent(typeof(LevelFinishTrigger));
}
}
}