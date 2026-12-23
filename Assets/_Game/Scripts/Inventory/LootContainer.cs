using Mirror;
using UnityEngine;

namespace Faultline.Inventory
{
    [RequireComponent(typeof(NetworkIdentity))]
    public class LootContainer : NetworkBehaviour
    {
        public const float DefaultOpenDistance = 2.5f;

        [Header("Container Settings")]
        [SerializeField] private string containerName = "Supply Crate";
        [SerializeField] private float openDistance = DefaultOpenDistance;
        [SerializeField] private int minItems = 2;
        [SerializeField] private int maxItems = 4;

        [Header("Loot Table")]
        [SerializeField] private ItemData[] possibleLoot;

        public readonly SyncList<ItemInstance> Items = new SyncList<ItemInstance>();

        public string ContainerName => containerName;
        public float OpenDistance => openDistance;

        public override void OnStartServer()
        {
            base.OnStartServer();

            if (Items.Count == 0)
            {
                ServerGenerateLoot();
            }
        }

        [Server]
        public void ServerGenerateLoot()
        {
            Items.Clear();

            ItemData[] table = possibleLoot;
            if (table == null || table.Length == 0)
            {
                table = Resources.LoadAll<ItemData>("Items");
            }

            if (table == null || table.Length == 0) return;

            int minCount = Mathf.Clamp(minItems, 0, 12);
            int maxCount = Mathf.Clamp(maxItems, minCount, 12);
            int itemCount = Random.Range(minCount, maxCount + 1);

            for (int i = 0; i < itemCount; i++)
            {
                ItemData data = table[Random.Range(0, table.Length)];
                if (data == null) continue;

                int stackAmount = data.MaxStack > 1
                    ? Random.Range(1, Mathf.Min(data.MaxStack, data.ItemType == ItemType.Ammo ? 30 : 3) + 1)
                    : 1;

                Items.Add(ItemInstance.Create(data.ItemId, stackAmount));
            }
        }

        [Server]
        public bool ServerTryGetItem(int slotIndex, out ItemInstance instance)
        {
            if (slotIndex < 0 || slotIndex >= Items.Count)
            {
                instance = ItemInstance.Empty;
                return false;
            }

            instance = Items[slotIndex];
            return !instance.IsEmpty;
        }

        [Server]
        public bool ServerRemoveAt(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= Items.Count) return false;
            Items.RemoveAt(slotIndex);
            return true;
        }

        public bool CanInteract(Transform playerTransform)
        {
            if (playerTransform == null) return false;
            float distSqr = (playerTransform.position - transform.position).sqrMagnitude;
            return distSqr <= openDistance * openDistance;
        }
    }
}
