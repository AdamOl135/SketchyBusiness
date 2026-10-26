using System.IO;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Gets the "RPG Poly Pack - Lite" asset pack (RPGPP_LT) ready for the village map: its Built-in materials become URP Lit and its
    /// sky texture gets a URP Unlit material of its own (the pack's sky uses a Built-in Unlit shader). The pack stays out of Git like
    /// the other Asset Store packs, so the village map only builds on machines that have imported it.
    /// </summary>
    internal static class RpgKit
    {
        public const string Root = "Assets/RPGPP_LT";
        private const string MaterialFolder = Root + "/Materials";
        private const string SkyTexturePath = Root + "/Textures/rpgpp_lt_sky_a.tga";

        // The pack is hand-painted low poly: matte, no metal.
        private const float Smoothness = 0.08f;

        public static bool IsInstalled => AssetDatabase.IsValidFolder(Root + "/Prefabs");

        [MenuItem("Tools/Scrubble/Prepare RPG Poly Pack")]
        public static void Prepare()
        {
            if (!IsInstalled)
                throw new FileNotFoundException("Import the 'RPG Poly Pack - Lite' package (Assets/RPGPP_LT) to build the village map.");

            KitMaterials.ConvertToUrp(MaterialFolder, 0f, Smoothness, 1f);
            AssetDatabase.SaveAssets();
        }

        /// <summary>A prefab of the pack by its file name without extension, e.g. <c>rpgpp_lt_fence_wood_01a</c>.</summary>
        public static GameObject Load(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Prefab", new[] { Root + "/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name)
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
            }
            throw new FileNotFoundException($"RPG Poly Pack prefab not found: {name}");
        }

        public static Texture2D SkyTexture => AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexturePath);
    }
}
