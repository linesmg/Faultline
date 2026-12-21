using System.IO;
using UnityEditor;
using UnityEngine;

namespace Faultline.Editor
{
    public static class IconSheetSlicer
    {
        [MenuItem("Tools/Faultline/Slice & Clean HUD Icons")]
        public static void SliceIcons()
        {
            string rawPath = FindRawTexturePath();
            if (string.IsNullOrEmpty(rawPath))
            {
                Debug.LogError("Положи картинку с иконками в Assets/_Game/Art/UI/ и включи в её инспекторе Read/Write Enabled!");
                return;
            }

            Texture2D src = (Texture2D)AssetDatabase.LoadAssetAtPath(rawPath, typeof(Texture2D));
            if (src == null || !src.isReadable)
            {
                Debug.LogError("Выдели картинку в Project и поставь галочку Read/Write Enabled -> Apply!");
                return;
            }

            int halfW = src.width / 2;
            int halfH = src.height / 2;

            string outDir = "Assets/_Game/Art/UI";
            SaveCleanQuad(src, 0, halfH, halfW, halfH, $"{outDir}/icon_fire.png");
            SaveCleanQuad(src, halfW, halfH, halfW, halfH, $"{outDir}/icon_jump.png");
            SaveCleanQuad(src, 0, 0, halfW, halfH, $"{outDir}/icon_crouch.png");
            SaveCleanQuad(src, halfW, 0, halfW, halfH, $"{outDir}/icon_reload.png");

            AssetDatabase.Refresh();
            ConfigureAsSprite($"{outDir}/icon_fire.png");
            ConfigureAsSprite($"{outDir}/icon_jump.png");
            ConfigureAsSprite($"{outDir}/icon_crouch.png");
            ConfigureAsSprite($"{outDir}/icon_reload.png");

            Debug.Log("Все 4 иконки (icon_fire, icon_jump, icon_crouch, icon_reload) вырезаны и очищены от чёрного фона!");
        }

        private static string FindRawTexturePath()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Game/Art/UI" });
            foreach (string guid in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(p);
                if (!file.StartsWith("icon_") && !file.StartsWith("UI_"))
                {
                    return p;
                }
            }
            return null;
        }

        private static void SaveCleanQuad(Texture2D src, int startX, int startY, int w, int h, string savePath)
        {
            Color[] pixels = src.GetPixels(startX, startY, w, h);
            Texture2D clean = new Texture2D(w, h, TextureFormat.RGBA32, false);

            for (int i = 0; i < pixels.Length; i++)
            {
                float lum = pixels[i].grayscale;
                float alpha = Mathf.InverseLerp(0.12f, 0.65f, lum);
                pixels[i] = new Color(1f, 1f, 1f, alpha);
            }

            clean.SetPixels(pixels);
            clean.Apply();
            File.WriteAllBytes(savePath, clean.EncodeToPNG());
            Object.DestroyImmediate(clean);
        }

        private static void ConfigureAsSprite(string assetPath)
        {
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }
}
