using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>The maps the host can pick from, in lobby order. Every peer has the same catalog (it ships with the game).</summary>
    [CreateAssetMenu(fileName = "MapCatalog", menuName = "Scrubble/Map Catalog")]
    public sealed class MapCatalog : ScriptableObject
    {
        [SerializeField] private List<MapDefinition> maps = new();

        public int Count => maps.Count;

        /// <summary>The map at <paramref name="index"/> (out of range falls back to the first).</summary>
        public MapDefinition Get(int index) => maps.Count == 0 ? null : maps[index >= 0 && index < maps.Count ? index : 0];

        /// <summary>Text for the map button: the map's name, or null for Random (the caller localizes it).</summary>
        public string NameOf(int choice) => choice == MapChoice.Random ? null : Get(choice)?.LocalizedName;
    }
}
