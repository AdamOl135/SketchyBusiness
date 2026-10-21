using System;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>The local drawer's current tool, color and brush size. UI and hotkeys write; input reads.</summary>
    public sealed class DrawingToolState : MonoBehaviour
    {
        [SerializeField] private DrawingConfig config;
        [SerializeField] private ColorPalette palette;

        public DrawTool Tool { get; private set; } = DrawTool.Pen;
        public int ColorIndex { get; private set; }
        public int SizeIndex { get; private set; }

        public BrushStyle CurrentStyle => new(Tool, (byte)ColorIndex, (byte)SizeIndex);

        public event Action Changed;

        private void Awake()
        {
            ColorIndex = Mathf.Clamp(config.DefaultColorIndex, 0, palette.Count - 1);
            SizeIndex = config.DefaultSizeIndex;
        }

        /// <summary>Picks a color and switches back to the pen.</summary>
        public void SetColor(int colorIndex)
        {
            ColorIndex = Mathf.Clamp(colorIndex, 0, palette.Count - 1);
            Tool = DrawTool.Pen;
            Changed?.Invoke();
        }

        public void SetTool(DrawTool tool)
        {
            Tool = tool;
            Changed?.Invoke();
        }

        public void ToggleEraser() => SetTool(Tool == DrawTool.Eraser ? DrawTool.Pen : DrawTool.Eraser);

        public void SetSize(int sizeIndex)
        {
            SizeIndex = Mathf.Clamp(sizeIndex, 0, config.BrushSizeCount - 1);
            Changed?.Invoke();
        }

        public void StepSize(int delta) => SetSize(SizeIndex + delta);
    }
}
