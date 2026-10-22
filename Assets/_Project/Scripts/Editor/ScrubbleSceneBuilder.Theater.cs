using Scrubble.Game;
using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The theater is a map: <see cref="TheaterBuilder"/> generates its prefab, and a MapDefinition plus the MapCatalog make it
    /// selectable. The Game scene only holds a MapLoader, which instantiates the chosen map at runtime.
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

        /// <summary>Generates the theater prefab and registers it in the map catalog.</summary>
        private static TheaterRefs BuildTheaterMap()
        {
            EnsureAssetFolder(MapFolder);

            GameObject root = new TheaterBuilder("Theater").Build();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TheaterPrefabPath);
            Object.DestroyImmediate(root);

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
