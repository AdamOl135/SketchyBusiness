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
    }
}
