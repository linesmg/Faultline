using System.IO;
using UnityEditor;
using UnityEngine;

public static class BulletHoleGenerator
{
    [MenuItem("Tools/Faultline/Generate Clean Bullet Hole")]
    public static void GenerateBulletHole()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                float noise = Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.18f;
                float d = dist + noise;

                if (d < 0.35f)
                    tex.SetPixel(x, y, new Color(0.05f, 0.05f, 0.06f, 1f));
                else if (d < 0.75f)
                {
                    float a = Mathf.SmoothStep(0.85f, 0f, (d - 0.35f) / 0.4f);
                    tex.SetPixel(x, y, new Color(0.12f, 0.12f, 0.14f, a));
                }
                else
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
            }
        }

        tex.Apply();
        File.WriteAllBytes("Assets/_Game/Prefabs/BulletHole_Clean.png", tex.EncodeToPNG());
        AssetDatabase.Refresh();
    }
}
