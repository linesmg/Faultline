using System;

namespace Faultline.Inventory
{
    [Serializable]
    public struct ItemInstance : IEquatable<ItemInstance>
    {
        public string uniqueGuid;
        public string itemId;
        public int count;

        public bool IsEmpty => string.IsNullOrEmpty(itemId) || count <= 0;

        public ItemInstance(string uniqueGuid, string itemId, int count)
        {
            this.uniqueGuid = uniqueGuid ?? string.Empty;
            this.itemId = itemId ?? string.Empty;
            this.count = count;
        }

        public static ItemInstance Create(string itemId, int count)
        {
            return new ItemInstance(Guid.NewGuid().ToString("N"), itemId, Math.Max(0, count));
        }

        public static ItemInstance Empty => new ItemInstance(string.Empty, string.Empty, 0);

        public bool Equals(ItemInstance other)
        {
            return string.Equals(uniqueGuid, other.uniqueGuid, StringComparison.Ordinal)
                && string.Equals(itemId, other.itemId, StringComparison.Ordinal)
                && count == other.count;
        }

        public override bool Equals(object obj)
        {
            return obj is ItemInstance other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = uniqueGuid != null ? uniqueGuid.GetHashCode() : 0;
                hash = (hash * 397) ^ (itemId != null ? itemId.GetHashCode() : 0);
                hash = (hash * 397) ^ count;
                return hash;
            }
        }
    }
}
