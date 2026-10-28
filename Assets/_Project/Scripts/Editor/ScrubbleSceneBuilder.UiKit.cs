using Scrubble.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The reusable pieces of the new cartoon UI style (see <see cref="SettingsStyle"/>): text in Madimi One, glowing buttons, setting rows with a
    /// stepper, an ON/OFF switch or a bar slider, and scrolling pages. The Settings screen is built from them first; the host, join and lobby
    /// screens reuse them in their own passes.
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string SettingsStylePath = ConfigFolder + "/SettingsStyle.asset";

        /// <summary>The style asset and fonts every piece of the kit is made with.</summary>
        private sealed class Kit
        {
            public SettingsStyle Style;
            public TMP_FontAsset Font;
            /// <summary>Madimi One with the dark outline and soft shadow of the home screen (titles and page names).</summary>
            public Material OutlinedMaterial;
        }

        private static Kit LoadKit()
        {
            var kit = new Kit { Style = LoadOrCreate<SettingsStyle>(SettingsStylePath) };
            kit.OutlinedMaterial = MadimiHomeMaterial(out TMP_FontAsset font);
            kit.Font = font;
            return kit;
        }

        private static TMP_Text KitText(Kit kit, string name, Transform parent, string content, float size, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool outlined = false)
        {
            RectTransform rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = kit.Font;
            if (outlined)
                text.fontSharedMaterial = kit.OutlinedMaterial;
            text.text = content;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            Localize(text);
            return text;
        }

        /// <summary>The pieces of a big window made by <see cref="KitWindow"/>.</summary>
        private sealed class WindowParts
        {
            public RectTransform Holder;
            public Image Dim;
            public TMP_Text Title;
            public GlowButton Back;
            public Image Body;
            public TMP_Text PageTitle;
            /// <summary>The free area inside the panel, under the page title when there is one.</summary>
            public RectTransform Content;
            public UiWindow Window;
        }

        /// <summary>
        /// A big window in the Settings style: the dimmed screen, a title top-left, a Back button bottom-left and a framed panel on the right.
        /// <paramref name="pageTitle"/> (null for none) is written at the top of the panel, <paramref name="backLabel"/> (null for none) names the
        /// Back button. With <paramref name="withWindow"/> a <see cref="UiWindow"/> opens and closes it (Back and Esc close it).
        /// </summary>
        private static WindowParts KitWindow(Kit kit, Transform parent, string name, string title, string pageTitle, string backLabel,
            bool withWindow = true, bool withContent = true)
        {
            SettingsStyle style = kit.Style;
            var parts = new WindowParts { Holder = CreateRect(name, parent) };
            Stretch(parts.Holder);

            parts.Dim = CreateImage("Dim", parts.Holder, style.dim);
            Stretch(parts.Dim.rectTransform);

            parts.Title = KitText(kit, "Title", parts.Dim.transform, title, style.titleFontSize, style.accent, TextAlignmentOptions.TopLeft, outlined: true);
            Corner(parts.Title.rectTransform, new Vector2(0f, 1f), new Vector2(700f, 100f), new Vector2(110f, -64f));

            if (backLabel != null)
            {
                parts.Back = KitButton(kit, "Back", parts.Dim.transform, backLabel, highlight: false, fontSize: 34f);
                Corner(parts.Back.targetGraphic.rectTransform, new Vector2(0f, 0f), new Vector2(280f, 72f), new Vector2(110f, 80f));
            }

            Image frame = KitPanel("Page Frame", parts.Dim.transform, style.panelBorder);
            Place(frame.rectTransform, Vector2.zero, Vector2.one, 600f, 140f, 90f, 80f);
            parts.Body = KitPanel("Page Panel", frame.transform, style.panel);
            Stretch(parts.Body.rectTransform, 5f);

            if (pageTitle != null)
            {
                parts.PageTitle = KitText(kit, "Page Title", parts.Body.transform, pageTitle, style.pageTitleFontSize, style.accent, TextAlignmentOptions.MidlineLeft, outlined: true);
                Corner(parts.PageTitle.rectTransform, new Vector2(0f, 1f), new Vector2(700f, 80f), new Vector2(34f, -22f));
            }

            if (withContent)
            {
                parts.Content = CreateRect("Content", parts.Body.transform);
                Place(parts.Content, Vector2.zero, Vector2.one, 30f, pageTitle != null ? 100f : 30f, 30f, 30f);
            }

            if (withWindow)
            {
                parts.Window = parts.Holder.gameObject.AddComponent<UiWindow>();
                Wire(parts.Window, ("root", parts.Dim.gameObject), ("backButton", parts.Back));
            }
            return parts;
        }

        /// <summary>A text field in the kit look; it fills <paramref name="host"/> (a row control area or any rect).</summary>
        private static TMP_InputField KitInputField(Kit kit, RectTransform host, string placeholder)
        {
            SettingsStyle style = kit.Style;
            GameObject fieldObject = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources { inputField = UiSprite });
            fieldObject.name = "Input";
            fieldObject.transform.SetParent(host, false);
            Stretch((RectTransform)fieldObject.transform);

            var back = fieldObject.GetComponent<Image>();
            back.sprite = UiSprite;
            back.type = Image.Type.Sliced;
            back.color = style.controlBack;

            var field = fieldObject.GetComponent<TMP_InputField>();
            ColorBlock colors = field.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.35f, 1.35f, 1.35f);
            colors.selectedColor = new Color(1.5f, 1.5f, 1.5f);
            colors.pressedColor = Color.white;
            colors.colorMultiplier = 1f;
            field.colors = colors;
            field.caretColor = style.accent;
            field.customCaretColor = true;
            field.caretWidth = 3;
            field.selectionColor = new Color(style.accent.r, style.accent.g, style.accent.b, 0.4f);
            field.lineType = TMP_InputField.LineType.SingleLine;

            float size = style.rowFontSize - 2f;
            field.textComponent.font = kit.Font;
            field.textComponent.fontSize = size;
            field.textComponent.color = style.text;
            field.textComponent.alignment = TextAlignmentOptions.MidlineLeft;
            if (field.placeholder is TMP_Text placeholderText)
            {
                placeholderText.font = kit.Font;
                placeholderText.fontSize = size;
                placeholderText.fontStyle = FontStyles.Normal;
                placeholderText.color = style.mutedText;
                placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
                placeholderText.text = placeholder;
                Localize(placeholderText);
            }

            fieldObject.AddComponent<TypingFocusTracker>();
            return field;
        }

        /// <summary>A rounded panel (sliced sprite) in <paramref name="color"/>.</summary>
        private static Image KitPanel(string name, Transform parent, Color color, bool raycastTarget = false)
        {
            Image image = CreatePanel(name, parent, color);
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>The glow behind a control, shown while it is pointed at or selected (inactive until then); a child behind everything else.</summary>
        private static GameObject KitFrame(Kit kit, Transform parent, float grow = 5f)
        {
            Image frame = KitPanel("Focus Glow", parent, kit.Style.focus);
            Place(frame.rectTransform, Vector2.zero, Vector2.one, -grow, -grow, -grow, -grow);
            frame.transform.SetAsFirstSibling();
            frame.gameObject.SetActive(false);
            return frame.gameObject;
        }

        /// <summary>A button with a label and a glow; <paramref name="highlight"/> paints it in the accent colour.</summary>
        private static GlowButton KitButton(Kit kit, string name, Transform parent, string label, bool highlight, float fontSize = 28f)
        {
            Image back = KitPanel(name, parent, highlight ? kit.Style.accent : kit.Style.rowA, raycastTarget: true);
            var button = back.gameObject.AddComponent<GlowButton>();
            button.targetGraphic = back;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            Wire(button, ("focusFrame", KitFrame(kit, back.transform)));
            TMP_Text text = KitText(kit, "Label", back.transform, label, fontSize, highlight ? kit.Style.onAccent : kit.Style.text, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform, 6f);
            back.gameObject.AddComponent<ButtonSound>();
            return button;
        }

        /// <summary>One line of a page: a rounded stripe with the label on the left and room for a control on the right.</summary>
        private static RectTransform KitRow(Kit kit, Transform list, string label, int index, out RectTransform controlHost, float controlWidth = 0f)
        {
            SettingsStyle style = kit.Style;
            Image stripe = KitPanel(label, list, index % 2 == 0 ? style.rowA : style.rowB, raycastTarget: true);
            RectTransform row = stripe.rectTransform;
            Size(row, height: style.rowHeight);

            TMP_Text text = KitText(kit, "Label", row, label, style.rowFontSize, style.text, TextAlignmentOptions.MidlineLeft);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            float width = controlWidth > 0f ? controlWidth : style.controlWidth;
            Place(text.rectTransform, Vector2.zero, Vector2.one, 26f, 0f, width + 52f, 0f);

            controlHost = CreateRect("Control", row);
            controlHost.anchorMin = controlHost.anchorMax = new Vector2(1f, 0.5f);
            controlHost.pivot = new Vector2(1f, 0.5f);
            controlHost.sizeDelta = new Vector2(width, style.rowHeight - 18f);
            controlHost.anchoredPosition = new Vector2(-26f, 0f);
            return row;
        }

        /// <summary>A small accent heading between groups of rows on a page.</summary>
        private static void KitSection(Kit kit, Transform list, string title)
        {
            TMP_Text header = KitText(kit, title, list, title, kit.Style.rowFontSize - 2f, kit.Style.accent, TextAlignmentOptions.BottomLeft);
            header.textWrappingMode = TextWrappingModes.NoWrap;
            Size(header, height: 46f);
            header.margin = new Vector4(26f, 0f, 0f, 4f);
        }

        private static void KitFocus(RectTransform host, RectTransform row, string helpKey) =>
            host.gameObject.AddComponent<SettingFocus>().Configure(helpKey, row);

        /// <summary>A "&lt; option &gt;" choice in the row.</summary>
        private static StepperControl KitStepper(Kit kit, RectTransform row, RectTransform host, string helpKey)
        {
            SettingsStyle style = kit.Style;
            GameObject frame = KitFrame(kit, host);
            Image back = KitPanel("Back", host, style.controlBack, raycastTarget: true);
            Stretch(back.rectTransform);

            Button previous = StepperArrow(kit, host, "Previous", "<", left: true);
            Button next = StepperArrow(kit, host, "Next", ">", left: false);
            TMP_Text value = KitText(kit, "Value", host, string.Empty, style.rowFontSize - 2f, style.text, TextAlignmentOptions.Center);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.overflowMode = TextOverflowModes.Ellipsis;
            Place(value.rectTransform, Vector2.zero, Vector2.one, 70f, 0f, 70f, 0f);

            var stepper = host.gameObject.AddComponent<StepperControl>();
            stepper.targetGraphic = back;
            stepper.transition = UnityEngine.UI.Selectable.Transition.None;
            Wire(stepper, ("valueText", value), ("previousButton", previous), ("nextButton", next), ("focusFrame", frame));
            KitFocus(host, row, helpKey);
            return stepper;
        }

        /// <summary>
        /// A "pick from a list" choice in the row: the current option and a down arrow; the popup it opens is wired by the caller
        /// (<see cref="KitPickerPopup"/>, one per screen).
        /// </summary>
        private static ListPickerControl KitListPicker(Kit kit, RectTransform row, RectTransform host, string helpKey)
        {
            SettingsStyle style = kit.Style;
            GameObject frame = KitFrame(kit, host);
            Image back = KitPanel("Back", host, style.controlBack, raycastTarget: true);
            Stretch(back.rectTransform);

            TMP_Text value = KitText(kit, "Value", host, string.Empty, style.rowFontSize - 2f, style.text, TextAlignmentOptions.Center);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.overflowMode = TextOverflowModes.Ellipsis;
            Place(value.rectTransform, Vector2.zero, Vector2.one, 24f, 0f, 70f, 0f);

            // The stepper's ">" turned to point down.
            RectTransform arrowHost = CreateRect("Arrow", host);
            arrowHost.anchorMin = arrowHost.anchorMax = new Vector2(1f, 0.5f);
            arrowHost.pivot = new Vector2(0.5f, 0.5f);
            arrowHost.sizeDelta = new Vector2(48f, 48f);
            arrowHost.anchoredPosition = new Vector2(-36f, 0f);
            arrowHost.localRotation = Quaternion.Euler(0f, 0f, -90f);
            TMP_Text arrow = KitText(kit, "Symbol", arrowHost, ">", 36f, style.accent, TextAlignmentOptions.Center);
            Stretch(arrow.rectTransform);

            var picker = host.gameObject.AddComponent<ListPickerControl>();
            picker.targetGraphic = back;
            picker.transition = UnityEngine.UI.Selectable.Transition.None;
            Wire(picker, ("valueText", value), ("focusFrame", frame));
            KitFocus(host, row, helpKey);
            return picker;
        }

        /// <summary>
        /// The list a <see cref="ListPickerControl"/> opens (inactive until then): a full-screen click catcher with the list panel on it, drawn
        /// over the page, with its own <see cref="FocusRoot"/> so the controller moves in the list while it is open.
        /// </summary>
        private static ListPickerPopup KitPickerPopup(Kit kit, Transform parent)
        {
            SettingsStyle style = kit.Style;
            Image catcher = CreateImage("Picker Popup", parent, Color.clear);
            Stretch(catcher.rectTransform);
            var blocker = catcher.gameObject.AddComponent<Button>();
            blocker.targetGraphic = catcher;
            blocker.transition = UnityEngine.UI.Selectable.Transition.None;
            blocker.navigation = new Navigation { mode = Navigation.Mode.None };

            Image frame = KitPanel("Panel", catcher.transform, style.panelBorder, raycastTarget: true);
            Image body = KitPanel("Body", frame.transform, style.controlBack);
            Stretch(body.rectTransform, 4f);
            RectTransform content = KitScrollPage(kit, "List", body.transform, ListPickerPopup.ItemSpacing, out ScrollRect scroll);
            Stretch((RectTransform)scroll.transform, 6f);

            GlowButton template = KitButton(kit, "Option", content, string.Empty, highlight: false, fontSize: style.rowFontSize - 2f);
            Size(template.targetGraphic.rectTransform, height: ListPickerPopup.ItemHeight);
            template.gameObject.AddComponent<ScrollOnSelect>();
            template.gameObject.SetActive(false);

            var popup = catcher.gameObject.AddComponent<ListPickerPopup>();
            AddFocusRoot(catcher.gameObject, 32, modal: true, cancel: blocker);
            Wire(popup, ("style", style), ("blocker", blocker), ("panel", frame.rectTransform), ("scroll", scroll), ("itemTemplate", template),
                ("focusRoot", catcher.GetComponent<FocusRoot>()));
            catcher.gameObject.SetActive(false);
            return popup;
        }

        private static Button StepperArrow(Kit kit, RectTransform host, string name, string symbol, bool left)
        {
            Image hit = CreateImage(name, host, Color.clear);
            RectTransform rect = hit.rectTransform;
            rect.anchorMin = new Vector2(left ? 0f : 1f, 0f);
            rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rect.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            rect.sizeDelta = new Vector2(64f, 0f);
            rect.anchoredPosition = Vector2.zero;

            var button = hit.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            hit.gameObject.AddComponent<ButtonSound>();
            TMP_Text arrow = KitText(kit, "Arrow", rect, symbol, 36f, kit.Style.accent, TextAlignmentOptions.Center);
            Stretch(arrow.rectTransform);
            return button;
        }

        /// <summary>An ON | OFF switch in the row.</summary>
        private static SwitchControl KitSwitch(Kit kit, RectTransform row, RectTransform host, string helpKey)
        {
            SettingsStyle style = kit.Style;
            host.sizeDelta = new Vector2(240f, host.sizeDelta.y);
            GameObject frame = KitFrame(kit, host);
            Image back = KitPanel("Back", host, style.controlBack, raycastTarget: true);
            Stretch(back.rectTransform);

            Button on = SwitchHalf(kit, host, "On", Scrubble.Core.Loc.Get("SettingsOn"), left: true, out Image onBack, out TMP_Text onLabel);
            Button off = SwitchHalf(kit, host, "Off", Scrubble.Core.Loc.Get("SettingsOff"), left: false, out Image offBack, out TMP_Text offLabel);

            var control = host.gameObject.AddComponent<SwitchControl>();
            control.targetGraphic = back;
            control.transition = UnityEngine.UI.Selectable.Transition.None;
            Wire(control, ("onButton", on), ("offButton", off), ("onBack", onBack), ("offBack", offBack), ("onLabel", onLabel), ("offLabel", offLabel),
                ("style", style), ("focusFrame", frame));
            KitFocus(host, row, helpKey);
            return control;
        }

        private static Button SwitchHalf(Kit kit, RectTransform host, string name, string label, bool left, out Image back, out TMP_Text text)
        {
            back = KitPanel(name, host, Color.clear, raycastTarget: true);
            RectTransform rect = back.rectTransform;
            rect.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            rect.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
            rect.offsetMin = new Vector2(left ? 4f : 2f, 4f);
            rect.offsetMax = new Vector2(left ? -2f : -4f, -4f);

            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            back.gameObject.AddComponent<ButtonSound>();
            text = KitText(kit, "Label", rect, label, kit.Style.rowFontSize - 4f, kit.Style.text, TextAlignmentOptions.Center);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(text.rectTransform);
            return button;
        }

        /// <summary>A bar slider (value written on it) in the row.</summary>
        private static BarSlider KitBarSlider(Kit kit, RectTransform row, RectTransform host, string helpKey, float min, float max, bool wholeNumbers = false)
        {
            SettingsStyle style = kit.Style;
            GameObject frame = KitFrame(kit, host);
            Image back = KitPanel("Back", host, style.controlBack, raycastTarget: true);
            Stretch(back.rectTransform);

            RectTransform fillArea = CreateRect("Fill Area", host);
            Stretch(fillArea, 4f);
            Image fill = KitPanel("Fill", fillArea, style.accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;

            // Outlined, so the value reads on the bright fill and on the dark bar alike.
            TMP_Text value = KitText(kit, "Value", host, string.Empty, style.rowFontSize - 2f, Color.white, TextAlignmentOptions.Center, outlined: true);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(value.rectTransform);

            var slider = host.gameObject.AddComponent<BarSlider>();
            slider.targetGraphic = back;
            slider.transition = UnityEngine.UI.Selectable.Transition.None;
            slider.fillRect = fill.rectTransform;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            Wire(slider, ("valueText", value), ("focusFrame", frame));
            KitFocus(host, row, helpKey);
            return slider;
        }

        /// <summary>A vertically scrolling page (content stacked top to bottom) with a slim scroll bar that only shows when needed.</summary>
        private static RectTransform KitScrollPage(Kit kit, string name, Transform parent, float spacing, out ScrollRect scroll)
        {
            RectTransform page = CreateRect(name, parent);
            Stretch(page);
            scroll = page.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            RectTransform viewport = CreateRect("Viewport", page);
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            AddVerticalLayout(content.gameObject, 0, spacing);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject barObject = DefaultControls.CreateScrollbar(new DefaultControls.Resources());
            barObject.name = "Scrollbar";
            barObject.transform.SetParent(page, false);
            var bar = barObject.GetComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            var barRect = (RectTransform)barObject.transform;
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(1f, 0.5f);
            barRect.sizeDelta = new Vector2(16f, 0f);
            barRect.anchoredPosition = Vector2.zero;
            barObject.GetComponent<Image>().color = kit.Style.controlBack;
            barObject.GetComponent<Image>().sprite = UiSprite;
            Image handle = bar.handleRect.GetComponent<Image>();
            handle.sprite = UiSprite;
            handle.color = kit.Style.accent;
            bar.targetGraphic = handle;
            bar.transition = UnityEngine.UI.Selectable.Transition.None;

            scroll.viewport = viewport;
            scroll.content = content;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            scroll.verticalScrollbarSpacing = 10f;
            return content;
        }
    }
}
