using System;
using Scrubble.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Reads pointer input (Input System) while drawing is allowed, paints the local echo immediately,
    /// and emits <see cref="StrokeBatch"/>es for the network layer. Knows nothing about networking.
    /// With a gamepad, the <see cref="GamepadCursor"/> replaces the pointer position and RT is bound to Draw.
    /// A mouse moves many times between two frames, so every position the system reports while the button is down is kept and
    /// fed to the stroke in order (not only the one at the frame's end): a fast circle stays a circle at any frame rate. The Input
    /// System merges consecutive mouse moves into one per frame by default; that is switched off for as long as the local player draws.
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

        // More positions than a frame can hold are dropped (a 1000 Hz mouse at 15 FPS reports about 70).
        private const int MaxSubFrameSamples = 256;

        private readonly System.Collections.Generic.List<Vector2> subFrameSamples = new(64);
        private StrokeRecorder recorder;
        private bool inputEnabled;
        private bool mergingSwitchedOff;
        private bool mergingBefore;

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
                {
                    EndStroke();
                    subFrameSamples.Clear();
                }
                inputEnabled = value;
                SetEventMerging(value);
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

            pointAction.action.performed += HandlePointerMoved;
            toggleEraserAction.action.performed += HandleToggleEraser;
            toggleFillAction.action.performed += HandleToggleFill;
            brushSizeUpAction.action.performed += HandleSizeUp;
            brushSizeDownAction.action.performed += HandleSizeDown;
        }

        private void OnDisable()
        {
            SetEventMerging(false);
            subFrameSamples.Clear();
            EndStroke();
            pointAction.action.performed -= HandlePointerMoved;
            toggleEraserAction.action.performed -= HandleToggleEraser;
            toggleFillAction.action.performed -= HandleToggleFill;
            brushSizeUpAction.action.performed -= HandleSizeUp;
            brushSizeDownAction.action.performed -= HandleSizeDown;
        }

        private void Update()
        {
            if (!inputEnabled)
                return;

            if (TextInputFocus.GameplayPaused)
            {
                EndStroke();
                subFrameSamples.Clear();
                return;
            }

            float now = Time.unscaledTime;
            bool gamepad = gamepadCursor != null && gamepadCursor.InUse;
            Vector2 screenPosition = InputScramble.Pointer(gamepad ? gamepadCursor.Position : pointAction.action.ReadValue<Vector2>());

            if (!recorder.IsRecording)
            {
                if (drawAction.action.WasPressedThisFrame())
                {
                    bool overUi = !gamepad && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                    if (!overUi)
                    {
                        // The stroke starts where the button went down (the first position reported with it), not where the mouse is by now.
                        int firstFollowing = 0;
                        Vector2 pressedAt = screenPosition;
                        if (!gamepad && subFrameSamples.Count > 0)
                        {
                            pressedAt = InputScramble.Pointer(subFrameSamples[0]);
                            firstFollowing = 1;
                        }

                        if (view.TryGetNormalizedPoint(pressedAt, false, out Vector2 start))
                        {
                            if (tools.Tool == DrawTool.Fill)
                            {
                                PourFill(start);
                            }
                            else
                            {
                                BeginStroke(start, now);
                                if (!gamepad)
                                    AddSamples(firstFollowing, now);
                                AddPoint(screenPosition, now);
                            }
                        }
                    }
                }
            }
            else if (drawAction.action.IsPressed())
            {
                if (!gamepad)
                    AddSamples(0, now);
                AddPoint(screenPosition, now);
            }
            else
            {
                // Released during this frame: the positions up to the release still belong to the stroke.
                if (!gamepad)
                    AddSamples(0, now);
                EndStroke();
            }

            subFrameSamples.Clear();
            recorder.Tick(now);
        }

        // The pointer action fires for every position the system reports, also several times within one frame; the mouse's button state
        // is the one after that same event, so these are exactly the positions passed while the button was held.
        private void HandlePointerMoved(InputAction.CallbackContext context)
        {
            if (!inputEnabled || TextInputFocus.GameplayPaused || subFrameSamples.Count >= MaxSubFrameSamples)
                return;
            if (context.control.device is Mouse mouse && mouse.leftButton.isPressed)
                subFrameSamples.Add(context.ReadValue<Vector2>());
        }

        // Consecutive mouse moves are merged into one per frame by default: the drawer gets every position the mouse reports instead.
        private void SetEventMerging(bool distinctEvents)
        {
            InputSettings settings = InputSystem.settings;
            if (distinctEvents && !mergingSwitchedOff)
            {
                mergingBefore = settings.disableRedundantEventsMerging;
                settings.disableRedundantEventsMerging = true;
                mergingSwitchedOff = true;
            }
            else if (!distinctEvents && mergingSwitchedOff)
            {
                settings.disableRedundantEventsMerging = mergingBefore;
                mergingSwitchedOff = false;
            }
        }

        private void AddSamples(int from, float now)
        {
            for (int i = from; i < subFrameSamples.Count; i++)
                AddPoint(InputScramble.Pointer(subFrameSamples[i]), now);
        }

        private void AddPoint(Vector2 screenPosition, float now)
        {
            if (view.TryGetNormalizedPoint(screenPosition, true, out Vector2 point) && recorder.TryAddPoint(point, now, out CanvasPoint accepted))
                painter.AddPoint(recorder.CurrentStrokeId, accepted);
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
            if (inputEnabled && !TextInputFocus.GameplayPaused)
                tools.ToggleEraser();
        }

        private void HandleToggleFill(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.GameplayPaused)
                tools.ToggleFill();
        }

        private void HandleSizeUp(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.GameplayPaused)
                tools.StepSize(1);
        }

        private void HandleSizeDown(InputAction.CallbackContext _)
        {
            if (inputEnabled && !TextInputFocus.GameplayPaused)
                tools.StepSize(-1);
        }
    }
}
