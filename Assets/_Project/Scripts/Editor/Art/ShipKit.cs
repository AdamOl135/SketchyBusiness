using System.IO;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Gets the "Colonial Ship" asset pack (Nokobot) ready for the ship map: its Built-in materials become URP Lit. The pack stays
    /// out of Git like the sci-fi kit, so the ship map only builds on machines that have imported it.
    /// </summary>
    internal static class ShipKit
    {
        public const string Root = "Assets/Nokobot/ColonialShip";
        public const string ShipPrefabPath = Root + "/02_Prefabs/Colonial Ship.prefab";
        private const string MaterialFolder = Root + "/04_Materials";

        // Wood and cloth: the pack's glossiness values (0.6-0.9) look wet and plastic without a reflecting sky.
        private const float Smoothness = 0.28f;

        public static bool IsInstalled => AssetDatabase.LoadAssetAtPath<GameObject>(ShipPrefabPath) != null;

        [MenuItem("Tools/Scrubble/Prepare Colonial Ship")]
        public static void Prepare()
        {
            if (!IsInstalled)
                throw new FileNotFoundException("Import the 'Colonial Ship' pack (Assets/Nokobot/ColonialShip) to build the ship map.");

            KitMaterials.ConvertToUrp(MaterialFolder, 1f, Smoothness, 1f);
            AssetDatabase.SaveAssets();
        }
    }
}
