using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// The fixed set of drawing colors. Strokes reference colors by index, which keeps packets small
    /// and lets the art pass restyle the palette without touching the protocol.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrubble/Color Palette", fileName = "ColorPalette")]
    public sealed class ColorPalette : ScriptableObject
    {
        [Tooltip("Max 256 entries (sent as a byte). Changing order changes the meaning of indices.")]
        [SerializeField] private Color32[] colors =
        {
            // Light row
            new(255, 255, 255, 255), new(193, 193, 193, 255), new(239, 19, 11, 255), new(255, 113, 0, 255),
            new(255, 228, 0, 255), new(0, 204, 0, 255), new(0, 255, 145, 255), new(0, 178, 255, 255),
            new(35, 31, 211, 255), new(163, 0, 186, 255), new(223, 105, 167, 255), new(255, 172, 142, 255),
            // Dark row
            new(0, 0, 0, 255), new(80, 80, 80, 255), new(116, 11, 7, 255), new(194, 56, 0, 255),
            new(232, 162, 0, 255), new(0, 70, 25, 255), new(0, 120, 93, 255), new(0, 86, 158, 255),
            new(14, 8, 101, 255), new(85, 0, 105, 255), new(135, 53, 84, 255), new(160, 82, 45, 255)
        };

        public int Count => colors.Length;

        public bool IsValidIndex(int index) => index >= 0 && index < colors.Length;

        public Color GetColor(int index) => colors[Mathf.Clamp(index, 0, colors.Length - 1)];
    }
}
