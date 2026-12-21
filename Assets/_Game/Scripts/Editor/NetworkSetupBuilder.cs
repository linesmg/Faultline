using Faultline.Core;
using Faultline.Network;
using Faultline.Player;
using Faultline.Weapons;
using kcp2k;
using Mirror;
using UnityEditor;
using UnityEngine;

namespace Faultline.Editor
{
    public static class NetworkSetupBuilder
    {
        [MenuItem("Tools/Faultline/Build Network Prefabs")]
        public static void BuildNetworkSetup()
        {
            GameObject playerPrefab = CreateNetworkPlayerPrefab();
            CreateBootstrapPrefab(playerPrefab);
            Debug.Log("Префабы NetworkPlayer и BootstrapRoot успешно созданы!");
        }

        private static GameObject CreateNetworkPlayerPrefab()
        {
            string prefabPath = "Assets/_Game/Prefabs/NetworkPlayer.prefab";

            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            root.name = "NetworkPlayer";

            PhysicsMaterial zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Game/Art/Materials/ZeroFriction.physicMaterial");
            if (zeroFriction != null && root.TryGetComponent(out CapsuleCollider col))
            {
                col.material = zeroFriction;
            }

            root.AddComponent(typeof(NetworkIdentity));
            NetworkTransformUnreliable netTransform = root.AddComponent<NetworkTransformUnreliable>();
            netTransform.syncDirection = SyncDirection.ClientToServer;

            PlayerHealth health = root.AddComponent<PlayerHealth>();
            RigidController controller = root.AddComponent<RigidController>();
            HitscanWeapon weapon = root.AddComponent<HitscanWeapon>();
            WeaponController weaponCtrl = root.AddComponent<WeaponController>();
            NetworkCombat combat = root.AddComponent<NetworkCombat>();
            NetworkPlayerSetup setup = root.AddComponent<NetworkPlayerSetup>();

            WeaponData rifleData = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Game/Data/Rifle_Data.asset");
            if (rifleData != null)
            {
                SerializedObject weaponSo = new SerializedObject(weapon);
                weaponSo.FindProperty("data").objectReferenceValue = rifleData;
                weaponSo.ApplyModifiedProperties();

                SerializedObject combatSo = new SerializedObject(combat);
                combatSo.FindProperty("activeWeaponData").objectReferenceValue = rifleData;
                combatSo.ApplyModifiedProperties();
            }

            SerializedObject wcSo = new SerializedObject(weaponCtrl);
            wcSo.FindProperty("currentWeapon").objectReferenceValue = weapon;
            wcSo.ApplyModifiedProperties();

            SerializedObject setupSo = new SerializedObject(setup);
            SerializedProperty renderersProp = setupSo.FindProperty("teamRenderers");
            renderersProp.arraySize = 1;
            renderersProp.GetArrayElementAtIndex(0).objectReferenceValue = root.GetComponent<Renderer>();
            setupSo.ApplyModifiedProperties();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void CreateBootstrapPrefab(GameObject playerPrefab)
        {
            string bootstrapPath = "Assets/_Game/Resources/[Bootstrap]/BootstrapRoot.prefab";

            GameObject root = new GameObject("BootstrapRoot");
            root.AddComponent<AppBootstrap>();
            root.AddComponent<InputReader>();

            ArenaNetworkManager netManager = root.AddComponent<ArenaNetworkManager>();
            Transport transport = root.AddComponent<KcpTransport>();
            netManager.transport = transport;
            netManager.playerPrefab = playerPrefab;

            PrefabUtility.SaveAsPrefabAsset(root, bootstrapPath);
            Object.DestroyImmediate(root);
        }
    }
}
