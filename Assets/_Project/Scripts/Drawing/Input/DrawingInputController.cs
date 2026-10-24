using System;
using Scrubble.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Reads pointer input (Input System) while drawing is allowed, paints the local echo immediately,
    /// and emits <see cref="StrokeBatch"/>es for the network layer. Knows nothing about networking.
    /// With a gamepad, the <see cref="GamepadCursor"/> replaces the pointer position and RT is bound to Draw.
    /// </summary>
    public sealed class DrawingInputController : MonoBehaviour
    {
        [Tooltip("Where the canvas is shown: the 2D UI view or the 3D theater screen.")]
        [SerializeField] private CanvasPointer view;
        [SerializeField] private CanvasPainter painter;
        [SerializeField] private DrawingToolState tools;
        [SerializeField] private DrawingConfig config;

        [Header("Input actions")]
        [SerializeField] private InputActionReference pointAction;
        [SerializeField] private InputActionReference drawAction;
        [SerializeField] private InputActionReference toggleEraserAction;
        [SerializeField] private InputActionReference toggleFillAction;
        [SerializeField] private InputActionReference brushSizeUpAction;
        [SerializeField] private InputActionReference brushSizeDownAction;
        [Tooltip("Optional stick-driven cursor for gamepad drawing.")]
        [SerializeField] private GamepadCursor gamepadCursor;

        private StrokeRecorder recorder;
        private bool inputEnabled;

        /// <summary>A batch is ready to send to the host.</summary>
        public event Action<StrokeBatch> BatchReady;

        /// <summary>The local drawer cleared the canvas.</summary>
        public event Action ClearRequested;

        /// <summary>The local drawer poured the paint bucket at a point (the fill is already painted locally).</summary>
        public event Action<CanvasPoint, byte> FillReady;

        public event Action<bool> InputEnabledChanged;

        /// <summary>Set by gameplay: true only while the local player is the drawer.</summary>
        public bool InputEnabled
        {
            get => inputEnabled;
            set
            {
                if (inputEnabled == value)
                    return;

                if (!value)
                    EndStroke();
                inputEnabled = value;
                if (gamepadCursor != null)
                    gamepadCursor.Visible = value;
                InputEnabledChanged?.Invoke(value);
            }
        }

        private void Awake()
        {
            recorder = new StrokeRecorder(config.CanvasSize, config.BatchIntervalSeconds, config.MinPointDistancePixels, config.MaxPointsPerBatch);
            recorder.BatchReady += batch => BatchReady?.Invoke(batch);
        }

        private void OnEnable()
        {
            pointAction.action.Enable();
            drawAction.action.Enable();
            toggleEraserAction.action.Enable();
            toggleFillAction.action.Enable();
            brushSizeUpAction.action.Enable();
            brushSizeDownAction.action.Enable();

            toggleEraserAction.action.performed += HandleToggleEraser;
            toggleFillAction.action.performed += HandleToggleFill;
            brushSizeUpAction.action.performed += HandleSizeUp;
            brushSizeDownAction.action.performed += HandleSizeDown;
        }

        private void OnDisable()
        {
            EndStroke();
            toggleEraserAction.action.performed -= HandleToggleEraser;
            toggleFillAction.action.performed -= HandleToggleFill;
            brushSizeUpAction.action.performed -= HandleSizeUp;
            brushSizeDownAction.action.performed -= HandleSizeDown;
        }

        private void Update()
        {
            if (!inputEnabled)
                return;

            float now = Time.unscaledTime;
            Vector2 screenPosition = InputScramble.Pointer(gamepadCursor != null && gamepadCursor.InUse ? gamepadCursor.Position : pointAction.action.ReadValue<Vector2>());

            if (!recorder.IsRecording)
            {
                if (drawAction.action.WasPressedThisFrame() && view.TryGetNormalizedPoint(screenPosition, false, out Vector2 start))
                {
                    if (tools.Tool == DrawTool.Fill)
                        PourFill(start);
                    else
                        BeginStroke(start, now);
                }
            }
            else if (drawAction.action.IsPressed())
            {
                if (view.TryGetNormalizedPoint(screenPosition, true, out Vector2 point) && recorder.TryAddPoint(point, now, out CanvasPoint accepted))
                    painter.AddPoint(recorder.CurrentStrokeId, accepted);
            }
            else
            {
                EndStroke();
            }

            recorder.Tick(now);
        }

        /// <summary>Clears the canvas (drawer only). Wired to the toolbar.</summary>
        public void RequestClear()
        {
            if (!inputEnabled)
                return;

            EndStroke();
            ClearRequested?.Invoke();
        }

        /// <summary>The paint bucket: paints the fill locally at once and tells the network layer.</summary>
        private void PourFill(Vector2 normalizedPoint)
        {
            CanvasPoint point = CanvasPoint.FromNormalized(normalizedPoint);
            byte colorIndex = (byte)tools.ColorIndex;
            painter.ApplyFill(point, colorIndex);
            FillReady?.Invoke(point, colorIndex);
        }

        private void BeginStroke(Vector2 normalizedPoint, float time)
        {
            BrushStyle style = tools.CurrentStyle;
            CanvasPoint first = recorder.Begin(style, normalizedPoint, time);
            painter.BeginStroke(recorder.CurrentStrokeId, style, first);
        }

        private void EndStroke()
        {
            if (recorder == null || !recorder.IsRecording)
                return;

            uint strokeId = recorder.CurrentStrokeId;
            recorder.End(Time.unscaledTime);
            painter.EndStroke(strokeId);
        }

        private void HandleToggleEraser(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.IsTyping)
                tools.ToggleEraser();
        }

        private void HandleToggleFill(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.IsTyping)
                tools.ToggleFill();
        }

        private void HandleSizeUp(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.IsTyping)
                tools.StepSize(1);
        }

        private void HandleSizeDown(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.IsTyping)
                tools.StepSize(-1);
        }
    }
}
