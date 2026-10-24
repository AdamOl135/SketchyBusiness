using System.IO;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Gets the "Sci-Fi Construction Kit Modular" asset pack ready for the hangar map: its Built-in Standard materials become
    /// URP Lit (with the metallic look toned down, since the pack ships no reflection probes) and its 4K textures are capped.
    /// Safe to run again; it only touches what is still unconverted, so re-importing the pack and building again just works.
    /// The pack stays out of Git (see README), so the hangar map only builds on machines that have imported it.
    /// </summary>
    internal static class SciFiKit
    {
        public const string Root = "Assets/SciFi Warehouse Kit";
        private const string MaterialFolder = Root + "/Art/Materials";
        private const string TextureFolder = Root + "/Art/Textures";

        // The pack authors metallic 0.8 on everything and expects a skybox to reflect; without one that renders near-black.
        private const float MetallicScale = 0.3f;
        private const float Smoothness = 0.42f;
        private const float EmissionBoost = 0.7f;

        // Props are small on screen, so a quarter of the pack's 2K size is plenty (and keeps video memory low).
        private static readonly string[] SmallTexturePrefixes =
        {
            "barrel", "cart", "crate", "extinguisher", "garbage", "pallet", "security", "wall_light", "light_bulb", "fan"
        };

        public static bool IsInstalled => AssetDatabase.IsValidFolder(Root + "/Prefabs");

        [MenuItem("Tools/Scrubble/Prepare Sci-Fi Kit")]
        public static void Prepare()
        {
            if (!IsInstalled)
                throw new FileNotFoundException("Import the 'Sci-Fi Construction Kit Modular' package (Assets/SciFi Warehouse Kit) to build the hangar map.");

            SetTextureSizes();
            ConvertMaterials();
            AssetDatabase.SaveAssets();
        }

        public static GameObject Load(string relativePath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Prefabs/{relativePath}.prefab");
            if (prefab == null)
                throw new FileNotFoundException($"Sci-fi kit prefab not found: {relativePath}");
            return prefab;
        }

        private static void SetTextureSizes()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { TextureFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                    continue;

                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                int size = System.Array.Exists(SmallTexturePrefixes, prefix => file.StartsWith(prefix)) ? 1024 : 2048;
                if (importer.maxTextureSize == size && importer.textureCompression == TextureImporterCompression.Compressed)
                    continue;

                importer.maxTextureSize = size;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }

        private static void ConvertMaterials() => KitMaterials.ConvertToUrp(MaterialFolder, MetallicScale, Smoothness, EmissionBoost);
    }
}
