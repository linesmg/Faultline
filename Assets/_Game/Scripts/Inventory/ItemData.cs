using UnityEngine;

namespace Faultline.Inventory
{
    public enum ItemType : byte
    {
        Weapon = 0,
        Ammo = 1,
        Meds = 2,
        Valuables = 3,
        Junk = 4
    }

    [CreateAssetMenu(fileName = "NewItemData", menuName = "Faultline/Inventory/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string itemId = "item_id";
        [SerializeField] private string itemName = "New Item";
        [TextArea(2, 4)]
        [SerializeField] private string description = string.Empty;
        [SerializeField] private Sprite icon;
        [SerializeField] private ItemType itemType = ItemType.Junk;

        [Header("Stack & Economy")]
        [SerializeField] private int maxStack = 1;
        [SerializeField] private float weight = 0.5f;
        [SerializeField] private int basePrice = 100;

        public string ItemId => itemId;
        public string ItemName => itemName;
        public string Description => description;
        public Sprite Icon => icon;
        public ItemType ItemType => itemType;
        public int MaxStack => Mathf.Max(1, maxStack);
        public float Weight => Mathf.Max(0f, weight);
        public int BasePrice => Mathf.Max(0, basePrice);

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(itemId))
            {
                itemId = name.ToLowerInvariant().Replace(' ', '_');
            }

            maxStack = Mathf.Max(1, maxStack);
            weight = Mathf.Max(0f, weight);
            basePrice = Mathf.Max(0, basePrice);
        }
    }
}
