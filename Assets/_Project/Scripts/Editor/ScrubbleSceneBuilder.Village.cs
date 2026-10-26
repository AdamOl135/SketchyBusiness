using Scrubble.Game;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The village map: <see cref="VillageBuilder"/> generates the prefab from the "RPG Poly Pack - Lite" and registers it in the map
    /// catalog after the ship. The pack is kept out of Git, so on a machine without it the village is skipped (and taken out of the
    /// catalog) and everything else still builds.
    /// Once <c>Village.prefab</c> exists it is the source of truth: Build Scenes leaves it alone, so edits made by hand in Unity
    /// survive. <c>Tools > Scrubble > Regenerate Village Map</c> rebuilds it from the code (and discards hand edits).
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string VillagePrefabPath = MapFolder + "/Village.prefab";
        private const string VillageDefinitionPath = MapFolder + "/Map_Village.asset";

        [MenuItem("Tools/Scrubble/Regenerate Village Map (discards hand edits)")]
        private static void RegenerateVillageMap()
        {
            if (!EditorUtility.DisplayDialog("Regenerate the village map?",
                    "This rebuilds Maps/Village.prefab from the generator code and throws away any changes made to it by hand in Unity.", "Regenerate", "Cancel"))
                return;

            BuildVillageMap(regenerate: true);
            AssetDatabase.SaveAssets();
            Debug.Log("[Scrubble] Regenerated Maps/Village.prefab from VillageBuilder.");
        }

        private static void BuildVillageMap(bool regenerate = false)
        {
            EnsureAssetFolder(MapFolder);
            var catalog = LoadOrCreate<MapCatalog>(MapCatalogPath);
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty maps = catalogObject.FindProperty("maps");
            var definition = AssetDatabase.LoadAssetAtPath<MapDefinition>(VillageDefinitionPath);

            if (!RpgKit.IsInstalled)
            {
                Debug.LogWarning("[Scrubble] The RPG Poly Pack is not imported (Assets/RPGPP_LT): skipping the village map.");
                for (int i = maps.arraySize - 1; i >= 0 && definition != null; i--)
                {
                    if (maps.GetArrayElementAtIndex(i).objectReferenceValue == definition)
                        maps.DeleteArrayElementAtIndex(i);
                }
                catalogObject.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                return;
            }

            // Keep the existing prefab (and any hand edits in it); only a missing one, or an explicit regenerate, builds it.
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VillagePrefabPath);
            if (prefab == null || regenerate)
            {
                GameObject root = new VillageBuilder("Village").Build();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, VillagePrefabPath);
                Object.DestroyImmediate(root);
            }
            else
            {
                RpgKit.Prepare(); // Still make sure the pack's materials are converted after a re-import.
            }

            definition = LoadOrCreate<MapDefinition>(VillageDefinitionPath);
            var definitionObject = new SerializedObject(definition);
            definitionObject.FindProperty("displayName").stringValue = "Village Green";
            definitionObject.FindProperty("prefab").objectReferenceValue = prefab;
            definitionObject.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);

            // Last in the catalog (after theater, hangar and ship).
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
