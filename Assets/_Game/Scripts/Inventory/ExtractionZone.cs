using System.Collections.Generic;
using Faultline.Core;
using Mirror;
using UnityEngine;

namespace Faultline.Inventory
{
    [RequireComponent(typeof(NetworkIdentity), typeof(Collider))]
    public class ExtractionZone : NetworkBehaviour
    {
        [Header("Extraction Settings")]
        [SerializeField] private string zoneName = "ExtractionZone_Alpha";
        [SerializeField] private float extractionDuration = 7.0f;
        [SerializeField] private float progressSyncInterval = 0.1f;
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private struct ActiveExtraction
        {
            public NetworkInventory Inventory;
            public float Elapsed;
            public float NextSyncTime;
        }

        private readonly Dictionary<uint, ActiveExtraction> activePlayers = new Dictionary<uint, ActiveExtraction>();
        private readonly HashSet<uint> completedPlayers = new HashSet<uint>();
        private readonly List<uint> scratchKeys = new List<uint>(8);

        public string ZoneName => zoneName;
        public float ExtractionDuration => extractionDuration;

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null && !col.isTrigger)
            {
                col.isTrigger = true;
            }
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            activePlayers.Clear();
            completedPlayers.Clear();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isServer || other == null) return;

            NetworkInventory inventory = other.GetComponentInParent<NetworkInventory>();
            if (inventory == null || inventory.connectionToClient == null) return;

            uint playerNetId = inventory.netId;
            if (completedPlayers.Contains(playerNetId)) return;
            if (inventory.TryGetComponent(out IDamageable dmg) && !dmg.IsAlive) return;

            if (!activePlayers.ContainsKey(playerNetId))
            {
                activePlayers[playerNetId] = new ActiveExtraction
                {
                    Inventory = inventory,
                    Elapsed = 0f,
                    NextSyncTime = 0f
                };

                TargetUpdateExtractionProgress(inventory.connectionToClient, true, 0f, extractionDuration, zoneName);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!isServer || other == null) return;

            NetworkInventory inventory = other.GetComponentInParent<NetworkInventory>();
            if (inventory == null) return;

            CancelPlayerExtraction(inventory.netId, inventory.connectionToClient);
        }

        private void Update()
        {
            if (!isServer || activePlayers.Count == 0) return;

            scratchKeys.Clear();
            foreach (uint key in activePlayers.Keys)
            {
                scratchKeys.Add(key);
            }

            float dt = Time.deltaTime;
            float now = Time.time;

            for (int i = 0; i < scratchKeys.Count; i++)
            {
                uint netId = scratchKeys[i];
                ActiveExtraction state = activePlayers[netId];

                if (state.Inventory == null ||
                    state.Inventory.connectionToClient == null ||
                    (state.Inventory.TryGetComponent(out IDamageable dmg) && !dmg.IsAlive))
                {
                    CancelPlayerExtraction(netId, state.Inventory != null ? state.Inventory.connectionToClient : null);
                    continue;
                }

                state.Elapsed += dt;

                if (state.Elapsed >= extractionDuration)
                {
                    CompletePlayerExtraction(netId, state.Inventory);
                    continue;
                }

                if (now >= state.NextSyncTime)
                {
                    state.NextSyncTime = now + Mathf.Max(0.05f, progressSyncInterval);
                    TargetUpdateExtractionProgress(state.Inventory.connectionToClient, true, state.Elapsed, extractionDuration, zoneName);
                }

                activePlayers[netId] = state;
            }
        }

        [Server]
        private void CancelPlayerExtraction(uint playerNetId, NetworkConnectionToClient conn)
        {
            if (!activePlayers.Remove(playerNetId)) return;

            if (conn != null)
            {
                TargetUpdateExtractionProgress(conn, false, 0f, extractionDuration, zoneName);
            }
        }

        [Server]
        private void CompletePlayerExtraction(uint playerNetId, NetworkInventory inventory)
        {
            activePlayers.Remove(playerNetId);
            completedPlayers.Add(playerNetId);

            List<ItemInstance> extractedItems = inventory.ServerExtractAllItems();
            StashSaveData serverStash = StashManager.AppendToStash(extractedItems);

            if (inventory.connectionToClient != null)
            {
                TargetUpdateExtractionProgress(inventory.connectionToClient, false, extractionDuration, extractionDuration, zoneName);
                TargetExtractionComplete(
                    inventory.connectionToClient,
                    extractedItems.ToArray(),
                    zoneName,
                    serverStash.items.Count,
                    mainMenuSceneName
                );
            }
        }

        [TargetRpc]
        private void TargetUpdateExtractionProgress(
            NetworkConnectionToClient conn,
            bool isExtracting,
            float elapsed,
            float duration,
            string targetZoneName)
        {
            if (!isClient) return;
            LootAndExtractionUI ui = LootAndExtractionUI.GetOrCreate();
            ui.SetExtractionProgress(isExtracting, elapsed, duration, targetZoneName);
        }

        [TargetRpc]
        private void TargetExtractionComplete(
            NetworkConnectionToClient conn,
            ItemInstance[] extractedItems,
            string targetZoneName,
            int totalStashItems,
            string menuSceneName)
        {
            if (!isClient) return;

            // На хосте сервер уже выполнил атомарное сохранение в тот же файл; на удалённом клиенте сохраняем локально
            if (!isServer)
            {
                StashSaveData localStash = StashManager.AppendToStash(extractedItems);
                totalStashItems = localStash.items.Count;
            }

            LootAndExtractionUI ui = LootAndExtractionUI.GetOrCreate();
            ui.ShowExtractionSuccess(extractedItems, targetZoneName, totalStashItems, menuSceneName);
        }
    }
}
