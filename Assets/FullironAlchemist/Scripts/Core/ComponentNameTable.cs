using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    [CreateAssetMenu(menuName = "Fulliron/Component Name Table", fileName = "ComponentNameTable")]
    public class ComponentNameTable : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string key;
            public string displayName;
        }

        public List<Entry> entries = new List<Entry>();

        [NonSerialized] Dictionary<string, string> cache;

        public string Resolve(string key, string fallback)
        {
            if (string.IsNullOrWhiteSpace(key))
                return fallback;

            EnsureCache();
            return cache.TryGetValue(key, out var name) && !string.IsNullOrWhiteSpace(name)
                ? name
                : fallback;
        }

        public bool HasEntry(string key)
        {
            EnsureCache();
            return !string.IsNullOrWhiteSpace(key) && cache.ContainsKey(key);
        }

        void EnsureCache()
        {
            if (cache != null)
                return;

            cache = new Dictionary<string, string>();
            if (entries == null)
                return;

            for (int i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.key))
                    continue;
                cache[entry.key] = entry.displayName;
            }
        }

        void OnValidate()
        {
            cache = null;
        }
    }
}
