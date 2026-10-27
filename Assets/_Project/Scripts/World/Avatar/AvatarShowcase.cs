using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// For posing a character in the editor (a picture for the menu, a trailer): put it on a PlayerAvatar that sits in a scene or prefab and
    /// pick the colour, the accessory and whether the name tag shows. It updates live in the Scene and Game views without entering Play mode.
    /// It does nothing while the game runs and is never put on the game's own avatar prefab.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [AddComponentMenu("Scrubble/Avatar Showcase")]
    public sealed class AvatarShowcase : MonoBehaviour
    {
        private const string AccessoryObjectName = "Showcase Accessory";

        [Tooltip("Where the accessories come from (filled in automatically).")]
        [SerializeField] private AccessoryCatalog catalog;
        [Tooltip("The body colour; the darker trim is derived from it, like in the game.")]
        [SerializeField] private Color bodyColor = new(0.2f, 0.6f, 0.95f);
        [Tooltip("0 = none, then the catalog's accessories in order (1 = first).")]
        [Min(0)]
        [SerializeField] private int accessory;
        [Tooltip("Which accessory the number above picks (shown for your information).")]
        [SerializeField] private string accessoryName = "None";
        [SerializeField] private bool showNameTag = true;
        [SerializeField, HideInInspector] private int shownAccessory = -1;

#if UNITY_EDITOR
        private void Reset()
        {
            string[] found = UnityEditor.AssetDatabase.FindAssets("t:AccessoryCatalog");
            if (found.Length > 0)
                catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(UnityEditor.AssetDatabase.GUIDToAssetPath(found[0]));
        }

        private void OnEnable() => ApplyLater();

        private void OnValidate() => ApplyLater();

        // Changing the hierarchy is not allowed while a component is being validated: do it a moment later.
        private void ApplyLater() => UnityEditor.EditorApplication.delayCall += Apply;

        private void Apply()
        {
            if (this == null || Application.isPlaying)
                return;

            var rig = GetComponentInChildren<AvatarRig>(true);
            if (rig == null)
                return;

            new AvatarLook(rig, null).Apply(bodyColor, 0);

            Transform tag = transform.Find("Name Tag");
            if (tag != null && tag.gameObject.activeSelf != showNameTag)
                tag.gameObject.SetActive(showNameTag);

            ShowAccessory(rig);
        }

        private void ShowAccessory(AvatarRig rig)
        {
            if (rig.AccessorySocket == null)
                return;

            AccessoryCatalog.Entry entry = default;
            int count = catalog != null ? catalog.Count : 0;
            accessory = Mathf.Clamp(accessory, 0, count);
            bool wanted = accessory > 0 && catalog.TryGet((byte)accessory, out entry) && entry.Prefab != null;
            accessoryName = wanted ? (string.IsNullOrEmpty(entry.DisplayName) ? entry.Id : entry.DisplayName) : "None";

            // The previous accessory may sit on any of the sockets.
            Transform existing = null;
            foreach (Transform child in rig.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == AccessoryObjectName)
                {
                    existing = child;
                    break;
                }
            }
            if (existing != null && shownAccessory == accessory)
                return;

            if (existing != null)
                DestroyImmediate(existing.gameObject);
            shownAccessory = accessory;
            if (!wanted)
                return;

            Transform socket = rig.SocketFor(entry.Socket);
            var instance = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(entry.Prefab, socket);
            instance.name = AccessoryObjectName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            SetLayer(instance.transform, rig.gameObject.layer);
        }

        private static void SetLayer(Transform target, int layer)
        {
            target.gameObject.layer = layer;
            foreach (Transform child in target)
                SetLayer(child, layer);
        }
#endif
    }
}
