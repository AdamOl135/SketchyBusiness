using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>Tools > Cartoonify Map: flattens the open prefab's or scene's materials towards the theater look, and warms its ambient light.</summary>
    public sealed class CartoonifyMapWindow : EditorWindow
    {
        [SerializeField] private CartoonLook look = new();
        [SerializeField] private WarmAmbient ambient = new();
        [SerializeField] private string folder = CartoonMaterials.DefaultFolder;
        [SerializeField] private string result = string.Empty;

        [MenuItem("Tools/Cartoonify Map")]
        private static void Open() => GetWindow<CartoonifyMapWindow>("Cartoonify Map").Show();

        private void OnGUI()
        {
            List<GameObject> roots = CartoonifyMap.Roots(out string target);

            EditorGUILayout.HelpBox(
                $"Works on the open {target}. Materials are cloned into the folder below first; the pack's own files are never changed. " +
                "Ctrl+Z undoes the swap, but you still have to save the prefab or scene.", MessageType.Info);

            folder = EditorGUILayout.TextField("Clone folder", folder);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Materials", EditorStyles.boldLabel);
            look.saturation = EditorGUILayout.Slider("Saturation boost", look.saturation, 1f, 2f);
            look.brightness = EditorGUILayout.Slider("Brightness boost", look.brightness, 0f, 0.5f);
            look.metallic = EditorGUILayout.Slider("Metallic", look.metallic, 0f, 1f);
            look.smoothness = EditorGUILayout.Slider("Smoothness", look.smoothness, 0f, 1f);

            if (GUILayout.Button("Cartoonify materials", GUILayout.Height(28f)))
                Cartoonify(roots, target);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Ambient light", EditorStyles.boldLabel);
            ambient.sky = EditorGUILayout.ColorField("Sky", ambient.sky);
            ambient.equator = EditorGUILayout.ColorField("Equator", ambient.equator);
            ambient.ground = EditorGUILayout.ColorField("Ground", ambient.ground);

            if (GUILayout.Button("Warm up ambient light", GUILayout.Height(28f)))
                WarmUp(roots);

            if (!string.IsNullOrEmpty(result))
            {
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox(result, MessageType.None);
            }
        }

        private void Cartoonify(List<GameObject> roots, string target)
        {
            bool inPrefab = target.StartsWith("prefab");
            if (inPrefab && !EditorUtility.DisplayDialog("Cartoonify Map",
                    $"This changes the materials of the open {target} (Ctrl+Z undoes it, and nothing is saved until you save the prefab). Continue?",
                    "Cartoonify", "Cancel"))
                return;

            List<Renderer> renderers = CartoonifyMap.MeshRenderers(roots);
            CartoonifyMap.Report report = CartoonifyMap.Run(renderers, look, folder);
            result = report.ToString();
            Debug.Log($"Cartoonify Map ({target}): {result}");
        }

        private void WarmUp(List<GameObject> roots)
        {
            List<Scrubble.World.MapRoot> skyLit = ambient.Apply(roots);
            result = "Ambient light set to the warm gradient.";
            if (skyLit.Count > 0)
                result += $" {skyLit[0].name} has a skybox, which the game lights from instead, so the gradient only shows in the editor there.";
            Debug.Log($"Cartoonify Map: {result}");
        }
    }
}
