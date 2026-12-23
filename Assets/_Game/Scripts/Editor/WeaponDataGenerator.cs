#if UNITY_EDITOR
using System.IO;
using Faultline.Network;
using Faultline.UI;
using Faultline.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Faultline.Editor
{
    public static class WeaponDataGenerator
    {
        private const string WeaponsFolder = "Assets/_Game/Data/Weapons";
        private const string NetworkPlayerPrefabPath = "Assets/_Game/Prefabs/NetworkPlayer.prefab";

        [MenuItem("Tools/Faultline/Generate Default Weapons (Slots 1-4)")]
        public static void GenerateAndAssignDefaultWeapons()
        {
            EnsureFolderExists(WeaponsFolder);

            WeaponData smg = CreateOrUpdateWeapon(
                $"{WeaponsFolder}/Weapon_SMG.asset",
                weaponKey: "WEAPON_SMG",
                isAutomatic: true,
                baseDamage: 19f,
                fireRate: 900f,
                range: 180f,
                magazineSize: 32,
                reloadDuration: 1.6f,
                bulletSpeed: 320f,
                gravityMultiplier: 1.15f,
                airDrag: 0.002f,
                projectileMaxLifetime: 3.5f,
                pelletsPerShot: 1,
                spreadAngle: 1.2f,
                recoilKickBack: 0.055f,
                recoilPitch: 1.8f,
                recoilHorizontal: 1.1f,
                crosshairShootKick: 5.0f
            );

            WeaponData assaultRifle = CreateOrUpdateWeapon(
                $"{WeaponsFolder}/Weapon_AssaultRifle.asset",
                weaponKey: "WEAPON_ASSAULT_RIFLE",
                isAutomatic: true,
                baseDamage: 28f,
                fireRate: 650f,
                range: 350f,
                magazineSize: 30,
                reloadDuration: 2.0f,
                bulletSpeed: 850f,
                gravityMultiplier: 1.0f,
                airDrag: 0.001f,
                projectileMaxLifetime: 4.0f,
                pelletsPerShot: 1,
                spreadAngle: 0.35f,
                recoilKickBack: 0.085f,
                recoilPitch: 3.2f,
                recoilHorizontal: 0.7f,
                crosshairShootKick: 6.5f
            );

            WeaponData shotgun = CreateOrUpdateWeapon(
                $"{WeaponsFolder}/Weapon_Shotgun.asset",
                weaponKey: "WEAPON_SHOTGUN",
                isAutomatic: false,
                baseDamage: 16f,
                fireRate: 90f,
                range: 100f,
                magazineSize: 8,
                reloadDuration: 2.6f,
                bulletSpeed: 420f,
                gravityMultiplier: 1.25f,
                airDrag: 0.004f,
                projectileMaxLifetime: 3.0f,
                pelletsPerShot: 8,
                spreadAngle: 4.5f,
                recoilKickBack: 0.18f,
                recoilPitch: 8.5f,
                recoilHorizontal: 1.5f,
                crosshairShootKick: 14.0f
            );

            WeaponData sniperRifle = CreateOrUpdateWeapon(
                $"{WeaponsFolder}/Weapon_SniperRifle.asset",
                weaponKey: "WEAPON_SNIPER_RIFLE",
                isAutomatic: false,
                baseDamage: 95f,
                fireRate: 48f,
                range: 500f,
                magazineSize: 5,
                reloadDuration: 2.9f,
                bulletSpeed: 1400f,
                gravityMultiplier: 0.85f,
                airDrag: 0.0004f,
                projectileMaxLifetime: 5.0f,
                pelletsPerShot: 1,
                spreadAngle: 0.0f,
                recoilKickBack: 0.22f,
                recoilPitch: 10.5f,
                recoilHorizontal: 0.4f,
                crosshairShootKick: 16.0f
            );

            WeaponData[] slots = { smg, assaultRifle, shotgun, sniperRifle };

            int assignedCount = 0;
            if (AssignToNetworkPlayerPrefab(slots))
            {
                assignedCount++;
            }

            assignedCount += AssignToSceneWeaponControllers(slots);
            EnsureSceneCrosshairHasDynamicComponent();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[WeaponDataGenerator] Созданы/обновлены 4 ассета WeaponData в '{WeaponsFolder}' " +
                $"(1: SMG, 2: AssaultRifle, 3: Shotgun, 4: SniperRifle) и привязаны к {assignedCount} WeaponController."
            );
        }

        private static WeaponData CreateOrUpdateWeapon(
            string assetPath,
            string weaponKey,
            bool isAutomatic,
            float baseDamage,
            float fireRate,
            float range,
            int magazineSize,
            float reloadDuration,
            float bulletSpeed,
            float gravityMultiplier,
            float airDrag,
            float projectileMaxLifetime,
            int pelletsPerShot,
            float spreadAngle,
            float recoilKickBack,
            float recoilPitch,
            float recoilHorizontal,
            float crosshairShootKick)
        {
            WeaponData asset = AssetDatabase.LoadAssetAtPath<WeaponData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            SerializedObject so = new SerializedObject(asset);
            so.FindProperty("weaponKey").stringValue = weaponKey;
            so.FindProperty("isAutomatic").boolValue = isAutomatic;
            so.FindProperty("baseDamage").floatValue = baseDamage;
            so.FindProperty("fireRate").floatValue = fireRate;
            so.FindProperty("range").floatValue = range;
            so.FindProperty("magazineSize").intValue = magazineSize;
            so.FindProperty("reloadDuration").floatValue = reloadDuration;

            so.FindProperty("bulletSpeed").floatValue = bulletSpeed;
            so.FindProperty("gravityMultiplier").floatValue = gravityMultiplier;
            so.FindProperty("airDrag").floatValue = airDrag;
            so.FindProperty("isSubsonic").boolValue = bulletSpeed < 343f;
            so.FindProperty("projectileMaxLifetime").floatValue = projectileMaxLifetime;

            so.FindProperty("pelletsPerShot").intValue = pelletsPerShot;
            so.FindProperty("spreadAngle").floatValue = spreadAngle;

            so.FindProperty("recoilKickBack").floatValue = recoilKickBack;
            so.FindProperty("recoilPitch").floatValue = recoilPitch;
            so.FindProperty("recoilHorizontal").floatValue = recoilHorizontal;
            so.FindProperty("crosshairShootKick").floatValue = crosshairShootKick;

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static bool AssignToNetworkPlayerPrefab(WeaponData[] slots)
        {
            if (!File.Exists(NetworkPlayerPrefabPath))
            {
                Debug.LogWarning($"[WeaponDataGenerator] Prefab not found: {NetworkPlayerPrefabPath}");
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(NetworkPlayerPrefabPath);
            if (root == null) return false;

            bool changed = false;
            try
            {
                changed = ApplySlotsToGameObject(root, slots);
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, NetworkPlayerPrefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return changed;
        }

        private static int AssignToSceneWeaponControllers(WeaponData[] slots)
        {
            int count = 0;
            WeaponController[] controllers = Object.FindObjectsByType<WeaponController>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            for (int i = 0; i < controllers.Length; i++)
            {
                WeaponController wc = controllers[i];
                if (wc == null) continue;

                if (ApplySlotsToGameObject(wc.gameObject, slots))
                {
                    EditorSceneManager.MarkSceneDirty(wc.gameObject.scene);
                    count++;
                }
            }

            return count;
        }

        private static bool ApplySlotsToGameObject(GameObject go, WeaponData[] slots)
        {
            WeaponController wc = go.GetComponent<WeaponController>();
            if (wc == null) return false;

            SerializedObject wcSo = new SerializedObject(wc);
            SerializedProperty slotsProp = wcSo.FindProperty("weaponSlots");
            slotsProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                slotsProp.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }
            wcSo.FindProperty("activeSlotIndex").intValue = 0;
            wcSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(wc);

            HitscanWeapon hw = go.GetComponent<HitscanWeapon>();
            if (hw != null && slots.Length > 0)
            {
                SerializedObject hwSo = new SerializedObject(hw);
                hwSo.FindProperty("data").objectReferenceValue = slots[0];
                hwSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hw);
            }

            NetworkCombat nc = go.GetComponent<NetworkCombat>();
            if (nc != null && slots.Length > 0)
            {
                SerializedObject ncSo = new SerializedObject(nc);
                ncSo.FindProperty("activeWeaponData").objectReferenceValue = slots[0];
                SerializedProperty maxProjProp = ncSo.FindProperty("maxActiveProjectiles");
                if (maxProjProp != null && maxProjProp.intValue < 128)
                {
                    maxProjProp.intValue = 128;
                }
                SerializedProperty maxHitscanProp = ncSo.FindProperty("maxHitscanDistance");
                if (maxHitscanProp != null)
                {
                    maxHitscanProp.floatValue = 25f;
                }
                ncSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(nc);
            }

            return true;
        }

        private static void EnsureSceneCrosshairHasDynamicComponent()
        {
            if (Object.FindFirstObjectByType<DynamicCrosshair>() != null) return;

            GameObject crosshairGo = GameObject.Find("Crosshair");
            if (crosshairGo == null) return;

            DynamicCrosshair dc = crosshairGo.AddComponent<DynamicCrosshair>();
            SerializedObject so = new SerializedObject(dc);
            so.FindProperty("topTick").objectReferenceValue = crosshairGo.transform.Find("Top") as RectTransform;
            so.FindProperty("bottomTick").objectReferenceValue = crosshairGo.transform.Find("Bottom") as RectTransform;
            so.FindProperty("leftTick").objectReferenceValue = crosshairGo.transform.Find("Left") as RectTransform;
            so.FindProperty("rightTick").objectReferenceValue = crosshairGo.transform.Find("Right") as RectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(dc);
            EditorSceneManager.MarkSceneDirty(crosshairGo.scene);
        }

        private static void EnsureFolderExists(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath)) return;

            string[] parts = folderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
