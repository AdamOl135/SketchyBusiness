using System;
using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>Where on the avatar an accessory sits. Never reorder: the catalog stores the number.</summary>
    public enum AccessorySocket : byte
    {
        /// <summary>On top of the head (hats). The default, so older entries stay where they were.</summary>
        Head = 0,
        /// <summary>On the front of the face between the eyes (glasses, a mask).</summary>
        Face = 1,
        /// <summary>Around the left wrist, moving with the arm (a watch).</summary>
        LeftWrist = 2,
        /// <summary>On the front of the chest (a bow tie).</summary>
        Chest = 3
    }

    /// <summary>
    /// Every avatar accessory, in a fixed order: index 1 is the first entry (0 means none). Adding accessories is
    /// data only: append an entry with a prefab that sits on one of the avatar's sockets. Never reorder or remove entries, since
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
            [Tooltip("Placed on the avatar's socket named below; no colliders.")]
            public GameObject Prefab;
            [Tooltip("Where the prefab sits on the avatar (its local origin is the socket).")]
            public AccessorySocket Socket;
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
