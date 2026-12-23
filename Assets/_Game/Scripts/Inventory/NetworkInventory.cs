using System;
using System.Collections.Generic;
using Faultline.Core;
using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faultline.Inventory
{
    [RequireComponent(typeof(NetworkIdentity))]
    public class NetworkInventory : NetworkBehaviour
    {
        public const int DefaultMaxSlots = 12;
        public const float DefaultMaxInteractDistance = 3.0f;

        private static readonly HashSet<string> ClaimedRaidGuids = new HashSet<string>(StringComparer.Ordinal);

        [Header("Inventory Settings")]
        [SerializeField] private int maxSlots = DefaultMaxSlots;
        [SerializeField] private float maxInteractDistance = DefaultMaxInteractDistance;
        [SerializeField] private float containerInteractDistance = LootContainer.DefaultOpenDistance;
        [SerializeField] private float eyeHeightFallback = 1.4f;
        [SerializeField] private LayerMask lineOfSightMask = ~0;

        [Header("World Drop")]
        [SerializeField] private GameObject worldLootPrefab;
        [SerializeField] private float dropForwardDistance = 1.15f;

        public readonly SyncList<ItemInstance> Items = new SyncList<ItemInstance>();

        private InventoryGrid serverGrid;
        private InputReader subscribedInput;
        private LootAndExtractionUI lootUI;

        private WorldLootItem nearestWorldLoot;
        private LootContainer nearestContainer;
        private LootContainer activeContainer;
        private bool isInventoryOpen;

        public int MaxSlots => maxSlots;
        public bool IsInventoryOpen => isInventoryOpen;
        public LootContainer ActiveContainer => activeContainer;
        public WorldLootItem NearestWorldLoot => nearestWorldLoot;
        public LootContainer NearestContainer => nearestContainer;

        public event Action OnInventoryUpdated;

        [Server]
        public static void ClearRaidClaimedGuids()
        {
            ClaimedRaidGuids.Clear();
        }

        [Server]
        public static bool IsGuidClaimed(string guid)
        {
            return !string.IsNullOrEmpty(guid) && ClaimedRaidGuids.Contains(guid);
        }

        [Server]
        public static bool TryClaimGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return false;
            return ClaimedRaidGuids.Add(guid);
        }

        [Server]
        public static void ReleaseGuid(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return;
            ClaimedRaidGuids.Remove(guid);
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            serverGrid = new InventoryGrid(maxSlots);
            SyncServerGridToList();
        }

        public override void OnStartLocalPlayer()
        {
            base.OnStartLocalPlayer();
            Items.Callback += HandleItemsCallback;
            lootUI = LootAndExtractionUI.GetOrCreate();
            lootUI.BindInventory(this);
            EnsureInputSubscription();
        }

        public override void OnStopLocalPlayer()
        {
            Items.Callback -= HandleItemsCallback;
            UnsubscribeInput();
            base.OnStopLocalPlayer();
        }

        private void OnDisable()
        {
            UnsubscribeInput();
        }

        private void HandleItemsCallback(SyncList<ItemInstance>.Operation op, int itemIndex, ItemInstance oldItem, ItemInstance newItem)
        {
            OnInventoryUpdated?.Invoke();
        }

        private void EnsureInputSubscription()
        {
            if (!isLocalPlayer) return;

            InputReader current = InputReader.Instance;
            if (current == subscribedInput) return;

            UnsubscribeInput();
            if (current == null) return;

            subscribedInput = current;
            subscribedInput.OnInteractPressed += HandleInteractPressed;
        }

        private void UnsubscribeInput()
        {
            if (subscribedInput == null) return;
            subscribedInput.OnInteractPressed -= HandleInteractPressed;
            subscribedInput = null;
        }

        private void Update()
        {
            if (!isLocalPlayer) return;

            EnsureInputSubscription();

            if (Keyboard.current != null)
            {
                if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.iKey.wasPressedThisFrame)
                {
                    ToggleInventoryPanel();
                }
                else if (isInventoryOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    CloseInventoryPanel();
                }
                else if (subscribedInput == null && Keyboard.current.fKey.wasPressedThisFrame)
                {
                    HandleInteractPressed();
                }
            }

            if (activeContainer != null)
            {
                float distSqr = (activeContainer.transform.position - transform.position).sqrMagnitude;
                if (distSqr > (maxInteractDistance + 0.5f) * (maxInteractDistance + 0.5f))
                {
                    CloseInventoryPanel();
                }
            }

            ScanNearbyInteractables();
        }

        private void ScanNearbyInteractables()
        {
            nearestWorldLoot = null;
            nearestContainer = null;

            const float lookInteractDistance = 3.2f;
            const float sphereCastRadius = 0.35f;

            // 1. Combined camera look search: narrow Raycast first, then SphereCast (0.35m, 3.2m)
            Camera cam = Camera.main;
            if (cam != null)
            {
                Vector3 rayOrigin = cam.transform.position;
                Vector3 rayDir = cam.transform.forward;

                if (TryFindLookInteractable(rayOrigin, rayDir, lookInteractDistance, 0f, out WorldLootItem rayLoot, out LootContainer rayContainer) ||
                    TryFindLookInteractable(rayOrigin, rayDir, lookInteractDistance, sphereCastRadius, out rayLoot, out rayContainer))
                {
                    nearestWorldLoot = rayLoot;
                    nearestContainer = rayContainer;
                    return;
                }
            }

            // 2. Fallback nearby scan with Line of Sight check
            float bestLootDistSqr = maxInteractDistance * maxInteractDistance;
            WorldLootItem[] worldLoot = FindObjectsByType<WorldLootItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < worldLoot.Length; i++)
            {
                WorldLootItem item = worldLoot[i];
                if (item == null || item.IsClaimed || item.Item.IsEmpty) continue;

                float dSqr = (item.transform.position - transform.position).sqrMagnitude;
                if (dSqr <= bestLootDistSqr && HasLineOfSight(item.transform, item.transform.position))
                {
                    bestLootDistSqr = dSqr;
                    nearestWorldLoot = item;
                }
            }

            float bestContainerDistSqr = containerInteractDistance * containerInteractDistance;
            LootContainer[] containers = FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < containers.Length; i++)
            {
                LootContainer container = containers[i];
                if (container == null) continue;

                float dSqr = (container.transform.position - transform.position).sqrMagnitude;
                if (dSqr <= bestContainerDistSqr && HasLineOfSight(container.transform, container.transform.position))
                {
                    bestContainerDistSqr = dSqr;
                    nearestContainer = container;
                }
            }
        }

        private bool TryFindLookInteractable(
            Vector3 origin,
            Vector3 direction,
            float maxDist,
            float radius,
            out WorldLootItem foundLoot,
            out LootContainer foundContainer)
        {
            foundLoot = null;
            foundContainer = null;

            RaycastHit[] hits = radius > 0f
                ? Physics.SphereCastAll(origin, radius, direction, maxDist, ~0, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin, direction, maxDist, ~0, QueryTriggerInteraction.Ignore);

            if (hits == null || hits.Length == 0) return false;

            float bestDist = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTransform = hits[i].transform;
                if (hitTransform == null || hitTransform.IsChildOf(transform)) continue;

                WorldLootItem loot = hitTransform.GetComponentInParent<WorldLootItem>();
                if (loot != null && !loot.IsClaimed && !loot.Item.IsEmpty)
                {
                    if (hits[i].distance < bestDist && HasLineOfSight(loot.transform, loot.transform.position))
                    {
                        bestDist = hits[i].distance;
                        foundLoot = loot;
                        foundContainer = null;
                    }
                    continue;
                }

                LootContainer container = hitTransform.GetComponentInParent<LootContainer>();
                if (container != null)
                {
                    if (hits[i].distance < bestDist && HasLineOfSight(container.transform, container.transform.position))
                    {
                        bestDist = hits[i].distance;
                        foundContainer = container;
                        foundLoot = null;
                    }
                }
            }

            return foundLoot != null || foundContainer != null;
        }

        public void HandleInteractPressed()
        {
            if (!isLocalPlayer) return;

            if (isInventoryOpen)
            {
                CloseInventoryPanel();
                return;
            }

            if (nearestWorldLoot != null && nearestWorldLoot.netIdentity != null)
            {
                CmdTryPickup(nearestWorldLoot.netId);
                return;
            }

            if (nearestContainer != null)
            {
                activeContainer = nearestContainer;
                isInventoryOpen = true;
                ApplyCursorState(true);
            }
        }

        public void ToggleInventoryPanel()
        {
            if (isInventoryOpen)
            {
                CloseInventoryPanel();
            }
            else
            {
                activeContainer = nearestContainer;
                isInventoryOpen = true;
                ApplyCursorState(true);
            }
        }

        public void CloseInventoryPanel()
        {
            isInventoryOpen = false;
            activeContainer = null;
            ApplyCursorState(false);
        }

        private static void ApplyCursorState(bool unlocked)
        {
#if UNITY_STANDALONE || UNITY_EDITOR
            Cursor.lockState = unlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlocked;
#endif
        }

        [Command]
        public void CmdTryPickup(uint targetNetId)
        {
            if (!IsPlayerAlive()) return;
            if (!NetworkServer.spawned.TryGetValue(targetNetId, out NetworkIdentity identity) || identity == null) return;
            if (!identity.TryGetComponent(out WorldLootItem worldLoot)) return;
            if (worldLoot.IsClaimed || worldLoot.Item.IsEmpty) return;

            if (!IsWithinRangeAndLineOfSight(worldLoot.transform, worldLoot.transform.position)) return;

            ItemInstance instance = worldLoot.Item;
            if (!TryClaimGuid(instance.uniqueGuid)) return;

            EnsureServerGrid();
            int maxStack = ItemDatabase.GetMaxStack(instance.itemId);
            if (!serverGrid.TryAddItem(instance, maxStack))
            {
                ReleaseGuid(instance.uniqueGuid);
                return;
            }

            if (!worldLoot.ServerTryMarkClaimed())
            {
                serverGrid.RemoveItem(instance.uniqueGuid);
                ReleaseGuid(instance.uniqueGuid);
                return;
            }

            SyncServerGridToList();
            NetworkServer.Destroy(worldLoot.gameObject);
        }

        [Command]
        public void CmdLootContainer(uint containerNetId, int slotIndex)
        {
            if (!IsPlayerAlive()) return;
            if (!NetworkServer.spawned.TryGetValue(containerNetId, out NetworkIdentity identity) || identity == null) return;
            if (!identity.TryGetComponent(out LootContainer container)) return;
            if (!container.ServerTryGetItem(slotIndex, out ItemInstance instance)) return;

            if (!IsWithinRangeAndLineOfSight(container.transform, container.transform.position)) return;
            if (!TryClaimGuid(instance.uniqueGuid)) return;

            EnsureServerGrid();
            int maxStack = ItemDatabase.GetMaxStack(instance.itemId);
            if (!serverGrid.TryAddItem(instance, maxStack))
            {
                ReleaseGuid(instance.uniqueGuid);
                return;
            }

            if (!container.ServerRemoveAt(slotIndex))
            {
                serverGrid.RemoveItem(instance.uniqueGuid);
                ReleaseGuid(instance.uniqueGuid);
                return;
            }

            SyncServerGridToList();
        }

        [Command]
        public void CmdDropItem(string uniqueGuid)
        {
            if (!IsPlayerAlive() || string.IsNullOrEmpty(uniqueGuid)) return;

            EnsureServerGrid();
            if (!serverGrid.TryGetItem(uniqueGuid, out ItemInstance item, out int slotIndex)) return;

            if (!serverGrid.RemoveAt(slotIndex, item.count)) return;
            SyncServerGridToList();

            // Создаём новый GUID для выброшенного объекта, оставляя старый заблокированным от повторного подбора/дюпа
            ItemInstance droppedInstance = ItemInstance.Create(item.itemId, item.count);
            Vector3 spawnPos = ComputeDropPosition();

            GameObject lootObj = SpawnWorldLootObject(spawnPos, droppedInstance);
            if (lootObj != null)
            {
                NetworkServer.Spawn(lootObj);
            }
        }

        [Server]
        public List<ItemInstance> ServerExtractAllItems()
        {
            EnsureServerGrid();
            List<ItemInstance> extracted = serverGrid.GetAllNonEmptyItems();
            serverGrid.Clear();
            Items.Clear();
            return extracted;
        }

        [Server]
        public void ServerHandleDeath(string menuSceneName = "MainMenu")
        {
            EnsureServerGrid();
            serverGrid.Clear();
            Items.Clear();

            if (connectionToClient != null)
            {
                TargetShowRaidFailed(connectionToClient, menuSceneName);
            }
        }

        [TargetRpc]
        private void TargetShowRaidFailed(NetworkConnectionToClient conn, string menuSceneName)
        {
            if (!isClient) return;
            LootAndExtractionUI ui = LootAndExtractionUI.GetOrCreate();
            ui.ShowRaidFailed(menuSceneName);
        }

        [Server]
        private void EnsureServerGrid()
        {
            if (serverGrid == null)
            {
                serverGrid = new InventoryGrid(maxSlots);
                serverGrid.LoadFrom(Items);
            }
        }

        [Server]
        private void SyncServerGridToList()
        {
            Items.Clear();
            if (serverGrid == null) return;

            List<ItemInstance> nonEmpty = serverGrid.GetAllNonEmptyItems();
            for (int i = 0; i < nonEmpty.Count; i++)
            {
                Items.Add(nonEmpty[i]);
            }
        }

        [Server]
        private bool IsPlayerAlive()
        {
            return !TryGetComponent(out IDamageable dmg) || dmg.IsAlive;
        }

        [Server]
        private bool IsWithinRangeAndLineOfSight(Transform targetRoot, Vector3 targetPos)
        {
            float dist = Vector3.Distance(transform.position, targetPos);
            if (dist > maxInteractDistance) return false;

            return HasLineOfSight(targetRoot, targetPos);
        }

        private bool HasLineOfSight(Transform targetRoot, Vector3 targetPos)
        {
            Vector3 eyePos = transform.position + Vector3.up * eyeHeightFallback;
            if (isLocalPlayer && Camera.main != null)
            {
                eyePos = Camera.main.transform.position;
            }

            Vector3 targetCheckPos = targetPos + Vector3.up * 0.25f;

            if (Physics.Linecast(eyePos, targetCheckPos, out RaycastHit hit, lineOfSightMask, QueryTriggerInteraction.Ignore))
            {
                Transform hitTransform = hit.transform;
                if (hitTransform != null &&
                    !hitTransform.IsChildOf(transform) &&
                    targetRoot != null &&
                    !hitTransform.IsChildOf(targetRoot))
                {
                    return false;
                }
            }

            return true;
        }

        [Server]
        private Vector3 ComputeDropPosition()
        {
            Vector3 eyePos = transform.position + Vector3.up * 0.9f;
            Vector3 desired = eyePos + transform.forward * dropForwardDistance;

            if (Physics.Linecast(eyePos, desired, out RaycastHit wallHit, lineOfSightMask, QueryTriggerInteraction.Ignore))
            {
                desired = wallHit.point + wallHit.normal * 0.25f;
            }

            if (Physics.Raycast(desired + Vector3.up * 0.5f, Vector3.down, out RaycastHit groundHit, 3.0f, lineOfSightMask, QueryTriggerInteraction.Ignore))
            {
                desired.y = groundHit.point.y + 0.25f;
            }
            else
            {
                desired.y = transform.position.y + 0.25f;
            }

            return desired;
        }

        [Server]
        private GameObject SpawnWorldLootObject(Vector3 position, ItemInstance instance)
        {
            GameObject obj;
            if (worldLootPrefab != null)
            {
                obj = Instantiate(worldLootPrefab, position, Quaternion.identity);
            }
            else
            {
                Debug.LogWarning("[NetworkInventory] worldLootPrefab is not assigned; cannot spawn networked dropped item.");
                return null;
            }

            if (obj.TryGetComponent(out WorldLootItem worldLoot))
            {
                worldLoot.ServerInitialize(instance);
            }

            return obj;
        }
    }
}
