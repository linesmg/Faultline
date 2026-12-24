using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ReplaceFontTool
{
    [MenuItem("Tools/Faultline/Replace Exo2 With Play-Regular")]
    public static void ReplaceAllFontsInScene()
    {
        TMP_FontAsset targetFont = null;
        foreach (string guid in AssetDatabase.FindAssets("Play-Regular t:TMP_FontAsset"))
        {
            var candidate = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (candidate != null && candidate.name == "Play-Regular SDF")
            {
                targetFont = candidate;
                break;
            }
        }

        if (targetFont == null)
        {
            Debug.LogError("Не найден TMP_FontAsset 'Play-Regular SDF'!");
            return;
        }

        int count = 0;
        // TMP_Text ловит И обычный UI (TextMeshProUGUI), И 3D-текст на ящиках/стенах (TextMeshPro)
        foreach (var tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp.font == null || tmp.font.name.StartsWith("Exo2"))
            {
                Undo.RecordObject(tmp, "Replace Font");
                tmp.font = targetFont;
                EditorUtility.SetDirty(tmp);
                count++;
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"Заменено шрифтов на {targetFont.name}: {count}");
    }
}
