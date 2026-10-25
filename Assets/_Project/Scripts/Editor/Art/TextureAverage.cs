using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>Finds the average colour of a texture, whether or not it is readable or compressed, by letting the GPU shrink it.</summary>
    public static class TextureAverage
    {
        private const int Size = 128;

        /// <summary>
        /// The average colour of a 2D texture, ignoring alpha, as a colour picker shows it (what a material's colour property holds).
        /// False if the texture is not a plain 2D texture.
        /// </summary>
        public static bool TryAverage(Texture texture, out Color average)
        {
            average = Color.white;
            if (texture == null || texture.dimension != TextureDimension.Tex2D)
                return false;

            RenderTexture previous = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            var pixels = new Texture2D(Size, Size, TextureFormat.RGBAFloat, false, true);
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0f, 0f, Size, Size), 0, 0);

                Color sum = Color.black;
                foreach (Color pixel in pixels.GetPixels())
                    sum += pixel;
                sum /= Size * Size;

                // The GPU sampled the texture in linear space (decoding sRGB); show it the way the colour picker does.
                average = QualitySettings.activeColorSpace == ColorSpace.Linear ? sum.gamma : sum;
                average.a = 1f;
                return true;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(pixels);
            }
        }
    }
}
