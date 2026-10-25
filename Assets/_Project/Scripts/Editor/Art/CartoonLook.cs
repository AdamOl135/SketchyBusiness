using System;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>How far <see cref="CartoonifyMap"/> pushes a map's materials towards the flat, matte look of the theater.</summary>
    [Serializable]
    public sealed class CartoonLook
    {
        [Tooltip("Multiplies the colour's saturation (1 = unchanged).")]
        [Range(1f, 2f)] public float saturation = 1.25f;

        [Tooltip("Moves the colour's brightness this far towards white (0 = unchanged); lifts dark metal and rust out of the gloom.")]
        [Range(0f, 0.5f)] public float brightness = 0.15f;

        [Range(0f, 1f)] public float metallic = 0.15f;
        [Range(0f, 1f)] public float smoothness = 0.15f;

        /// <summary>A livelier version of a colour: more saturated and brighter, with the same hue and alpha.</summary>
        public Color Stylize(Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturationValue, out float value);
            saturationValue = Mathf.Clamp01(saturationValue * saturation);
            value = Mathf.Clamp01(Mathf.Lerp(value, 1f, brightness));
            Color result = Color.HSVToRGB(hue, saturationValue, value);
            result.a = color.a;
            return result;
        }
    }
}
