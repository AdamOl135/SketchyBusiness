using System;
using Scrubble.Drawing;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Instantiates the match's map (from the <see cref="MapCatalog"/>) and keeps it in step with the host's choice: when the
    /// replicated active map changes, the old map is swapped for the new one and our own avatar is moved to its spawn area.
    /// Everything that needs the map's places asks <see cref="Current"/>.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class MapLoader : MonoBehaviour
    {
        [SerializeField] private MapCatalog catalog;
        [SerializeField] private MatchNetworkState state;
        [Tooltip("The canvas the map's screen shows.")]
        [SerializeField] private CanvasSurface canvasSurface;
        [Tooltip("Maps the mouse onto the map's screen.")]
        [SerializeField] private ScreenSurfacePointer pointer;

        private MapRoot current;
        private GameObject instance;

        /// <summary>The loaded map's places (never null after Awake).</summary>
        public MapRoot Current => current;

        /// <summary>Index of the loaded map in the catalog.</summary>
        public int CurrentIndex { get; private set; } = -1;

        /// <summary>Raised after a different map replaced the previous one.</summary>
        public event Action<MapRoot> Changed;

        private void Awake() => Load(0, moveAvatar: false);

        private void OnEnable()
        {
            state.Changed += HandleStateChanged;
            HandleStateChanged();
        }

        private void OnDisable() => state.Changed -= HandleStateChanged;

        private void HandleStateChanged()
        {
            if (!state.IsActive)
                return;

            int wanted = MapChoice.Clamp(state.ActiveMap, catalog.Count);
            if (wanted >= 0 && wanted != CurrentIndex)
                Load(wanted, moveAvatar: true);
        }

        private void Load(int index, bool moveAvatar)
        {
            MapDefinition definition = catalog.Get(index);
            if (definition == null || definition.Prefab == null)
            {
                Debug.LogError($"[Maps] Map {index} has no prefab.");
                return;
            }

            if (instance != null)
            {
                instance.SetActive(false);
                Destroy(instance);
            }

            instance = Instantiate(definition.Prefab, transform);
            instance.name = definition.DisplayName;
            current = instance.GetComponent<MapRoot>();
            CurrentIndex = index;

            current.ScreenDisplay.Bind(canvasSurface);
            pointer.SetSurface(current.Screen);
            current.ApplyAmbient();

            if (moveAvatar && PlayerAvatar.Local != null)
                PlayerAvatar.Local.Motor.Teleport(current.SpawnArea.RandomPoint(), current.SpawnArea.FacingYaw);

            Debug.Log($"[Maps] Loaded '{definition.DisplayName}' (index {index}).");
            Changed?.Invoke(current);
        }
    }
}
