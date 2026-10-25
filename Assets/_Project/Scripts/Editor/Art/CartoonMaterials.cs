using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Turns a gritty, textured URP material into a flat, matte, solid-colour one: the main texture is averaged into the base colour,
    /// and the normal, occlusion and metallic maps are dropped. Works on clones in a folder of their own, so a pack's materials stay as they were.
    /// </summary>
    public static class CartoonMaterials
    {
        public const string DefaultFolder = "Assets/_Project/Stylized_Materials";

        private static readonly string[] SupportedShaders = { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit" };

        // Texture slots that only add grit; the material keeps its solid colour without them.
        private static readonly string[] GritMaps =
        {
            "_BumpMap", "_OcclusionMap", "_ParallaxMap", "_MetallicGlossMap", "_SpecGlossMap", "_DetailMask", "_DetailAlbedoMap", "_DetailNormalMap"
        };

        private static readonly string[] GritKeywords =
        {
            "_NORMALMAP", "_OCCLUSIONMAP", "_PARALLAXMAP", "_METALLICSPECGLOSSMAP", "_SPECGLOSSMAP", "_DETAIL_MULX2", "_DETAIL_SCALED",
            "_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A"
        };

        /// <summary>True for the materials this can restyle (URP Lit and Simple Lit). Water, toon, UI, particle and sky materials are left alone.</summary>
        public static bool CanStylize(Material material) =>
            material != null && material.shader != null && Array.IndexOf(SupportedShaders, material.shader.name) >= 0;

        /// <summary>True for a material that already lives in <paramref name="folder"/>, i.e. a clone made earlier.</summary>
        public static bool IsClone(Material material, string folder)
        {
            string path = AssetDatabase.GetAssetPath(material);
            return !string.IsNullOrEmpty(path) && path.StartsWith(folder + "/", StringComparison.Ordinal);
        }

        /// <summary>
        /// Copies <paramref name="source"/> into <paramref name="folder"/> and restyles the copy. Asking again for the same source
        /// refreshes the same clone instead of making another.
        /// </summary>
        public static Material CloneAndStylize(Material source, string folder, CartoonLook look)
        {
            EnsureFolder(folder);
            string path = ClonePath(source, folder);

            var clone = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (clone == null)
            {
                clone = new Material(source);
                AssetDatabase.CreateAsset(clone, path);
            }
            else
            {
                EditorUtility.CopySerialized(source, clone);
            }

            clone.name = Path.GetFileNameWithoutExtension(path);
            Stylize(clone, look);
            EditorUtility.SetDirty(clone);
            return clone;
        }

        /// <summary>Restyles the material itself. Cutout and transparent materials keep their base texture, which gives them their shape.</summary>
        public static void Stylize(Material material, CartoonLook look)
        {
            Texture main = MainTexture(material);
            Color tint = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;

            if (main == null)
            {
                SetColor(material, look.Stylize(tint));
            }
            else if (!KeepsShapeInTexture(material) && TextureAverage.TryAverage(main, out Color average))
            {
                // The shader multiplies tint and texture in linear space; so does this.
                Color flat = (tint.linear * average.linear).gamma;
                flat.a = tint.a;
                SetColor(material, look.Stylize(flat));
                SetBaseTexture(material, null);
            }
            else
            {
                SetColor(material, look.Stylize(tint));
            }

            foreach (string map in GritMaps)
            {
                if (material.HasProperty(map))
                    material.SetTexture(map, null);
            }
            foreach (string keyword in GritKeywords)
                material.DisableKeyword(keyword);

            if (material.HasProperty("_SmoothnessTextureChannel"))
                material.SetFloat("_SmoothnessTextureChannel", 0f);
            if (material.HasProperty("_Metallic"))
                material.SetFloat("_Metallic", look.metallic);
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", look.smoothness);
        }

        private static bool KeepsShapeInTexture(Material material) =>
            (material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > 0.5f)
            || (material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f);

        private static Texture MainTexture(Material material)
        {
            if (material.HasProperty("_BaseMap"))
                return material.GetTexture("_BaseMap");
            return material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
        }

        private static void SetColor(Material material, Color color)
        {
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
        }

        private static void SetBaseTexture(Material material, Texture texture)
        {
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex"))
                material.SetTexture("_MainTex", texture);
        }

        /// <summary>Where the clone of a material lives: its name plus the start of its asset id, so equal names from different packs don't clash.</summary>
        private static string ClonePath(Material source, string folder)
        {
            string id = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(source, out string guid, out long _)
                ? guid.Substring(0, 6)
                : "local"; // A material that is not an asset (made in the scene): the name has to do.

            string name = source.name;
            foreach (char bad in Path.GetInvalidFileNameChars())
                name = name.Replace(bad, '_');
            return $"{folder}/{name}_{id}.mat";
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
