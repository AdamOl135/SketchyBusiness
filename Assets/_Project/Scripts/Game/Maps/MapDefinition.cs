using System.Text;
using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>
    /// One playable map: a name for the lobby and the prefab holding its geometry. The prefab's root carries a MapRoot with the
    /// spawn area, podium, screen and the other places the game needs; adding a map is adding a prefab and a definition here.
    /// </summary>
    [CreateAssetMenu(fileName = "Map", menuName = "Scrubble/Map Definition")]
    public sealed class MapDefinition : ScriptableObject
    {
        [Tooltip("Shown in the lobby and menu map button.")]
        [SerializeField] private string displayName = "Theater";
        [Tooltip("The map's geometry; its root has a MapRoot component.")]
        [SerializeField] private GameObject prefab;

        public string DisplayName => displayName;
        public GameObject Prefab => prefab;

        /// <summary>The name in the player's language: the "Map_..." entry for this map, or the display name when the table has none.</summary>
        public string LocalizedName => Loc.GetOr(LocalizationKey(displayName), displayName);

        /// <summary>"Sci-Fi Hangar" → "Map_SciFiHangar" (letters and digits only).</summary>
        public static string LocalizationKey(string mapName)
        {
            var key = new StringBuilder("Map_");
            foreach (char letter in mapName ?? string.Empty)
            {
                if (char.IsLetterOrDigit(letter))
                    key.Append(letter);
            }
            return key.ToString();
        }
    }
}
