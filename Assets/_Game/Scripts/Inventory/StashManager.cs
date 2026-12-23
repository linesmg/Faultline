using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Faultline.Inventory
{
    [Serializable]
    public class StashSaveData
    {
        public List<ItemInstance> items = new List<ItemInstance>();
        public int totalExtractions;
        public string lastExtractedUtc = string.Empty;
    }

    public static class StashManager
    {
        private const string DefaultFileName = "faultline_stash.json";
        private const string CreditsPrefsKey = "Pref_Credits";
        private const int DefaultCredits = 10000;
        private static readonly object FileLock = new object();

        public static int GetCredits()
        {
            return PlayerPrefs.GetInt(CreditsPrefsKey, DefaultCredits);
        }

        public static void SetCredits(int amount)
        {
            PlayerPrefs.SetInt(CreditsPrefsKey, Mathf.Max(0, amount));
            PlayerPrefs.Save();
        }

        public static int AddCredits(int delta)
        {
            int next = Mathf.Max(0, GetCredits() + delta);
            SetCredits(next);
            return next;
        }

        public static int SellItemStack(string uniqueGuid, int itemIndex, int unitPrice, string customFileName = null)
        {
            lock (FileLock)
            {
                StashSaveData data = LoadStash(customFileName);
                int removeIdx = -1;

                if (!string.IsNullOrEmpty(uniqueGuid))
                {
                    for (int i = 0; i < data.items.Count; i++)
                    {
                        if (string.Equals(data.items[i].uniqueGuid, uniqueGuid, StringComparison.Ordinal))
                        {
                            removeIdx = i;
                            break;
                        }
                    }
                }

                if (removeIdx < 0 && itemIndex >= 0 && itemIndex < data.items.Count)
                {
                    removeIdx = itemIndex;
                }

                if (removeIdx < 0) return 0;

                ItemInstance sold = data.items[removeIdx];
                data.items.RemoveAt(removeIdx);
                SaveStash(data, customFileName);

                int earned = Mathf.Max(0, unitPrice) * Mathf.Max(0, sold.count);
                AddCredits(earned);
                return earned;
            }
        }

        public static string GetStashFilePath(string customFileName = null)
        {
            string fileName = string.IsNullOrWhiteSpace(customFileName) ? DefaultFileName : customFileName;
            return Path.Combine(Application.persistentDataPath, fileName);
        }

        public static StashSaveData LoadStash(string customFileName = null)
        {
            lock (FileLock)
            {
                string path = GetStashFilePath(customFileName);
                if (!File.Exists(path))
                {
                    return new StashSaveData();
                }

                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    if (string.IsNullOrWhiteSpace(json))
                    {
                        return new StashSaveData();
                    }

                    StashSaveData data = JsonUtility.FromJson<StashSaveData>(json);
                    if (data == null)
                    {
                        return new StashSaveData();
                    }

                    if (data.items == null)
                    {
                        data.items = new List<ItemInstance>();
                    }

                    return data;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StashManager] Failed to load stash from '{path}': {ex.Message}");
                    return new StashSaveData();
                }
            }
        }

        public static bool SaveStash(StashSaveData data, string customFileName = null)
        {
            if (data == null) return false;
            if (data.items == null) data.items = new List<ItemInstance>();

            lock (FileLock)
            {
                string path = GetStashFilePath(customFileName);
                string tmpPath = path + ".tmp";

                try
                {
                    string directory = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    string json = JsonUtility.ToJson(data, true);
                    byte[] bytes = Encoding.UTF8.GetBytes(json);

                    using (FileStream fs = new FileStream(tmpPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        fs.Write(bytes, 0, bytes.Length);
                        fs.Flush(true);
                    }

                    if (File.Exists(path))
                    {
                        try
                        {
                            File.Replace(tmpPath, path, null, true);
                        }
                        catch (PlatformNotSupportedException)
                        {
                            File.Delete(path);
                            File.Move(tmpPath, path);
                        }
                    }
                    else
                    {
                        File.Move(tmpPath, path);
                    }

                    return true;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[StashManager] Failed atomic stash save to '{path}': {ex.Message}");
                    try
                    {
                        if (File.Exists(tmpPath)) File.Delete(tmpPath);
                    }
                    catch
                    {
                        // Ignore cleanup error
                    }
                    return false;
                }
            }
        }

        public static StashSaveData AppendToStash(IEnumerable<ItemInstance> extractedItems, string customFileName = null)
        {
            lock (FileLock)
            {
                StashSaveData data = LoadStash(customFileName);

                if (extractedItems != null)
                {
                    HashSet<string> existingGuids = new HashSet<string>(StringComparer.Ordinal);
                    for (int i = 0; i < data.items.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(data.items[i].uniqueGuid))
                        {
                            existingGuids.Add(data.items[i].uniqueGuid);
                        }
                    }

                    foreach (ItemInstance item in extractedItems)
                    {
                        if (item.IsEmpty) continue;
                        if (!string.IsNullOrEmpty(item.uniqueGuid) && !existingGuids.Add(item.uniqueGuid))
                        {
                            continue;
                        }
                        data.items.Add(item);
                    }
                }

                data.totalExtractions += 1;
                data.lastExtractedUtc = DateTime.UtcNow.ToString("O");
                SaveStash(data, customFileName);
                return data;
            }
        }
    }
}
