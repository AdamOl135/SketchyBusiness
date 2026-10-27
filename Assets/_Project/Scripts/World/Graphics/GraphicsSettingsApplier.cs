using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Scrubble.World
{
    /// <summary>
    /// Puts the Graphics page's quality options into effect: shadow quality, render scale and MSAA on the active render pipeline asset,
    /// FXAA on the game's cameras, and brightness through a global colour-grading volume of its own (so it keeps working whatever the
    /// game's own post-processing volume does). Lives on the persistent session root and follows every settings change.
    /// In the editor the project's pipeline asset is put back as it was when the game stops, so playing never rewrites it.
    /// </summary>
    public sealed class GraphicsSettingsApplier : MonoBehaviour
    {
        private readonly struct Original
        {
            public readonly int ShadowResolution;
            public readonly float ShadowDistance;
            public readonly int ShadowCascades;
            public readonly int Msaa;
            public readonly float RenderScale;

            public Original(UniversalRenderPipelineAsset asset)
            {
                ShadowResolution = asset.mainLightShadowmapResolution;
                ShadowDistance = asset.shadowDistance;
                ShadowCascades = asset.shadowCascadeCount;
                Msaa = asset.msaaSampleCount;
                RenderScale = asset.renderScale;
            }

            public void RestoreTo(UniversalRenderPipelineAsset asset)
            {
                asset.mainLightShadowmapResolution = ShadowResolution;
                asset.shadowDistance = ShadowDistance;
                asset.shadowCascadeCount = ShadowCascades;
                asset.msaaSampleCount = Msaa;
                asset.renderScale = RenderScale;
            }
        }

        private readonly Dictionary<UniversalRenderPipelineAsset, Original> originals = new();
        private UniversalRenderPipelineAsset current;
        private VolumeProfile brightnessProfile;
        private LiftGammaGain brightnessGamma;
        private Volume brightnessVolume;

        private void OnEnable()
        {
            PlayerSettingsStore.Changed += Apply;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            Apply();
        }

        private void OnDisable()
        {
            PlayerSettingsStore.Changed -= Apply;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            RestoreEditorAssets();
            if (brightnessProfile != null)
                Destroy(brightnessProfile);
        }

        private void OnApplicationQuit() => RestoreEditorAssets();

        // The quality level (and with it the pipeline asset) can change on its own, e.g. from the launch flags or old settings.
        private void Update()
        {
            if (GraphicsSettings.currentRenderPipeline != current)
                Apply();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => ApplyToCameras(PlayerSettingsStore.Current);

        private void Apply()
        {
            PlayerSettings settings = PlayerSettingsStore.Current;
            ApplyToPipeline(settings);
            ApplyToCameras(settings);
            ApplyBrightness(settings.Brightness);
        }

        private void ApplyToPipeline(PlayerSettings settings)
        {
            current = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (current == null)
                return;

            if (!originals.ContainsKey(current))
                originals[current] = new Original(current);

            ShadowProfile shadows = GraphicsPresets.ShadowProfileFor(settings.ShadowQuality);
            current.mainLightShadowmapResolution = shadows.Resolution;
            current.shadowDistance = shadows.Distance;
            current.shadowCascadeCount = shadows.Cascades;
            current.msaaSampleCount = GraphicsPresets.MsaaSamples(settings.AntiAliasing);
            current.renderScale = settings.RenderScale;
        }

        // FXAA is a camera setting; MSAA comes from the pipeline asset above.
        private static void ApplyToCameras(PlayerSettings settings)
        {
            AntialiasingMode mode = GraphicsPresets.UsesFxaa(settings.AntiAliasing) ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
            foreach (Camera camera in Camera.allCameras)
            {
                // The Customize preview and other cameras that draw into a texture keep their own look.
                if (camera.targetTexture != null || !camera.TryGetComponent(out UniversalAdditionalCameraData data))
                    continue;
                data.antialiasing = mode;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
        }

        private void ApplyBrightness(float brightness)
        {
            if (brightnessVolume == null)
                CreateBrightnessVolume();

            float gamma = GraphicsPresets.BrightnessToGamma(brightness);
            brightnessGamma.gamma.value = new Vector4(1f, 1f, 1f, gamma);
            // At the default there is nothing to blend: no cost.
            brightnessVolume.weight = Mathf.Approximately(gamma, 0f) ? 0f : 1f;
        }

        private void CreateBrightnessVolume()
        {
            brightnessProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            brightnessGamma = brightnessProfile.Add<LiftGammaGain>(true);
            brightnessGamma.gamma.overrideState = true;

            var volumeObject = new GameObject("Brightness Volume");
            volumeObject.transform.SetParent(transform, false);
            brightnessVolume = volumeObject.AddComponent<Volume>();
            brightnessVolume.isGlobal = true;
            brightnessVolume.priority = 100f;
            brightnessVolume.sharedProfile = brightnessProfile;
        }

        private void RestoreEditorAssets()
        {
            if (!Application.isEditor)
                return;

            foreach (KeyValuePair<UniversalRenderPipelineAsset, Original> entry in originals)
            {
                if (entry.Key != null)
                    entry.Value.RestoreTo(entry.Key);
            }
            originals.Clear();
        }
    }
}
