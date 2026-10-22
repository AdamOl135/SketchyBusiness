using Scrubble.Game;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The second map: <see cref="HangarBuilder"/> generates the sci-fi hangar prefab from the "Sci-Fi Construction Kit Modular" pack
    /// and registers it in the map catalog right after the theater. The pack is kept out of Git, so on a machine without it the
    /// hangar is skipped (and taken out of the catalog) and everything else still builds.
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string HangarPrefabPath = MapFolder + "/Hangar.prefab";
        private const string HangarDefinitionPath = MapFolder + "/Map_Hangar.asset";

        private static void BuildHangarMap()
        {
            EnsureAssetFolder(MapFolder);
            var catalog = LoadOrCreate<MapCatalog>(MapCatalogPath);
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty maps = catalogObject.FindProperty("maps");
            var definition = AssetDatabase.LoadAssetAtPath<MapDefinition>(HangarDefinitionPath);

            if (!SciFiKit.IsInstalled)
            {
                Debug.LogWarning("[Scrubble] The Sci-Fi Construction Kit is not imported (Assets/SciFi Warehouse Kit): skipping the hangar map.");
                for (int i = maps.arraySize - 1; i >= 0 && definition != null; i--)
                {
                    if (maps.GetArrayElementAtIndex(i).objectReferenceValue == definition)
                        maps.DeleteArrayElementAtIndex(i);
                }
                catalogObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                return;
            }

            GameObject root = new HangarBuilder("Hangar").Build();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HangarPrefabPath);
            Object.DestroyImmediate(root);

            definition = LoadOrCreate<MapDefinition>(HangarDefinitionPath);
            var definitionObject = new SerializedObject(definition);
            definitionObject.FindProperty("displayName").stringValue = "Sci-Fi Hangar";
            definitionObject.FindProperty("prefab").objectReferenceValue = prefab;
            definitionObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            // Second in the catalog (the theater stays first).
            bool listed = false;
            for (int i = 0; i < maps.arraySize; i++)
                listed |= maps.GetArrayElementAtIndex(i).objectReferenceValue == definition;
            if (!listed)
            {
                maps.arraySize = Mathf.Max(maps.arraySize, 1) + 1;
                maps.GetArrayElementAtIndex(maps.arraySize - 1).objectReferenceValue = definition;
            }
            catalogObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }
    }
}
