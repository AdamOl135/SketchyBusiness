using Scrubble.Game;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The ship map: <see cref="ShipBuilder"/> generates the ship prefab from the "Colonial Ship" pack
    /// and registers it in the map catalog after the hangar. The pack is kept out of Git, so on a machine without it the
    /// ship is skipped (and taken out of the catalog) and everything else still builds.
    /// Once <c>Ship.prefab</c> exists it is the source of truth: Build Scenes leaves it alone, so edits made by hand in Unity
    /// survive. <c>Tools > Scrubble > Regenerate Ship Map</c> rebuilds it from the code (and discards hand edits).
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string ShipPrefabPath = MapFolder + "/Ship.prefab";
        private const string ShipDefinitionPath = MapFolder + "/Map_Ship.asset";

        [MenuItem("Tools/Scrubble/Regenerate Ship Map (discards hand edits)")]
        private static void RegenerateShipMap()
        {
            if (!EditorUtility.DisplayDialog("Regenerate the ship map?",
                    "This rebuilds Maps/Ship.prefab from the generator code and throws away any changes made to it by hand in Unity.", "Regenerate", "Cancel"))
                return;

            BuildShipMap(regenerate: true);
            AssetDatabase.SaveAssets();
            Debug.Log("[Scrubble] Regenerated Maps/Ship.prefab from ShipBuilder.");
        }

        [MenuItem("Tools/Scrubble/Fix Ship Colliders (keeps hand edits)")]
        private static void FixShipColliders() => ShipHull.FixPrefab(ShipPrefabPath);

        private static void BuildShipMap(bool regenerate = false)
        {
            EnsureAssetFolder(MapFolder);
            var catalog = LoadOrCreate<MapCatalog>(MapCatalogPath);
            var catalogObject = new SerializedObject(catalog);
            SerializedProperty maps = catalogObject.FindProperty("maps");
            var definition = AssetDatabase.LoadAssetAtPath<MapDefinition>(ShipDefinitionPath);

            if (!ShipKit.IsInstalled)
            {
                Debug.LogWarning("[Scrubble] The Colonial Ship pack is not imported (Assets/Nokobot/ColonialShip): skipping the ship map.");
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
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShipPrefabPath);
            if (prefab == null || regenerate)
            {
                GameObject root = new ShipBuilder("Ship").Build();
                prefab = PrefabUtility.SaveAsPrefabAsset(root, ShipPrefabPath);
                Object.DestroyImmediate(root);
            }
            else
            {
                ShipKit.Prepare(); // Still make sure the pack's materials are converted after a re-import.
            }

            definition = LoadOrCreate<MapDefinition>(ShipDefinitionPath);
            var definitionObject = new SerializedObject(definition);
            definitionObject.FindProperty("displayName").stringValue = "Colonial Ship";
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
