using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>Tunables for the canvas, brushes, stroke capture and stroke sync limits.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Drawing Config", fileName = "DrawingConfig")]
    public sealed class DrawingConfig : ScriptableObject
    {
        [Header("Canvas")]
        [Tooltip("Render texture resolution. Strokes are resolution-independent, so this can change without breaking sync.")]
        [SerializeField] private Vector2Int canvasSize = new(1600, 1200);
        [Header("Paint bucket")]
        [Tooltip("How far (per colour channel, 0-255) a pixel may differ from the clicked one and still be filled.")]
        [SerializeField] private int fillTolerance = 40;
        [Tooltip("The fill grows this many pixels under the surrounding strokes, so anti-aliased edges leave no halo.")]
        [SerializeField] private int fillGrowPixels = 2;
        [SerializeField] private Color backgroundColor = Color.white;

        [Header("Brushes")]
        [Tooltip("Brush diameters in canvas pixels, smallest first. Sent over the network as an index.")]
        [SerializeField] private float[] brushDiameters = { 4f, 8f, 16f, 28f, 48f };
        [SerializeField] private int defaultSizeIndex = 1;
        [Tooltip("Palette index selected at start (12 = black in the default palette).")]
        [SerializeField] private int defaultColorIndex = 12;
        [Tooltip("Distance between brush stamps as a fraction of the brush diameter. Lower = smoother, more draw calls.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float stampSpacing = 0.2f;
        [Tooltip("Anti-aliased edge width in canvas pixels.")]
        [SerializeField] private float edgeSoftnessPixels = 1.25f;

        [Header("Smoothing")]
        [Tooltip("Catmull-Rom smoothing between captured points. Adds one point of latency to the line end.")]
        [SerializeField] private bool smoothing = true;
        [Tooltip("Curve subdivision length in canvas pixels.")]
        [SerializeField] private float smoothingStepPixels = 3f;

        [Header("Capture and batching")]
        [Tooltip("Pointer moves shorter than this (canvas pixels) are not recorded.")]
        [SerializeField] private float minPointDistancePixels = 2f;
        [Tooltip("How often the drawer sends a batch of points to the host.")]
        [SerializeField] private float batchIntervalSeconds = 0.05f;
        [Tooltip("A batch is sent early once it holds this many points.")]
        [Range(8, 256)]
        [SerializeField] private int maxPointsPerBatch = 64;

        [Header("Sync limits")]
        [Tooltip("Host refuses further strokes once the canvas holds this many points (until cleared). Abuse guard.")]
        [SerializeField] private int maxHistoryPoints = 250000;
        [Tooltip("Approximate payload size of each late-join history message.")]
        [SerializeField] private int historyChunkBytes = 16384;

        public Vector2Int CanvasSize => canvasSize;
        public int FillTolerance => fillTolerance;
        public int FillGrowPixels => fillGrowPixels;
        public Color BackgroundColor => backgroundColor;
        public int BrushSizeCount => brushDiameters.Length;
        public int DefaultSizeIndex => Mathf.Clamp(defaultSizeIndex, 0, brushDiameters.Length - 1);
        public int DefaultColorIndex => defaultColorIndex;
        public float StampSpacing => stampSpacing;
        public float EdgeSoftnessPixels => edgeSoftnessPixels;
        public bool Smoothing => smoothing;
        public float SmoothingStepPixels => smoothingStepPixels;
        public float MinPointDistancePixels => minPointDistancePixels;
        public float BatchIntervalSeconds => batchIntervalSeconds;
        public int MaxPointsPerBatch => maxPointsPerBatch;
        public int MaxHistoryPoints => maxHistoryPoints;
        public int HistoryChunkBytes => historyChunkBytes;

        public float GetBrushDiameter(int sizeIndex) =>
            brushDiameters[Mathf.Clamp(sizeIndex, 0, brushDiameters.Length - 1)];
    }
}
