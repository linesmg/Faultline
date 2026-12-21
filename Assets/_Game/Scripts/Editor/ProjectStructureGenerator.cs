using System.IO;
using UnityEditor;
using UnityEngine;

namespace Faultline.Editor
{
    public static class ProjectStructureGenerator
    {
        private static readonly string[] Folders =
        {
            "Assets/_Game/Scripts/Core",
            "Assets/_Game/Scripts/Player",
            "Assets/_Game/Scripts/Weapons",
            "Assets/_Game/Scripts/Network",
            "Assets/_Game/Scripts/UI",
            "Assets/_Game/Scripts/Editor",
            "Assets/_Game/Prefabs",
            "Assets/_Game/Data",
            "Assets/_Game/Scenes",
            "Assets/_Game/Art/Materials",
            "Assets/_Game/Art/Textures",
            "Assets/_Game/Resources/[Bootstrap]"
        };

        [MenuItem("Tools/Faultline/Create Project Folders")]
        public static void CreateFolders()
        {
            foreach (string folder in Folders)
            {
                if (!Directory.Exists(folder))
                {
                    Directory.CreateDirectory(folder);
                }
            }

            AssetDatabase.Refresh();
            Debug.Log("Структура папок Assets/_Game/ успешно создана.");
        }
    }
}
