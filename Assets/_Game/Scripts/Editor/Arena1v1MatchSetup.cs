using Faultline.Network;
using Faultline.UI;
using Mirror;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Faultline.Editor
{
    public static class Arena1v1MatchSetup
    {
        [MenuItem("Tools/Faultline/Setup 1v1 Match Cycle")]
        public static void SetupMatch()
        {
            Match1v1Manager old = (Match1v1Manager)Object.FindFirstObjectByType(typeof(Match1v1Manager));
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject mgrObj = new GameObject("Match1v1_Manager");
            mgrObj.AddComponent(typeof(NetworkIdentity));
            mgrObj.AddComponent(typeof(Match1v1Manager));

            PlayerHUD hud = (PlayerHUD)Object.FindFirstObjectByType(typeof(PlayerHUD));
            if (hud != null)
            {
                Transform safeArea = hud.transform.Find("SafeArea");
                if (safeArea != null)
                {
                    Match1v1HUD oldHud = (Match1v1HUD)hud.GetComponent(typeof(Match1v1HUD));
                    if (oldHud != null) Object.DestroyImmediate(oldHud);

                    Sprite panelSprite = UISpriteGenerator.GetRoundedPanelSprite();
                    TMP_FontAsset font = FindBoldFont();

                    GameObject card = new GameObject("MatchScore_Card");
                    RectTransform rt = (RectTransform)card.AddComponent(typeof(RectTransform));
                    rt.SetParent(safeArea, false);
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -20f);
                    rt.sizeDelta = new Vector2(240f, 76f);

                    Image bg = (Image)card.AddComponent(typeof(Image));
                    bg.sprite = panelSprite;
                    bg.type = Image.Type.Sliced;
                    bg.color = new Color(0.08f, 0.09f, 0.12f, 0.85f);
                    bg.raycastTarget = false;

                    TMP_Text scoreTxt = CreateText("Score_Text", rt, font, new Vector2(0f, 14f), new Vector2(220f, 36f), "0 : 0", 28);
                    TMP_Text timerTxt = CreateText("Timer_Text", rt, font, new Vector2(0f, -18f), new Vector2(180f, 26f), "01:30", 18);
                    timerTxt.color = new Color(0.75f, 0.80f, 0.88f);

                    TMP_Text statusTxt = CreateText("Status_Text", rt, font, new Vector2(0f, -64f), new Vector2(460f, 34f), "waiting for opponent...", 22);
                    statusTxt.color = new Color(0.98f, 0.78f, 0.24f);

                    Match1v1HUD matchHud = (Match1v1HUD)hud.gameObject.AddComponent(typeof(Match1v1HUD));
                    SerializedObject so = new SerializedObject(matchHud);
                    so.FindProperty("scoreText").objectReferenceValue = scoreTxt;
                    so.FindProperty("timerText").objectReferenceValue = timerTxt;
                    so.FindProperty("statusText").objectReferenceValue = statusTxt;
                    so.ApplyModifiedProperties();
                }
            }

            Debug.Log("Арена 1v1: Сетевой цикл раундов и HUD счёта настроены!");
        }

        private static TMP_Text CreateText(string name, RectTransform parent, TMP_FontAsset font, Vector2 pos, Vector2 size, string text, float fontSize)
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
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static TMP_FontAsset FindBoldFont()
        {
            string[] guids = AssetDatabase.FindAssets("Onest-Bold t:TMP_FontAsset");
            return guids.Length > 0 ? (TMP_FontAsset)AssetDatabase.LoadAssetAtPath(AssetDatabase.GUIDToAssetPath(guids[0]), typeof(TMP_FontAsset)) : TMP_Settings.defaultFontAsset;
        }
    }
}
