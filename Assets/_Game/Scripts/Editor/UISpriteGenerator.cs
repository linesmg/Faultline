using System.IO;
using UnityEditor;
using UnityEngine;

namespace Faultline.Editor
{
    public static class UISpriteGenerator
    {
        private const string FolderPath = "Assets/_Game/Art/Textures/UI";

        public static Sprite GetRoundedPanelSprite()
        {
            string path = $"{FolderPath}/RoundedPanel.png";
            if (!File.Exists(path))
            {
                EnsureFolder();
                Texture2D tex = GenerateRoundedRect(64, 64, 14);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                ConfigureSprite(path, new Vector4(16, 16, 16, 16));
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite GetHitmarkerSprite()
        {
            string path = $"{FolderPath}/HitmarkerX.png";
            if (!File.Exists(path))
            {
                EnsureFolder();
                Texture2D tex = GenerateHitmarkerTexture(64);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                ConfigureSprite(path, Vector4.zero);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        public static Sprite GetCircleDotSprite()
        {
            string path = $"{FolderPath}/CircleDot.png";
            if (!File.Exists(path))
            {
                EnsureFolder();
                Texture2D tex = GenerateCircleTexture(32);
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);
                ConfigureSprite(path, Vector4.zero);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void EnsureFolder()
        {
            if (!Directory.Exists(FolderPath))
            {
                Directory.CreateDirectory(FolderPath);
            }
        }

        private static void ConfigureSprite(string path, Vector4 border)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        private static Texture2D GenerateRoundedRect(int w, int h, int radius)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Max(radius - x, x - (w - 1 - radius)));
                    float dy = Mathf.Max(0, Mathf.Max(radius - y, y - (h - 1 - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateHitmarkerTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            float innerGap = 7f;
            float outerLimit = half - 3f;
            float thickness = 2.1f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float rx = x - half;
                    float ry = y - half;
                    float radial = Mathf.Sqrt(rx * rx + ry * ry);

                    if (radial < innerGap || radial > outerLimit)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float d1 = Mathf.Abs(rx - ry) / 1.4142f;
                    float d2 = Mathf.Abs(rx + ry) / 1.4142f;
                    float dist = Mathf.Min(d1, d2);

                    float edgeAlpha = Mathf.Clamp01(thickness - dist);
                    float endFade = Mathf.Clamp01((radial - innerGap) * 0.8f) * Mathf.Clamp01((outerLimit - radial) * 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, edgeAlpha * endFade));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            float radius = half - 2f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.5f - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
