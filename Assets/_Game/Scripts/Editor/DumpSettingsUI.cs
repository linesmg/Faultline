using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DumpSettingsUI
{
    [MenuItem("Tools/Copy Settings UI to Clipboard")]
    public static void CopyToClipboard()
    {
        GameObject root = GameObject.Find("Settings_Panel");
        if (root == null)
        {
            Debug.LogError("Объект Settings_Panel не найден на сцене!");
            return;
        }

        StringBuilder sb = new StringBuilder();
        DumpTransform(root.transform, 0, sb);

        EditorGUIUtility.systemCopyBuffer = sb.ToString();
        Debug.Log("Структура Settings_Panel скопирована в буфер обмена! Нажми Ctrl+V в чате.");
    }

    private static void DumpTransform(Transform t, int indent, StringBuilder sb)
    {
        string pad = new string(' ', indent * 2);
        RectTransform rt = t.GetComponent<RectTransform>();

        sb.Append($"{pad}- {t.name} (Active: {t.gameObject.activeSelf})");

        if (rt != null)
        {
            sb.Append($" | Anchors: [{rt.anchorMin.x:0.##},{rt.anchorMin.y:0.##}]-[{rt.anchorMax.x:0.##},{rt.anchorMax.y:0.##}]");
            sb.Append($" | Pivot: [{rt.pivot.x:0.##},{rt.pivot.y:0.##}]");
            sb.Append($" | Pos: [{rt.anchoredPosition.x:0.#},{rt.anchoredPosition.y:0.#}]");
            sb.Append($" | Size: [{rt.sizeDelta.x:0.#},{rt.sizeDelta.y:0.#}]");
            sb.Append($" | Rect: [{rt.rect.width:0.#}x{rt.rect.height:0.#}]");
        }

        VerticalLayoutGroup vlg = t.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
            sb.Append($" | VLG(Spacing:{vlg.spacing}, CtrlW:{vlg.childControlWidth}, CtrlH:{vlg.childControlHeight}, ExpW:{vlg.childForceExpandWidth})");

        HorizontalLayoutGroup hlg = t.GetComponent<HorizontalLayoutGroup>();
        if (hlg != null)
            sb.Append($" | HLG(Spacing:{hlg.spacing}, CtrlW:{hlg.childControlWidth}, CtrlH:{hlg.childControlHeight})");

        TMP_Text tmp = t.GetComponent<TMP_Text>();
        if (tmp != null)
            sb.Append($" | TMP(\"{tmp.text}\", Size:{tmp.fontSize}, Align:{tmp.alignment})");

        Image img = t.GetComponent<Image>();
        if (img != null)
            sb.Append($" | Img(A:{img.color.a:0.##})");

        sb.AppendLine();

        foreach (Transform child in t)
            DumpTransform(child, indent + 1, sb);
    }
}
