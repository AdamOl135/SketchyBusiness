using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Converts an asset pack's Built-in render pipeline materials (Standard, Standard (Specular setup), Autodesk Interactive...) to URP Lit,
    /// keeping their textures, colour, transparency and glow. Safe to run again: materials that are already URP Lit are left alone
    /// (except that their glow is re-tuned to the strength given here).
    /// </summary>
    internal static class KitMaterials
    {
        private static readonly string[] BuiltInShaders =
        {
            "Standard", "Standard (Specular setup)", "Standard (Roughness setup)", "Autodesk Interactive"
        };

        /// <param name="folder">Where the pack keeps its materials.</param>
        /// <param name="metallicScale">Multiplies the pack's metallic value (packs made for a reflecting skybox come out near-black without one).</param>
        /// <param name="smoothness">A fixed smoothness for every material, or null to keep each material's own.</param>
        /// <param name="emissionBoost">Brightest emission channel of glowing materials.</param>
        public static void ConvertToUrp(string folder, float metallicScale, float? smoothness, float emissionBoost)
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material == null)
                    continue;

                if (material.shader == lit)
                {
                    RetuneGlow(material, emissionBoost);
                    continue;
                }

                if (System.Array.IndexOf(BuiltInShaders, material.shader.name) < 0)
                    continue;

                // Read everything before the shader swap hides the old properties.
                Color color = ColorOf(material, "_Color", Color.white);
                Texture main = TextureOf(material, "_MainTex");
                Vector2 tiling = material.HasProperty("_MainTex") ? material.GetTextureScale("_MainTex") : Vector2.one;
                Vector2 offset = material.HasProperty("_MainTex") ? material.GetTextureOffset("_MainTex") : Vector2.zero;
                Texture normal = TextureOf(material, "_BumpMap");
                float bump = FloatOf(material, "_BumpScale", 1f);
                float metallic = FloatOf(material, "_Metallic", 0f);
                float gloss = FloatOf(material, "_Glossiness", 0.5f);
                Texture emissionMap = TextureOf(material, "_EmissionMap");
                Color emission = ColorOf(material, "_EmissionColor", Color.black);
                bool emissive = material.IsKeywordEnabled("_EMISSION") && emission.maxColorComponent > 0.001f;
                int mode = Mathf.RoundToInt(FloatOf(material, "_Mode", 0f));
                float cutoff = FloatOf(material, "_Cutoff", 0.5f);

                material.shader = lit;
                material.SetColor("_BaseColor", color);
                material.SetTexture("_BaseMap", main);
                material.SetTextureScale("_BaseMap", tiling);
                material.SetTextureOffset("_BaseMap", offset);
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", bump);
                if (normal != null)
                    material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_Metallic", metallic * metallicScale);
                material.SetFloat("_Smoothness", smoothness ?? gloss);

                if (emissive)
                {
                    material.SetTexture("_EmissionMap", emissionMap);
                    material.SetColor("_EmissionColor", emission * emissionBoost);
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

        private static void RetuneGlow(Material material, float emissionBoost)
        {
            Color glow = material.GetColor("_EmissionColor");
            if (material.IsKeywordEnabled("_EMISSION") && glow.maxColorComponent > 0.001f && !Mathf.Approximately(glow.maxColorComponent, emissionBoost))
            {
                material.SetColor("_EmissionColor", glow * (emissionBoost / glow.maxColorComponent));
                EditorUtility.SetDirty(material);
            }
        }

        private static Color ColorOf(Material m, string name, Color fallback) => m.HasProperty(name) ? m.GetColor(name) : fallback;

        private static Texture TextureOf(Material m, string name) => m.HasProperty(name) ? m.GetTexture(name) : null;

        private static float FloatOf(Material m, string name, float fallback) => m.HasProperty(name) ? m.GetFloat(name) : fallback;
    }
}
