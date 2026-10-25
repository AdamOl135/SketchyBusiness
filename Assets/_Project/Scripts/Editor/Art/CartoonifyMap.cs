using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Gives the renderers of an open prefab or scene cartoon copies of their materials. The pack's own materials are never touched:
    /// each is cloned into a folder of its own first and the renderers are pointed at the clones (undoable).
    /// </summary>
    public static class CartoonifyMap
    {
        public sealed class Report
        {
            public int Renderers;
            public int Materials;
            public readonly List<string> Skipped = new();

            public override string ToString()
            {
                string text = $"Restyled {Materials} material(s) on {Renderers} renderer(s).";
                return Skipped.Count == 0 ? text : $"{text} Left alone: {string.Join(", ", Skipped)}.";
            }
        }

        /// <summary>The root objects being worked on: the open prefab if there is one, else every loaded scene. Names what they are in <paramref name="description"/>.</summary>
        public static List<GameObject> Roots(out string description)
        {
            var roots = new List<GameObject>();
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
            {
                roots.Add(stage.prefabContentsRoot);
                description = $"prefab {stage.prefabContentsRoot.name}";
                return roots;
            }

            var names = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded)
                    continue;
                roots.AddRange(scene.GetRootGameObjects());
                names.Add(scene.name);
            }
            description = $"scene {string.Join(" + ", names)}";
            return roots;
        }

        /// <summary>Every mesh renderer under the given roots (inactive objects included). Particles, lines, sprites and UI are not meshes and stay as they are.</summary>
        public static List<Renderer> MeshRenderers(IEnumerable<GameObject> roots)
        {
            var renderers = new List<Renderer>();
            foreach (GameObject root in roots)
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
                        renderers.Add(renderer);
                }
            }
            return renderers;
        }

        public static Report Run(IReadOnlyList<Renderer> renderers, CartoonLook look, string folder)
        {
            var report = new Report();
            var clones = new Dictionary<Material, Material>();
            var skipped = new HashSet<string>();
            var scenes = new HashSet<Scene>();

            Undo.SetCurrentGroupName("Cartoonify Map");
            int group = Undo.GetCurrentGroup();

            foreach (Renderer renderer in renderers)
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    Material source = materials[i];
                    if (source == null || CartoonMaterials.IsClone(source, folder))
                        continue;

                    if (!CartoonMaterials.CanStylize(source))
                    {
                        skipped.Add($"{source.name} ({source.shader.name})");
                        continue;
                    }

                    if (!clones.TryGetValue(source, out Material clone))
                    {
                        clone = CartoonMaterials.CloneAndStylize(source, folder, look);
                        clones.Add(source, clone);
                    }
                    materials[i] = clone;
                    changed = true;
                }

                if (!changed)
                    continue;

                Undo.RecordObject(renderer, "Cartoonify Map");
                renderer.sharedMaterials = materials;
                EditorUtility.SetDirty(renderer);
                if (PrefabUtility.IsPartOfPrefabInstance(renderer))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                scenes.Add(renderer.gameObject.scene);
                report.Renderers++;
            }

            foreach (Scene scene in scenes)
                EditorSceneManager.MarkSceneDirty(scene);

            Undo.CollapseUndoOperations(group);
            AssetDatabase.SaveAssets();

            report.Materials = clones.Count;
            report.Skipped.AddRange(skipped);
            report.Skipped.Sort();
            return report;
        }
    }
}
