using System;
using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// Every avatar accessory, in a fixed order: index 1 is the first entry (0 means none). Adding accessories is
    /// data only: append an entry with a prefab that sits on the head socket. Never reorder or remove entries, since
    /// saved appearances and the network refer to them by index.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrubble/Accessory Catalog", fileName = "AccessoryCatalog")]
    public sealed class AccessoryCatalog : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            [Tooltip("Stable id for saves and future unlocks, e.g. \"party_hat\".")]
            public string Id;
            public string DisplayName;
            [Tooltip("Placed on the avatar's head socket; no colliders.")]
            public GameObject Prefab;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        /// <summary>Number of accessories (valid indices are 0 = none through Count).</summary>
        public int Count => entries.Length;

        public bool IsValid(byte accessory) => accessory <= entries.Length;

        /// <summary>The entry for a 1-based accessory index.</summary>
        public bool TryGet(byte accessory, out Entry entry)
        {
            bool found = accessory >= 1 && accessory <= entries.Length;
            entry = found ? entries[accessory - 1] : default;
            return found;
        }

        public void SetEntries(Entry[] newEntries) => entries = newEntries ?? Array.Empty<Entry>();
    }
}
