using System;
using System.Collections.Generic;

namespace Faultline.Inventory
{
    public class InventoryGrid
    {
        private readonly List<ItemInstance> slots;

        public int Capacity => slots.Count;
        public IReadOnlyList<ItemInstance> Slots => slots;

        public InventoryGrid(int capacity = 12)
        {
            int safeCapacity = Math.Max(1, capacity);
            slots = new List<ItemInstance>(safeCapacity);
            for (int i = 0; i < safeCapacity; i++)
            {
                slots.Add(ItemInstance.Empty);
            }
        }

        public bool TryAddItem(ItemInstance item, int maxStack = 1)
        {
            if (item.IsEmpty) return false;

            int clampedMaxStack = Math.Max(1, maxStack);
            int remaining = item.count;

            // Сначала пытаемся доложить в существующие неполные стаки того же itemId
            if (clampedMaxStack > 1)
            {
                for (int i = 0; i < slots.Count && remaining > 0; i++)
                {
                    ItemInstance existing = slots[i];
                    if (existing.IsEmpty) continue;
                    if (!string.Equals(existing.itemId, item.itemId, StringComparison.Ordinal)) continue;
                    if (existing.count >= clampedMaxStack) continue;

                    int space = clampedMaxStack - existing.count;
                    int toAdd = Math.Min(space, remaining);
                    existing.count += toAdd;
                    slots[i] = existing;
                    remaining -= toAdd;
                }
            }

            // Проверяем, хватит ли пустых слотов для остатка
            if (remaining > 0)
            {
                int neededSlots = (remaining + clampedMaxStack - 1) / clampedMaxStack;
                if (GetFreeSlotCount() < neededSlots)
                {
                    return false;
                }

                bool firstNewSlot = true;
                for (int i = 0; i < slots.Count && remaining > 0; i++)
                {
                    if (!slots[i].IsEmpty) continue;

                    int chunk = Math.Min(clampedMaxStack, remaining);
                    string guid = firstNewSlot && !string.IsNullOrEmpty(item.uniqueGuid) && !HasGuid(item.uniqueGuid)
                        ? item.uniqueGuid
                        : Guid.NewGuid().ToString("N");

                    slots[i] = new ItemInstance(guid, item.itemId, chunk);
                    remaining -= chunk;
                    firstNewSlot = false;
                }
            }

            return true;
        }

        public bool TryAddItem(ItemData data, int count)
        {
            if (data == null || count <= 0) return false;
            return TryAddItem(ItemInstance.Create(data.ItemId, count), data.MaxStack);
        }

        public bool RemoveItem(string uniqueGuid, int amount = int.MaxValue)
        {
            if (string.IsNullOrEmpty(uniqueGuid) || amount <= 0) return false;

            for (int i = 0; i < slots.Count; i++)
            {
                ItemInstance slot = slots[i];
                if (slot.IsEmpty) continue;
                if (!string.Equals(slot.uniqueGuid, uniqueGuid, StringComparison.Ordinal)) continue;

                return RemoveAt(i, amount);
            }

            return false;
        }

        public bool RemoveAt(int slotIndex, int amount = int.MaxValue)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count || amount <= 0) return false;

            ItemInstance slot = slots[slotIndex];
            if (slot.IsEmpty) return false;

            if (amount >= slot.count)
            {
                slots[slotIndex] = ItemInstance.Empty;
            }
            else
            {
                slot.count -= amount;
                slots[slotIndex] = slot;
            }

            return true;
        }

        public bool TryGetItem(string uniqueGuid, out ItemInstance found, out int slotIndex)
        {
            if (!string.IsNullOrEmpty(uniqueGuid))
            {
                for (int i = 0; i < slots.Count; i++)
                {
                    if (!slots[i].IsEmpty && string.Equals(slots[i].uniqueGuid, uniqueGuid, StringComparison.Ordinal))
                    {
                        found = slots[i];
                        slotIndex = i;
                        return true;
                    }
                }
            }

            found = ItemInstance.Empty;
            slotIndex = -1;
            return false;
        }

        public bool HasItem(string itemId, int minCount = 1)
        {
            if (string.IsNullOrEmpty(itemId) || minCount <= 0) return false;
            return GetTotalCount(itemId) >= minCount;
        }

        public bool HasGuid(string uniqueGuid)
        {
            if (string.IsNullOrEmpty(uniqueGuid)) return false;

            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty && string.Equals(slots[i].uniqueGuid, uniqueGuid, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetTotalCount(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;

            int total = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty && string.Equals(slots[i].itemId, itemId, StringComparison.Ordinal))
                {
                    total += slots[i].count;
                }
            }

            return total;
        }

        public int GetFreeSlotCount()
        {
            int count = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].IsEmpty) count++;
            }
            return count;
        }

        public List<ItemInstance> GetAllNonEmptyItems()
        {
            List<ItemInstance> result = new List<ItemInstance>();
            for (int i = 0; i < slots.Count; i++)
            {
                if (!slots[i].IsEmpty)
                {
                    result.Add(slots[i]);
                }
            }
            return result;
        }

        public void LoadFrom(IEnumerable<ItemInstance> source)
        {
            Clear();
            if (source == null) return;

            int i = 0;
            foreach (ItemInstance item in source)
            {
                if (i >= slots.Count) break;
                if (item.IsEmpty) continue;
                slots[i++] = item;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i] = ItemInstance.Empty;
            }
        }
    }
}
