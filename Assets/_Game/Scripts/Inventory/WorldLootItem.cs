using Mirror;
using UnityEngine;

namespace Faultline.Inventory
{
    [RequireComponent(typeof(NetworkIdentity))]
    public class WorldLootItem : NetworkBehaviour
    {
        [SyncVar(hook = nameof(OnItemSynced))]
        private ItemInstance item;

        [SyncVar]
        private bool isClaimed;

        [SerializeField] private Renderer targetRenderer;
        [SerializeField] private float bobAmplitude = 0.05f;
        [SerializeField] private float bobSpeed = 2.0f;

        private Vector3 startLocalPos;
        private bool visualsInitialized;

        public ItemInstance Item => item;
        public bool IsClaimed => isClaimed;

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<Renderer>();
            }
        }

        private void Start()
        {
            startLocalPos = transform.localPosition;
            ApplyVisualColor(item);
            visualsInitialized = true;
        }

        private void Update()
        {
            if (!isClient || !visualsInitialized) return;
            Vector3 pos = startLocalPos;
            pos.y += Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
            transform.localPosition = pos;
        }

        [Server]
        public void ServerInitialize(ItemInstance instance)
        {
            item = instance;
            isClaimed = false;
            ApplyVisualColor(instance);
        }

        [Server]
        public bool ServerTryMarkClaimed()
        {
            if (isClaimed) return false;
            isClaimed = true;
            return true;
        }

        public string GetDisplayLabel()
        {
            if (item.IsEmpty) return "Loot";
            string name = ItemDatabase.GetDisplayName(item.itemId);
            return item.count > 1 ? $"{name} x{item.count}" : name;
        }

        private void OnItemSynced(ItemInstance oldItem, ItemInstance newItem)
        {
            ApplyVisualColor(newItem);
        }

        private void ApplyVisualColor(ItemInstance instance)
        {
            if (targetRenderer == null || instance.IsEmpty) return;

            ItemData data = ItemDatabase.Get(instance.itemId);
            if (data == null) return;

            Color tint;
            switch (data.ItemType)
            {
                case ItemType.Weapon:
                    tint = new Color(0.95f, 0.55f, 0.20f);
                    break;
                case ItemType.Ammo:
                    tint = new Color(0.92f, 0.80f, 0.22f);
                    break;
                case ItemType.Meds:
                    tint = new Color(0.25f, 0.88f, 0.45f);
                    break;
                case ItemType.Valuables:
                    tint = new Color(0.32f, 0.82f, 1.00f);
                    break;
                default:
                    tint = new Color(0.62f, 0.65f, 0.70f);
                    break;
            }

            if (targetRenderer.material != null)
            {
                targetRenderer.material.color = tint;
                if (targetRenderer.material.HasProperty("_BaseColor"))
                {
                    targetRenderer.material.SetColor("_BaseColor", tint);
                }
            }
        }
    }
}
