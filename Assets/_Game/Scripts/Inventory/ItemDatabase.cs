using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faultline.Inventory
{
    public static class ItemDatabase
    {
        private const string ResourcesFolder = "Items";

        private static Dictionary<string, ItemData> cache;

        public static void EnsureLoaded()
        {
            if (cache != null && cache.Count > 0) return;

            cache = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
            ItemData[] items = Resources.LoadAll<ItemData>(ResourcesFolder);
            if (items == null) return;

            for (int i = 0; i < items.Length; i++)
            {
                Register(items[i]);
            }
        }

        public static void Register(ItemData data)
        {
            if (data == null || string.IsNullOrEmpty(data.ItemId)) return;
            if (cache == null) cache = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
            cache[data.ItemId] = data;
        }

        public static ItemData Get(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            EnsureLoaded();
            return cache.TryGetValue(itemId, out ItemData data) ? data : null;
        }

        public static int GetMaxStack(string itemId)
        {
            ItemData data = Get(itemId);
            return data != null ? data.MaxStack : 1;
        }

        public static string GetDisplayName(string itemId)
        {
            ItemData data = Get(itemId);
            return data != null ? data.ItemName : itemId;
        }

        public static void ClearCache()
        {
            cache = null;
        }
    }
}
