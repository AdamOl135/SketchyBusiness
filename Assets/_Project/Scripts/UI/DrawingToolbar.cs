using System.Collections.Generic;
using Scrubble.Drawing;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Palette, brush sizes, eraser, paint bucket and clear. Buttons are generated from the palette and config,
    /// and the whole bar is only interactable while the local player is the drawer.
    /// </summary>
    public sealed class DrawingToolbar : MonoBehaviour
    {
        [SerializeField] private DrawingToolState tools;
        [SerializeField] private DrawingInputController input;
        [SerializeField] private ColorPalette palette;
        [SerializeField] private DrawingConfig config;

        [Header("Widgets")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Transform colorContainer;
        [Tooltip("Inactive template; its Image is tinted with the palette color.")]
        [SerializeField] private Button colorButtonTemplate;
        [SerializeField] private Transform sizeContainer;
        [Tooltip("Inactive template; its first child Image is resized to preview the brush.")]
        [SerializeField] private Button sizeButtonTemplate;
        [SerializeField] private Button eraserButton;
        [SerializeField] private Button fillButton;
        [SerializeField] private Button clearButton;

        [Header("Look")]
        [SerializeField] private float selectedScale = 1.25f;
        [SerializeField] private float maxSizePreview = 30f;
        [Range(0f, 1f)]
        [Tooltip("Opacity when the local player cannot draw (0 hides the bar, as in the 3D theater).")]
        [SerializeField] private float disabledAlpha = 0.35f;

        private readonly List<Button> colorButtons = new();
        private readonly List<Button> sizeButtons = new();

        private void Start()
        {
            BuildColorButtons();
            BuildSizeButtons();

            eraserButton.onClick.AddListener(tools.ToggleEraser);
            fillButton.onClick.AddListener(tools.ToggleFill);
            clearButton.onClick.AddListener(input.RequestClear);

            tools.Changed += RefreshSelection;
            input.InputEnabledChanged += RefreshInteractable;
            RefreshSelection();
            RefreshInteractable(input.InputEnabled);
        }

        private void OnDestroy()
        {
            if (tools != null)
                tools.Changed -= RefreshSelection;
            if (input != null)
                input.InputEnabledChanged -= RefreshInteractable;
        }

        private void BuildColorButtons()
        {
            colorButtonTemplate.gameObject.SetActive(false);
            for (int i = 0; i < palette.Count; i++)
            {
                int colorIndex = i;
                Button button = Instantiate(colorButtonTemplate, colorContainer);
                button.name = $"Color {i}";
                button.image.color = palette.GetColor(i);
                button.onClick.AddListener(() => tools.SetColor(colorIndex));
                button.gameObject.SetActive(true);
                colorButtons.Add(button);
            }
        }

        private void BuildSizeButtons()
        {
            sizeButtonTemplate.gameObject.SetActive(false);
            for (int i = 0; i < config.BrushSizeCount; i++)
            {
                int sizeIndex = i;
                Button button = Instantiate(sizeButtonTemplate, sizeContainer);
                button.name = $"Size {i}";
                if (button.transform.childCount > 0 && button.transform.GetChild(0) is RectTransform dot)
                {
                    float preview = Mathf.Min(config.GetBrushDiameter(i), maxSizePreview);
                    dot.sizeDelta = new Vector2(preview, preview);
                }
                button.onClick.AddListener(() => tools.SetSize(sizeIndex));
                button.gameObject.SetActive(true);
                sizeButtons.Add(button);
            }
        }

        private void RefreshSelection()
        {
            for (int i = 0; i < colorButtons.Count; i++)
                SetSelected(colorButtons[i], tools.Tool != DrawTool.Eraser && i == tools.ColorIndex);
            for (int i = 0; i < sizeButtons.Count; i++)
                SetSelected(sizeButtons[i], i == tools.SizeIndex);
            SetSelected(eraserButton, tools.Tool == DrawTool.Eraser);
            SetSelected(fillButton, tools.Tool == DrawTool.Fill);
        }

        private void RefreshInteractable(bool canDraw)
        {
            group.interactable = canDraw;
            group.blocksRaycasts = canDraw;
            group.alpha = canDraw ? 1f : disabledAlpha;
        }

        private void SetSelected(Button button, bool selected)
        {
            button.transform.localScale = Vector3.one * (selected ? selectedScale : 1f);
        }
    }
}
