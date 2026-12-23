#if UNITY_EDITOR
using System.Collections.Generic;
using Faultline.Inventory;
using Mirror;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Faultline.Editor
{
    public static class LootDataGenerator
    {
        private const string ItemsFolder = "Assets/_Game/Resources/Items";
        private const string WorldLootPrefabPath = "Assets/_Game/Prefabs/WorldLootItem.prefab";
        private const string NetworkPlayerPrefabPath = "Assets/_Game/Prefabs/NetworkPlayer.prefab";
        private const string BootstrapPrefabPath = "Assets/_Game/Resources/[Bootstrap]/BootstrapRoot.prefab";
        private const string TestRangeScenePath = "Assets/_Game/Scenes/TestRange.unity";

        private struct TestItemSpec
        {
            public string FileName;
            public string ItemId;
            public string ItemName;
            public string Description;
            public ItemType Type;
            public int MaxStack;
            public float Weight;
            public int BasePrice;
        }

        private static readonly TestItemSpec[] TestItems =
        {
            new TestItemSpec
            {
                FileName = "Item_AetherCrystal",
                ItemId = "aether_crystal",
                ItemName = "Aether Crystal",
                Description = "Rare luminescent shard harvested from Faultline anomalies. High extraction value.",
                Type = ItemType.Valuables,
                MaxStack = 3,
                Weight = 0.4f,
                BasePrice = 2500
            },
            new TestItemSpec
            {
                FileName = "Item_Medkit",
                ItemId = "medkit",
                ItemName = "Medkit",
                Description = "Compact field trauma kit with hemostatic gauze and bandages.",
                Type = ItemType.Meds,
                MaxStack = 4,
                Weight = 0.5f,
                BasePrice = 600
            },
            new TestItemSpec
            {
                FileName = "Item_Ammo545",
                ItemId = "ammo_545",
                ItemName = "5.45 Ammo",
                Description = "Standard intermediate rifle cartridges sealed in a cardboard pack.",
                Type = ItemType.Ammo,
                MaxStack = 60,
                Weight = 0.02f,
                BasePrice = 12
            },
            new TestItemSpec
            {
                FileName = "Item_OldElectronics",
                ItemId = "old_electronics",
                ItemName = "Old Electronics",
                Description = "Salvaged circuit boards and capacitors useful for bunker repairs.",
                Type = ItemType.Valuables,
                MaxStack = 5,
                Weight = 0.6f,
                BasePrice = 450
            },
            new TestItemSpec
            {
                FileName = "Item_ScrapMetal",
                ItemId = "scrap_metal",
                ItemName = "Scrap Metal",
                Description = "Industrial alloy fragments commonly used in crafting and reinforcement.",
                Type = ItemType.Junk,
                MaxStack = 10,
                Weight = 0.8f,
                BasePrice = 120
            }
        };

        [MenuItem("Tools/Faultline/Generate Test Loot Items & Wire Systems")]
        public static void GenerateAllAndWire()
        {
            ItemData[] createdItems = CreateTestItemAssets();
            GameObject worldLootPrefab = CreateOrLoadWorldLootPrefab();
            WireNetworkPlayerPrefab(worldLootPrefab);
            RegisterSpawnPrefabInBootstrap(worldLootPrefab);
            WireTestRangeScene(createdItems);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LootDataGenerator] Created 5 ItemData assets, WorldLootItem prefab, wired NetworkPlayer, BootstrapRoot, and TestRange scene.");
        }

        [MenuItem("Tools/Faultline/Generate 5 Test ItemData Assets")]
        public static ItemData[] CreateTestItemAssets()
        {
            EnsureFolder("Assets/_Game");
            EnsureFolder("Assets/_Game/Resources");
            EnsureFolder(ItemsFolder);

            List<ItemData> result = new List<ItemData>(TestItems.Length);

            foreach (TestItemSpec spec in TestItems)
            {
                string assetPath = $"{ItemsFolder}/{spec.FileName}.asset";
                ItemData asset = AssetDatabase.LoadAssetAtPath<ItemData>(assetPath);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<ItemData>();
                    AssetDatabase.CreateAsset(asset, assetPath);
                }

                SerializedObject so = new SerializedObject(asset);
                so.FindProperty("itemId").stringValue = spec.ItemId;
                so.FindProperty("itemName").stringValue = spec.ItemName;
                so.FindProperty("description").stringValue = spec.Description;
                so.FindProperty("itemType").enumValueIndex = (int)spec.Type;
                so.FindProperty("maxStack").intValue = spec.MaxStack;
                so.FindProperty("weight").floatValue = spec.Weight;
                so.FindProperty("basePrice").intValue = spec.BasePrice;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);

                result.Add(asset);
            }

            AssetDatabase.SaveAssets();
            return result.ToArray();
        }

        public static GameObject CreateOrLoadWorldLootPrefab()
        {
            EnsureFolder("Assets/_Game/Prefabs");

            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(WorldLootPrefabPath);
            if (existing != null)
            {
                if (existing.GetComponent<NetworkIdentity>() != null && existing.GetComponent<WorldLootItem>() != null)
                {
                    return existing;
                }
            }

            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "WorldLootItem";
            temp.transform.localScale = new Vector3(0.32f, 0.24f, 0.32f);

            MeshRenderer rend = temp.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/Materials/M_TR_LootStripe.mat");
                if (mat != null) rend.sharedMaterial = mat;
            }

            temp.AddComponent<NetworkIdentity>();
            WorldLootItem lootComp = temp.AddComponent<WorldLootItem>();
            SerializedObject so = new SerializedObject(lootComp);
            SerializedProperty rendProp = so.FindProperty("targetRenderer");
            if (rendProp != null) rendProp.objectReferenceValue = rend;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, WorldLootPrefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        public static void WireNetworkPlayerPrefab(GameObject worldLootPrefab)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(NetworkPlayerPrefabPath);
            if (root == null)
            {
                Debug.LogError($"[LootDataGenerator] Could not load prefab at {NetworkPlayerPrefabPath}");
                return;
            }

            try
            {
                NetworkInventory inv = root.GetComponent<NetworkInventory>();
                if (inv == null)
                {
                    inv = root.AddComponent<NetworkInventory>();
                }

                SerializedObject so = new SerializedObject(inv);
                SerializedProperty maxSlotsProp = so.FindProperty("maxSlots");
                if (maxSlotsProp != null) maxSlotsProp.intValue = 12;

                SerializedProperty maxDistProp = so.FindProperty("maxInteractDistance");
                if (maxDistProp != null) maxDistProp.floatValue = 3.0f;

                SerializedProperty contDistProp = so.FindProperty("containerInteractDistance");
                if (contDistProp != null) contDistProp.floatValue = 2.5f;

                SerializedProperty prefabProp = so.FindProperty("worldLootPrefab");
                if (prefabProp != null) prefabProp.objectReferenceValue = worldLootPrefab;

                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, NetworkPlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void RegisterSpawnPrefabInBootstrap(GameObject worldLootPrefab)
        {
            if (worldLootPrefab == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(BootstrapPrefabPath);
            if (root == null)
            {
                Debug.LogWarning($"[LootDataGenerator] Bootstrap prefab not found at {BootstrapPrefabPath}");
                return;
            }

            try
            {
                NetworkManager nm = root.GetComponent<NetworkManager>();
                if (nm != null)
                {
                    SerializedObject so = new SerializedObject(nm);
                    SerializedProperty spawnPrefabs = so.FindProperty("spawnPrefabs");
                    if (spawnPrefabs != null)
                    {
                        bool exists = false;
                        for (int i = 0; i < spawnPrefabs.arraySize; i++)
                        {
                            if (spawnPrefabs.GetArrayElementAtIndex(i).objectReferenceValue == worldLootPrefab)
                            {
                                exists = true;
                                break;
                            }
                        }

                        if (!exists)
                        {
                            int idx = spawnPrefabs.arraySize;
                            spawnPrefabs.InsertArrayElementAtIndex(idx);
                            spawnPrefabs.GetArrayElementAtIndex(idx).objectReferenceValue = worldLootPrefab;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            PrefabUtility.SaveAsPrefabAsset(root, BootstrapPrefabPath);
                        }
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void WireTestRangeScene(ItemData[] items)
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != TestRangeScenePath)
            {
                activeScene = EditorSceneManager.OpenScene(TestRangeScenePath, OpenSceneMode.Single);
            }

            // 1. Выносим щиты Target_DropGrid / DropGrid_* из-под Target_Dist_* в 02_BallisticsRange
            GameObject rangeGroup = GameObject.Find("02_BallisticsRange");
            Transform rangeParent = rangeGroup != null ? rangeGroup.transform : null;
            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            List<Transform> gridsToMove = new List<Transform>();

            foreach (Transform t in allTransforms)
            {
                if (t == null || t.parent == null) continue;
                if (t.name.Equals("Target_DropGrid", System.StringComparison.OrdinalIgnoreCase) ||
                    t.name.StartsWith("DropGrid_", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (t.parent.name.StartsWith("Target_Dist_", System.StringComparison.OrdinalIgnoreCase))
                    {
                        gridsToMove.Add(t);
                    }
                }
            }

            foreach (Transform grid in gridsToMove)
            {
                string parentName = grid.parent.name;
                string suffix = parentName.StartsWith("Target_Dist_")
                    ? parentName.Substring("Target_Dist_".Length)
                    : parentName;

                Transform targetParent = rangeParent != null ? rangeParent : grid.parent.parent;
                Undo.SetTransformParent(grid, targetParent, "Move DropGrid out of Target_Dist");
                grid.name = $"DropGrid_{suffix}";
                EditorUtility.SetDirty(grid.gameObject);
            }

            // 2. Вешаем NetworkIdentity + ExtractionZone на ExtractionZone_Alpha
            GameObject extractGo = GameObject.Find("ExtractionZone_Alpha");
            if (extractGo != null)
            {
                BoxCollider box = extractGo.GetComponent<BoxCollider>();
                if (box != null) box.isTrigger = true;

                if (extractGo.GetComponent<NetworkIdentity>() == null)
                {
                    extractGo.AddComponent<NetworkIdentity>();
                }

                ExtractionZone ez = extractGo.GetComponent<ExtractionZone>() ?? extractGo.AddComponent<ExtractionZone>();
                SerializedObject ezSo = new SerializedObject(ez);
                ezSo.FindProperty("zoneName").stringValue = "ExtractionZone_Alpha";
                ezSo.FindProperty("extractionDuration").floatValue = 7.0f;
                ezSo.FindProperty("mainMenuSceneName").stringValue = "MainMenu";
                ezSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(extractGo);
            }
            else
            {
                Debug.LogWarning("[LootDataGenerator] ExtractionZone_Alpha not found in TestRange scene.");
            }

            // 3. Вешаем NetworkIdentity + LootContainer на все ящики лута и привязываем 5 тестовых ItemData
            allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int containerCount = 0;

            foreach (Transform t in allTransforms)
            {
                if (t == null || !t.name.StartsWith("LootContainer_", System.StringComparison.OrdinalIgnoreCase)) continue;

                GameObject crateGo = t.gameObject;
                if (crateGo.GetComponent<NetworkIdentity>() == null)
                {
                    crateGo.AddComponent<NetworkIdentity>();
                }

                LootContainer lc = crateGo.GetComponent<LootContainer>() ?? crateGo.AddComponent<LootContainer>();
                SerializedObject lcSo = new SerializedObject(lc);
                lcSo.FindProperty("containerName").stringValue = crateGo.name;
                lcSo.FindProperty("openDistance").floatValue = 2.5f;
                lcSo.FindProperty("minItems").intValue = 2;
                lcSo.FindProperty("maxItems").intValue = 4;

                SerializedProperty tableProp = lcSo.FindProperty("possibleLoot");
                tableProp.arraySize = items.Length;
                for (int i = 0; i < items.Length; i++)
                {
                    tableProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
                }

                lcSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(crateGo);
                containerCount++;
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log($"[LootDataGenerator] Moved {gridsToMove.Count} DropGrid shield(s), configured ExtractionZone_Alpha, wired {containerCount} LootContainer(s).");
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            int lastSlash = folderPath.LastIndexOf('/');
            string parent = folderPath.Substring(0, lastSlash);
            string name = folderPath.Substring(lastSlash + 1);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
#endif
