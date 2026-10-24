using Scrubble.Game;
using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The theater is a map: <see cref="TheaterBuilder"/> generates its prefab, and a MapDefinition plus the MapCatalog make it
    /// selectable. The Game scene only holds a MapLoader, which instantiates the chosen map at runtime.
    /// Once <c>Theater.prefab</c> exists it is the source of truth: Build Scenes leaves it alone, so edits made by hand in Unity
    /// survive. <c>Tools > Scrubble > Regenerate Theater Map</c> rebuilds it from the code (and discards hand edits).
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string TheaterPrefabPath = MapFolder + "/Theater.prefab";
        private const string TheaterDefinitionPath = MapFolder + "/Map_Theater.asset";

        private struct TheaterRefs
        {
            /// <summary>The theater prefab's overview pose (the camera's starting pose in the scene).</summary>
            public Transform OverviewPose;
            public int EnvironmentLayer;
        }

        [MenuItem("Tools/Scrubble/Regenerate Theater Map (discards hand edits)")]
        private static void RegenerateTheaterMap()
        {
            if (!EditorUtility.DisplayDialog("Regenerate the theater map?",
                    "This rebuilds Maps/Theater.prefab from the generator code and throws away any changes made to it by hand in Unity.", "Regenerate", "Cancel"))
                return;

            BuildTheaterMap(regenerate: true);
            AssetDatabase.SaveAssets();
            Debug.Log("[Scrubble] Regenerated Maps/Theater.prefab from TheaterBuilder.");
        }

        /// <summary>Generates the theater prefab (if it is missing) and registers it in the map catalog.</summary>
        private static TheaterRefs BuildTheaterMap(bool regenerate = false)
        {
            EnsureAssetFolder(MapFolder);

            // Keep the existing prefab (and any hand edits in it); only a missing one, or an explicit regenerate, builds it.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TheaterPrefabPath);
            if (prefab == null || regenerate)
            {
                GameObject root = new TheaterBuilder("Theater").Build();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, TheaterPrefabPath);
                Object.DestroyImmediate(root);
            }

            var definition = LoadOrCreate<MapDefinition>(TheaterDefinitionPath);
            var definitionObject = new SerializedObject(definition);
            definitionObject.FindProperty("displayName").stringValue = "Theater";
            definitionObject.FindProperty("prefab").objectReferenceValue = prefab;
            definitionObject.ApplyModifiedPropertiesWithoutUndo();

            var catalog = LoadOrCreate<MapCatalog>(MapCatalogPath);
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty maps = catalogObject.FindProperty("maps");
            if (maps.arraySize == 0)
                maps.arraySize = 1;
            maps.GetArrayElementAtIndex(0).objectReferenceValue = definition;
            catalogObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            EditorUtility.SetDirty(catalog);

            return new TheaterRefs
            {
                OverviewPose = prefab.GetComponent<MapRoot>().OverviewPose,
                EnvironmentLayer = EnsureLayer(EnvironmentLayerName)
            };
        }

        /// <summary>Creates every missing folder along an "Assets/..." path.</summary>
        internal static void EnsureAssetFolder(string path)
        {
            string parent = "Assets";
            foreach (string part in path.Substring("Assets/".Length).Split('/'))
            {
                string next = parent + "/" + part;
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(parent, part);
                parent = next;
            }
        }
    }
}
