using System;
using System.Collections.Generic;
using System.Reflection;
using Scrubble.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Scrubble.EditorTools
{
    /// <summary>The warm three-colour ambient light that keeps shadows from going black.</summary>
    [Serializable]
    public sealed class WarmAmbient
    {
        public Color sky = new(0.66f, 0.55f, 0.52f);
        public Color equator = new(0.52f, 0.40f, 0.36f);
        public Color ground = new(0.32f, 0.23f, 0.20f);

        /// <summary>
        /// Sets the open scene's ambient light to this gradient and writes it into the maps' own ambient colours, which is what the game
        /// applies when it loads a map. Returns the maps that have a skybox: the game lights those from the sky, so their gradient is not used in play.
        /// </summary>
        public List<MapRoot> Apply(IEnumerable<GameObject> roots)
        {
            // Not every Unity version lets the scene's lighting settings be recorded for undo; if not, the change is simply not undoable.
            Object settings = typeof(RenderSettings).GetMethod("GetRenderSettings", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?.Invoke(null, null) as Object;
            if (settings != null)
                Undo.RecordObject(settings, "Warm Ambient Light");

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;

            var skyLit = new List<MapRoot>();
            foreach (GameObject root in roots)
            {
                foreach (MapRoot map in root.GetComponentsInChildren<MapRoot>(true))
                {
                    var serialized = new SerializedObject(map);
                    serialized.FindProperty("ambientSky").colorValue = sky;
                    serialized.FindProperty("ambientEquator").colorValue = equator;
                    serialized.FindProperty("ambientGround").colorValue = ground;
                    serialized.ApplyModifiedProperties();

                    if (serialized.FindProperty("skybox").objectReferenceValue != null)
                        skyLit.Add(map);
                }
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
                EditorSceneManager.MarkSceneDirty(scene);
            return skyLit;
        }
    }
}
