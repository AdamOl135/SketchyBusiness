using Scrubble.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Scrubble.EditorTools
{
    public static partial class ScrubbleSceneBuilder
    {
        private const string PostProcessProfilePath = ConfigFolder + "/GamePostProcess.asset";

        /// <summary>
        /// A global volume with the game's look: gentle bloom for the lights, neutral tonemapping, a touch of contrast and saturation
        /// for the cartoon colours, and a soft vignette. Recreated on every build so tuning it here is all it takes.
        /// </summary>
        private static void CreatePostProcessing()
        {
            AssetDatabase.DeleteAsset(PostProcessProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, PostProcessProfilePath);

            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.7f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));

            var tonemapping = profile.Add<Tonemapping>();
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var adjustments = profile.Add<ColorAdjustments>();
            adjustments.postExposure.Override(0.1f);
            adjustments.contrast.Override(12f);
            adjustments.saturation.Override(14f);

            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);

            var warmth = profile.Add<WhiteBalance>();
            warmth.temperature.Override(6f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            AddPostProcessingVolume();
        }

        /// <summary>A global volume using the profile that <see cref="CreatePostProcessing"/> made (the menu's theater background looks like the game).</summary>
        private static void AddPostProcessingVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProcessProfilePath);
            if (profile == null)
                return;

            var volumeObject = new GameObject("Post Processing");
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
            volumeObject.AddComponent<PostProcessQuality>();
        }
    }
}
