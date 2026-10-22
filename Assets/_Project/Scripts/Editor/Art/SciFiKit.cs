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

        private static void ConvertMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { MaterialFolder }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material == null)
                    continue;

                // Already converted: just keep the glow at the strength set above (so tuning it takes effect without reimporting the pack).
                if (material.shader == lit)
                {
                    Color glow = material.GetColor("_EmissionColor");
                    if (material.IsKeywordEnabled("_EMISSION") && glow.maxColorComponent > 0.001f && !Mathf.Approximately(glow.maxColorComponent, EmissionBoost))
                    {
                        material.SetColor("_EmissionColor", glow * (EmissionBoost / glow.maxColorComponent));
                        EditorUtility.SetDirty(material);
                    }
                    continue;
                }

                if (material.shader.name != "Standard")
                    continue;

                // Read everything from the Standard material before the shader swap hides its properties.
                Color color = material.GetColor("_Color");
                Texture main = material.GetTexture("_MainTex");
                Vector2 tiling = material.GetTextureScale("_MainTex");
                Vector2 offset = material.GetTextureOffset("_MainTex");
                Texture normal = material.GetTexture("_BumpMap");
                float bump = material.GetFloat("_BumpScale");
                float metallic = material.GetFloat("_Metallic");
                Texture emissionMap = material.GetTexture("_EmissionMap");
                Color emission = material.GetColor("_EmissionColor");
                bool emissive = material.IsKeywordEnabled("_EMISSION") && emission.maxColorComponent > 0.001f;
                int mode = Mathf.RoundToInt(material.GetFloat("_Mode"));
                float cutoff = material.GetFloat("_Cutoff");

                material.shader = lit;
                material.SetColor("_BaseColor", color);
                material.SetTexture("_BaseMap", main);
                material.SetTextureScale("_BaseMap", tiling);
                material.SetTextureOffset("_BaseMap", offset);
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", bump);
                if (normal != null)
                    material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_Metallic", metallic * MetallicScale);
                material.SetFloat("_Smoothness", Smoothness);

                if (emissive)
                {
                    material.SetTexture("_EmissionMap", emissionMap);
                    material.SetColor("_EmissionColor", emission * EmissionBoost);
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }

                if (mode == 1) // Cutout.
                {
                    material.SetFloat("_AlphaClip", 1f);
                    material.SetFloat("_Cutoff", cutoff);
                    material.EnableKeyword("_ALPHATEST_ON");
                    material.renderQueue = 2450;
                    material.SetOverrideTag("RenderType", "TransparentCutout");
                }
                else if (mode >= 2) // Fade / transparent: alpha blended, no depth write.
                {
                    material.SetFloat("_Surface", 1f);
                    material.SetFloat("_Blend", 0f);
                    material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    material.SetFloat("_ZWrite", 0f);
                    material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    material.renderQueue = 3000;
                    material.SetOverrideTag("RenderType", "Transparent");
                    material.SetShaderPassEnabled("ShadowCaster", false);
                }

                EditorUtility.SetDirty(material);
            }
        }
    }
}
