using Faultline.Core;
using Faultline.Level1;
using Faultline.Player;
using Faultline.UI;
using Faultline.Weapons;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Faultline.Editor
{
    public static class Level1PlaySetup
    {
        [MenuItem("Tools/Faultline/Setup Level 1 Gameplay")]
        public static void SetupSingleplayerLevel1()
        {
            AttachAdaptersToActors();
            GameObject player = SpawnSingleplayerHero();
            CombatSetupBuilder.SetupCombatPrototype();
            BindSingleplayerHUD(player);

            GameObject lobby = GameObject.Find("QuickLobby_Panel");
            if (lobby != null)
            {
                Object.DestroyImmediate(lobby);
            }

            Debug.Log("Level 1 готов к запуску: игрок на PlayerSpawn, двери и NPC подключены!");
        }

        private static void AttachAdaptersToActors()
        {
            LevelActorMarker[] markers = Object.FindObjectsByType<LevelActorMarker>(FindObjectsSortMode.None);
            foreach (LevelActorMarker marker in markers)
            {
                if (marker.GetComponent<LevelActorDamageAdapter>() == null)
                {
                    marker.gameObject.AddComponent<LevelActorDamageAdapter>();
                }
            }
        }

        private static GameObject SpawnSingleplayerHero()
        {
            RigidController existing = Object.FindFirstObjectByType<RigidController>();
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            Vector3 spawnPos = new Vector3(1.5f, 1.1f, 5.0f);
            Quaternion spawnRot = Quaternion.Euler(0f, 90f, 0f);

            Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (Transform t in transforms)
            {
                if (t.name == "PlayerSpawn")
                {
                    spawnPos = t.position + Vector3.up * 1.1f;
                    spawnRot = t.rotation;
                    break;
                }
            }

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Singleplayer_Hero";
            player.tag = "Player";
            player.transform.SetPositionAndRotation(spawnPos, spawnRot);

            PhysicsMaterial zeroFriction = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>("Assets/_Game/Art/Materials/ZeroFriction.physicMaterial");
            if (zeroFriction != null && player.TryGetComponent(out CapsuleCollider col))
            {
                col.material = zeroFriction;
            }

            PlayerHealth health = player.AddComponent<PlayerHealth>();
            health.SetTeam(TeamSide.Red);

            player.AddComponent<RigidController>();

            SimpleObjectPool pool = Object.FindFirstObjectByType<SimpleObjectPool>();
            if (pool == null)
            {
                GameObject poolObj = new GameObject("ImpactPool");
                pool = poolObj.AddComponent<SimpleObjectPool>();
            }

            HitscanWeapon weapon = player.AddComponent<HitscanWeapon>();
            WeaponData rifleData = AssetDatabase.LoadAssetAtPath<WeaponData>("Assets/_Game/Data/Rifle_Data.asset");
            if (rifleData != null)
            {
                SerializedObject wSo = new SerializedObject(weapon);
                wSo.FindProperty("data").objectReferenceValue = rifleData;
                wSo.ApplyModifiedProperties();
            }

            WeaponController wc = player.AddComponent<WeaponController>();
            SerializedObject wcSo = new SerializedObject(wc);
            wcSo.FindProperty("currentWeapon").objectReferenceValue = weapon;
            wcSo.FindProperty("impactPool").objectReferenceValue = pool;
            wcSo.ApplyModifiedProperties();

            return player;
        }

        private static void BindSingleplayerHUD(GameObject player)
        {
            PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
            if (hud == null) return;

            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("targetHealth").objectReferenceValue = player.GetComponent<PlayerHealth>();
            hudSo.FindProperty("targetWeapons").objectReferenceValue = player.GetComponent<WeaponController>();
            hudSo.ApplyModifiedProperties();

            Transform safeArea = hud.transform.Find("SafeArea");
            if (safeArea == null) return;

            GameObject objCard = new GameObject("Objective_Panel");
            RectTransform rt = objCard.AddComponent<RectTransform>();
            rt.SetParent(safeArea, false);
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -24f);
            rt.sizeDelta = new Vector2(340f, 64f);

            GameObject txtObj = new GameObject("Objective_Text");
            RectTransform txtRt = txtObj.AddComponent<RectTransform>();
            txtRt.SetParent(rt, false);
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            TextMeshProUGUI objTmp = txtObj.AddComponent<TextMeshProUGUI>();
            objTmp.text = "enemies: 0 / 3";
            objTmp.fontSize = 26;
            objTmp.fontStyle = FontStyles.Bold;
            objTmp.alignment = TextAlignmentOptions.Center;
            objTmp.raycastTarget = false;

            GameObject warnObj = new GameObject("Warning_Text");
            RectTransform warnRt = warnObj.AddComponent<RectTransform>();
            warnRt.SetParent(rt, false);
            warnRt.anchorMin = new Vector2(0.5f, 0f);
            warnRt.anchorMax = new Vector2(0.5f, 0f);
            warnRt.pivot = new Vector2(0.5f, 1f);
            warnRt.anchoredPosition = new Vector2(0f, -8f);
            warnRt.sizeDelta = new Vector2(440f, 36f);
            TextMeshProUGUI warnTmp = warnObj.AddComponent<TextMeshProUGUI>();
            warnTmp.fontSize = 20;
            warnTmp.fontStyle = FontStyles.Normal;
            warnTmp.alignment = TextAlignmentOptions.Center;
            warnTmp.raycastTarget = false;

            Level1ObjectiveHUD objHud = hud.gameObject.AddComponent<Level1ObjectiveHUD>();
            SerializedObject oSo = new SerializedObject(objHud);
            oSo.FindProperty("objectiveText").objectReferenceValue = objTmp;
            oSo.FindProperty("warningText").objectReferenceValue = warnTmp;
            oSo.ApplyModifiedProperties();
        }
    }
}
