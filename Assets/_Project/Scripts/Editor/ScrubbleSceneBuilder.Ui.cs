using Scrubble.Networking;
using Scrubble.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>uGUI construction helpers shared by the scene builders (placeholder look only).</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string UiThemePath = ConfigFolder + "/UiTheme.asset";

        /// <summary>English text → string table key, loaded once per build (see <see cref="Localize"/>).</summary>
        private static System.Collections.Generic.Dictionary<string, string> englishKeys;

        /// <summary>
        /// Static labels whose text is a table entry get a <see cref="LocalizedText"/>, so they follow the language at
        /// runtime. Text that code fills in later starts empty or with a placeholder that is not in the table.
        /// </summary>
        private static void Localize(TMP_Text text)
        {
            englishKeys ??= ScrubbleLocalizationSetup.EnglishReverseLookup();
            if (string.IsNullOrEmpty(text.text) || !englishKeys.TryGetValue(text.text, out string key))
                return;
            text.gameObject.AddComponent<LocalizedText>().Configure(key, text);
        }

        /// <summary>The UI theme asset (created with defaults the first time).</summary>
        private static UiTheme Theme => LoadOrCreate<UiTheme>(UiThemePath);

        private static Color Tint(ThemeColor role) => Theme.Get(role);

        /// <summary>Lets <paramref name="graphic"/> follow the theme: its colour (when <paramref name="applyColor"/>) and font.</summary>
        private static void AddTheme(Graphic graphic, ThemeColor role, bool applyColor = true)
        {
            if (!graphic.TryGetComponent(out Themed themed))
                themed = graphic.gameObject.AddComponent<Themed>();
            themed.Configure(Theme, role, applyColor);
        }

        private static Sprite UiSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        private static Sprite KnobSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        private static Sprite CheckmarkSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
        private static Sprite InputSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd");
        private static Sprite DropdownArrowSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        private static Sprite BackgroundSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Tint(ThemeColor.Background);
            camera.cullingMask = ~(1 << EnsureLayer(PreviewLayerName));
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
            eventSystem.AddComponent<GamepadNavigator>();
        }

        private static void CreateBootstrapGuard()
        {
            new GameObject("Bootstrap Guard").AddComponent<EnsureBootstrapped>();
        }

        private static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<UiScaler>(); // Settings > Display > UI scale.

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Places a rect by edge offsets from the parent's corners (left, bottom, right, top; positive = inset).</summary>
        private static RectTransform Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, float left, float bottom, float right, float top)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        private static void Stretch(RectTransform rect, float padding = 0f) =>
            Place(rect, Vector2.zero, Vector2.one, padding, padding, padding, padding);

        private static RectTransform CreateCentered(string name, Transform parent, Vector2 size)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color, bool raycastTarget = true)
        {
            RectTransform rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static Image CreateImage(string name, Transform parent, ThemeColor role, bool raycastTarget = true)
        {
            Image image = CreateImage(name, parent, Tint(role), raycastTarget);
            AddTheme(image, role);
            return image;
        }

        private static Image CreatePanel(string name, Transform parent, ThemeColor role)
        {
            Image image = CreatePanel(name, parent, Tint(role));
            AddTheme(image, role);
            return image;
        }

        private static Image CreatePanel(string name, Transform parent, Color color)
        {
            Image image = CreateImage(name, parent, color);
            image.sprite = UiSprite;
            image.type = Image.Type.Sliced;
            return image;
        }

        private static RawImage CreateRawImage(string name, Transform parent, bool raycastTarget)
        {
            RectTransform rect = CreateRect(name, parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static TMP_Text CreateText(string name, Transform parent, string content, float fontSize,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            RectTransform rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Tint(ThemeColor.Text);
            text.raycastTarget = false;
            AddTheme(text, ThemeColor.Text, applyColor: false); // Font only: code often recolours text.
            Localize(text);
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static Button CreateSimpleButton(string name, Transform parent, Vector2 size, Color color)
        {
            Image image = CreatePanel(name, parent, color);
            image.rectTransform.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Highlight(button);
            image.gameObject.AddComponent<ButtonSound>();
            return button;
        }

        /// <summary>A clear tint on the control the gamepad has selected.</summary>
        private static void Highlight(Selectable selectable)
        {
            ColorBlock colors = selectable.colors;
            colors.selectedColor = new Color(0.6f, 0.95f, 0.7f);
            colors.highlightedColor = new Color(0.85f, 0.95f, 1f);
            selectable.colors = colors;
        }

        /// <summary>Lets the gamepad drive <paramref name="root"/> (see <see cref="FocusRoot"/>).</summary>
        private static void AddFocusRoot(GameObject root, int priority, bool modal, Selectable first = null, Button cancel = null)
        {
            root.AddComponent<FocusRoot>().Configure(first, cancel, priority, modal);
        }

        private static Button CreateTextButton(string name, Transform parent, string label, Vector2 size, float fontSize = 22f)
        {
            Button button = CreateSimpleButton(name, parent, size, Tint(ThemeColor.Button));
            AddTheme(button.targetGraphic, ThemeColor.Button);
            TMP_Text text = CreateText("Label", button.transform, label, fontSize, FontStyles.Bold, TextAlignmentOptions.Center);
            AddTheme(text, ThemeColor.ButtonText);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, 4f);
            return button;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, string placeholder, float fontSize = 20f, bool multiLine = false)
        {
            GameObject fieldObject = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources { inputField = InputSprite });
            fieldObject.name = name;
            fieldObject.transform.SetParent(parent, false);

            var field = fieldObject.GetComponent<TMP_InputField>();
            Highlight(field);
            field.textComponent.fontSize = fontSize;
            field.lineType = multiLine ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            if (multiLine)
                field.textComponent.alignment = TextAlignmentOptions.TopLeft;
            if (field.placeholder is TMP_Text placeholderText)
            {
                placeholderText.text = placeholder;
                Localize(placeholderText);
                placeholderText.fontSize = fontSize;
                if (multiLine)
                    placeholderText.alignment = TextAlignmentOptions.TopLeft;
            }

            fieldObject.AddComponent<TypingFocusTracker>();
            return field;
        }

        private static TMP_Dropdown CreateDropdown(string name, Transform parent)
        {
            GameObject dropdownObject = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources
            {
                standard = UiSprite,
                background = BackgroundSprite,
                inputField = InputSprite,
                dropdown = DropdownArrowSprite,
                checkmark = CheckmarkSprite
            });
            dropdownObject.name = name;
            dropdownObject.transform.SetParent(parent, false);
            var dropdown = dropdownObject.GetComponent<TMP_Dropdown>();
            Highlight(dropdown);
            dropdown.captionText.fontSize = 20f;
            dropdown.itemText.fontSize = 20f;
            return dropdown;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label)
        {
            RectTransform row = CreateRect(name, parent);
            var toggle = row.gameObject.AddComponent<Toggle>();

            Image box = CreatePanel("Box", row, ThemeColor.Button);
            Place(box.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), 0f, 0f, 0f, 0f);
            box.rectTransform.sizeDelta = new Vector2(30f, 30f);
            box.rectTransform.anchoredPosition = new Vector2(15f, 0f);

            Image check = CreateImage("Check", box.transform, ThemeColor.ButtonText, false);
            check.sprite = CheckmarkSprite;
            Stretch(check.rectTransform, 3f);

            TMP_Text text = CreateText("Label", row, label, 20f);
            Place(text.rectTransform, Vector2.zero, Vector2.one, 42f, 0f, 0f, 0f);
            text.alignment = TextAlignmentOptions.MidlineLeft;

            toggle.targetGraphic = box;
            toggle.graphic = check;
            Highlight(toggle);
            return toggle;
        }

        private static void AddVerticalLayout(GameObject target, int padding, float spacing, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var layout = target.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static HorizontalLayoutGroup AddHorizontalLayout(GameObject target, int padding, float spacing,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool controlSizes = true)
        {
            var layout = target.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = controlSizes;
            layout.childControlHeight = controlSizes;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return layout;
        }

        /// <summary>Sets preferred/min size for layout groups; pass -1 to leave an axis alone, flexible to grow.</summary>
        private static LayoutElement Size(Component target, float width = -1f, float height = -1f, float flexibleWidth = -1f, float flexibleHeight = -1f)
        {
            if (!target.TryGetComponent(out LayoutElement element))
                element = target.gameObject.AddComponent<LayoutElement>();
            if (width >= 0f)
            {
                element.preferredWidth = width;
                element.minWidth = width;
            }
            if (height >= 0f)
            {
                element.preferredHeight = height;
                element.minHeight = height;
            }
            if (flexibleWidth >= 0f)
                element.flexibleWidth = flexibleWidth;
            if (flexibleHeight >= 0f)
                element.flexibleHeight = flexibleHeight;
            return element;
        }

        /// <summary>A vertical scroll list: returns the content transform that items go into.</summary>
        private static RectTransform CreateScrollList(string name, Transform parent, out ScrollRect scrollRect, float spacing = 6f)
        {
            Image frame = CreateImage(name, parent, new Color(0f, 0f, 0f, 0.25f));
            scrollRect = frame.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;

            RectTransform viewport = CreateRect("Viewport", frame.transform);
            Stretch(viewport, 6f);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            AddVerticalLayout(content.gameObject, 0, spacing);
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = viewport;
            scrollRect.content = content;
            return content;
        }

        private static ConfirmDialog CreateConfirmDialog(Transform parent)
        {
            RectTransform holder = CreateRect("Confirm Dialog", parent);
            Stretch(holder);
            var dialog = holder.gameObject.AddComponent<ConfirmDialog>();

            Image dim = CreateImage("Dim", holder, ThemeColor.Dim);
            Stretch(dim.rectTransform);

            Image box = CreatePanel("Box", dim.transform, ThemeColor.Overlay);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(620f, 260f);
            AddVerticalLayout(box.gameObject, 28, 24f, TextAnchor.MiddleCenter);

            TMP_Text message = CreateText("Message", box.transform, MatchText.AreYouSure, 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(message, height: 90f);

            RectTransform buttons = CreateRect("Buttons", box.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 24f, TextAnchor.MiddleCenter);
            Size(buttons, height: 56f);
            Button yes = CreateTextButton("Yes", buttons, MatchText.Yes, Vector2.zero);
            Size(yes, 200f, 56f);
            Button cancel = CreateTextButton("Cancel", buttons, MatchText.Cancel, Vector2.zero);
            Size(cancel, 200f, 56f);

            Wire(dialog, ("root", dim.gameObject), ("message", message), ("confirmButton", yes), ("cancelButton", cancel));
            AddFocusRoot(dim.gameObject, 40, modal: true, first: cancel, cancel: cancel);
            return dialog;
        }
    }
}
