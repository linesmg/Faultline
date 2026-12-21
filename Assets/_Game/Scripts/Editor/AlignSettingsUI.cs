using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AlignSettingsUI
{
    [MenuItem("Tools/Align Settings UI")]
    public static void Align()
    {
        GameObject panelObj = null;
        foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (go.name == "Settings_Panel" && go.scene.IsValid())
            {
                panelObj = go;
                break;
            }
        }

        if (panelObj == null)
        {
            Debug.LogError("Не найден Settings_Panel даже среди выключенных объектов!");
            return;
        }

        Transform listTransform = panelObj.transform.Find("SettingsList");
        if (listTransform == null)
        {
            Debug.LogError("Не найден SettingsList внутри Settings_Panel!");
            return;
        }

        GameObject listObj = listTransform.gameObject;

        // 1. Выравниваем сам контейнер списка под заголовком SETTINGS
        RectTransform listRect = listObj.GetComponent<RectTransform>();
        Undo.RecordObject(listRect, "Align Settings List");
        listRect.anchorMin = new Vector2(0f, 1f);
        listRect.anchorMax = new Vector2(0f, 1f);
        listRect.pivot = new Vector2(0f, 1f);
        listRect.anchoredPosition = new Vector2(45f, -210f);
        listRect.sizeDelta = new Vector2(540f, 260f);

        VerticalLayoutGroup vlg = listObj.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.spacing = 12f;
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
        }

        // 2. Проходим по каждой строке
        foreach (Transform row in listObj.transform)
        {
            RectTransform rowRect = row.GetComponent<RectTransform>();
            if (rowRect == null) continue;
            Undo.RecordObject(rowRect, "Align Row");
            rowRect.pivot = new Vector2(0f, 1f);
            rowRect.sizeDelta = new Vector2(540f, 48f);

            foreach (Transform child in row)
            {
                RectTransform childRect = child.GetComponent<RectTransform>();
                if (childRect == null) continue;
                Undo.RecordObject(childRect, "Align Child");

                string n = child.name.ToLower();

                if (n.Contains("line"))
                {
                    childRect.anchorMin = new Vector2(0f, 0f);
                    childRect.anchorMax = new Vector2(1f, 0f);
                    childRect.pivot = new Vector2(0.5f, 0f);
                    childRect.offsetMin = new Vector2(0f, 0f);
                    childRect.offsetMax = new Vector2(0f, 1f);

                    Image lineImg = child.GetComponent<Image>();
                    if (lineImg != null)
                        lineImg.color = new Color32(51, 65, 85, 160);
                }
                else if (n.Contains("val") || n.Contains("btn"))
                {
                    childRect.anchorMin = new Vector2(1f, 0.5f);
                    childRect.anchorMax = new Vector2(1f, 0.5f);
                    childRect.pivot = new Vector2(1f, 0.5f);
                    childRect.anchoredPosition = new Vector2(0f, 0f);
                    childRect.sizeDelta = new Vector2(130f, 36f);

                    Image btnImg = child.GetComponent<Image>();
                    if (btnImg != null)
                        btnImg.color = new Color32(30, 41, 59, 140);

                    TMP_Text tmp = child.GetComponentInChildren<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.alignment = n.Contains("btn") ? TextAlignmentOptions.Center : TextAlignmentOptions.Right;
                        tmp.color = new Color32(56, 189, 248, 255); // #38BDF8
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }
                else
                {
                    childRect.anchorMin = new Vector2(0f, 0.5f);
                    childRect.anchorMax = new Vector2(0f, 0.5f);
                    childRect.pivot = new Vector2(0f, 0.5f);
                    childRect.anchoredPosition = new Vector2(0f, 0f);
                    childRect.sizeDelta = new Vector2(360f, 36f);

                    TMP_Text tmp = child.GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmp.alignment = TextAlignmentOptions.Left;
                        tmp.color = new Color32(203, 213, 225, 255); // #CBD5E1
                        tmp.textWrappingMode = TextWrappingModes.NoWrap;
                    }
                }
            }
        }

        // 3. Выравниваем кнопку назад строго под таблицей слева
        Transform backBtn = panelObj.transform.Find("Btn_Back");
        if (backBtn != null)
        {
            RectTransform backRect = backBtn.GetComponent<RectTransform>();
            Undo.RecordObject(backRect, "Align Back");
            backRect.anchorMin = new Vector2(0f, 1f);
            backRect.anchorMax = new Vector2(0f, 1f);
            backRect.pivot = new Vector2(0f, 1f);
            backRect.anchoredPosition = new Vector2(45f, -475f);
            backRect.sizeDelta = new Vector2(260f, 48f);

            Image backImg = backBtn.GetComponent<Image>();
            if (backImg != null)
            {
                Color c = backImg.color;
                c.a = 0f;
                backImg.color = c;
            }

            Transform lbl = backBtn.Find("Label");
            if (lbl != null)
            {
                RectTransform lblRect = lbl.GetComponent<RectTransform>();
                lblRect.anchorMin = new Vector2(0f, 0.5f);
                lblRect.anchorMax = new Vector2(0f, 0.5f);
                lblRect.pivot = new Vector2(0f, 0.5f);
                lblRect.anchoredPosition = new Vector2(0f, 0f);
                lblRect.sizeDelta = new Vector2(260f, 40f);
            }
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(listRect);
        EditorUtility.SetDirty(panelObj);
        Debug.Log("Все 4 строки и кнопка Back выровнены!");
    }
}
