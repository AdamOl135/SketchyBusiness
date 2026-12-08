using Scrubble.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The player's Settings screen (full screen): the page list on the left (Graphics, Audio, Controls, Gameplay), the opened page on the
    /// right, a reset button per page, a one-line help and a key hint. Built from the reusable pieces in <c>ScrubbleSceneBuilder.UiKit.cs</c>.
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        /// <summary>The player's own settings screen (menu, pause menu, lobby), opened by <paramref name="openButton"/>.</summary>
        private static SettingsPanel CreateSettingsPanel(Transform parent, Button openButton, bool opaqueDim = false)
        {
            Kit kit = LoadKit();
            SettingsStyle style = kit.Style;

            // The window frame: the dimmed screen, the title, the Back button and the framed page panel (the SettingsPanel runs its own show / hide).
            WindowParts window = KitWindow(kit, parent, "Settings Panel", MatchText.Settings, MatchText.SettingsPageGraphics, MatchText.SettingsBack,
                withWindow: false, withContent: false);
            if (opaqueDim)
            {
                Color solid = window.Dim.color;
                solid.a = 1f;
                window.Dim.color = solid;
            }
            RectTransform holder = window.Holder;
            var panel = holder.gameObject.AddComponent<SettingsPanel>();
            Image dim = window.Dim;
            Image body = window.Body;
            TMP_Text pageTitle = window.PageTitle;
            GlowButton back = window.Back;

            // ---------- Left: page list ----------

            RectTransform pageList = CreateRect("Page List", dim.transform);
            Corner(pageList, new Vector2(0f, 1f), new Vector2(440f, 4 * 90f), new Vector2(110f, -200f));
            AddVerticalLayout(pageList.gameObject, 0, 10f);
            string[] pageNames = { MatchText.SettingsPageGraphics, MatchText.SettingsPageAudio, MatchText.SettingsPageControls, MatchText.SettingsPageGameplay };
            var pageButtons = new PageListButton[pageNames.Length];
            for (int i = 0; i < pageNames.Length; i++)
                pageButtons[i] = KitPageButton(kit, pageList, pageNames[i]);

            // ---------- Right: the opened page ----------
            GlowButton reset = KitButton(kit, "Reset Page", body.transform, MatchText.SettingsReset, highlight: false, fontSize: 24f);
            Corner(reset.targetGraphic.rectTransform, new Vector2(1f, 1f), new Vector2(400f, 56f), new Vector2(-34f, -34f));

            RectTransform pages = CreateRect("Pages", body.transform);
            Place(pages, Vector2.zero, Vector2.one, 30f, 100f, 30f, 112f);

            Image separator = CreateImage("Help Separator", body.transform, style.panelBorder, raycastTarget: false);
            Place(separator.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), 30f, 94f, 30f, -97f);
            separator.rectTransform.sizeDelta = new Vector2(separator.rectTransform.sizeDelta.x, 3f);
            TMP_Text help = KitText(kit, "Help", body.transform, MatchText.SettingsHelpDefault, style.helpFontSize, style.mutedText, TextAlignmentOptions.MidlineLeft);
            Place(help.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), 34f, 12f, 34f, -86f);

            TMP_Text hints = KitText(kit, "Key Hints", dim.transform, MatchText.SettingsHints, style.hintFontSize, style.mutedText, TextAlignmentOptions.MidlineRight);
            Corner(hints.rectTransform, new Vector2(1f, 0f), new Vector2(1300f, 40f), new Vector2(-90f, 60f));

            // ---------- The four pages ----------
            var firstControls = new UnityEngine.UI.Selectable[4];
            var pageRoots = new GameObject[4];

            // Graphics
            RectTransform graphics = KitScrollPage(kit, "Graphics Page", pages, 6f, out ScrollRect graphicsScroll);
            pageRoots[0] = graphicsScroll.gameObject;
            int row = 0;
            KitSection(kit, graphics, MatchText.SettingsSectionDisplay);
            StepperControl windowMode = AddStepper(kit, graphics, ref row, MatchText.WindowMode, "SettingsHelpWindowMode");
            ListPickerControl resolution = AddListPicker(kit, graphics, ref row, MatchText.Resolution, "SettingsHelpResolution");
            SwitchControl vsync = AddSwitch(kit, graphics, ref row, MatchText.VSync, "SettingsHelpVSync");
            RectTransform maxFpsRowRect = KitRow(kit, graphics, MatchText.MaxFps, row++, out RectTransform maxFpsHost);
            var maxFpsGroup = maxFpsRowRect.gameObject.AddComponent<CanvasGroup>();
            BarSlider maxFps = KitBarSlider(kit, maxFpsRowRect, maxFpsHost, "SettingsHelpMaxFps", Core.SettingsPages.MinFps, Core.SettingsPages.UnlimitedPosition, wholeNumbers: true);
            BarSlider brightness = AddSlider(kit, graphics, ref row, MatchText.Brightness, "SettingsHelpBrightness", Core.GraphicsPresets.MinBrightness, Core.GraphicsPresets.MaxBrightness);
            BarSlider uiScale = AddSlider(kit, graphics, ref row, MatchText.UiScale, "SettingsHelpUiScale", 0.8f, 1.2f);
            SwitchControl showFps = AddSwitch(kit, graphics, ref row, MatchText.ShowFps, "SettingsHelpShowFps");
            row = 0;
            KitSection(kit, graphics, MatchText.SettingsSectionQuality);
            StepperControl qualityPreset = AddStepper(kit, graphics, ref row, MatchText.QualityPreset, "SettingsHelpPreset");
            StepperControl shadowQuality = AddStepper(kit, graphics, ref row, MatchText.ShadowQuality, "SettingsHelpShadows");
            StepperControl antiAliasing = AddStepper(kit, graphics, ref row, MatchText.AntiAliasing, "SettingsHelpAntiAliasing");
            BarSlider renderScale = AddSlider(kit, graphics, ref row, MatchText.RenderScale, "SettingsHelpRenderScale", Core.GraphicsPresets.MinRenderScale, Core.GraphicsPresets.MaxRenderScale);
            firstControls[0] = windowMode;

            // Audio
            RectTransform audio = KitScrollPage(kit, "Audio Page", pages, 6f, out ScrollRect audioScroll);
            pageRoots[1] = audioScroll.gameObject;
            row = 0;
            BarSlider master = AddSlider(kit, audio, ref row, MatchText.MasterVolume, "SettingsHelpMasterVolume", 0f, 1f);
            BarSlider music = AddSlider(kit, audio, ref row, MatchText.MusicVolume, "SettingsHelpMusicVolume", 0f, 1f);
            BarSlider effects = AddSlider(kit, audio, ref row, MatchText.EffectsVolume, "SettingsHelpEffectsVolume", 0f, 1f);
            BarSlider ui = AddSlider(kit, audio, ref row, MatchText.UiVolume, "SettingsHelpUiVolume", 0f, 1f);
            firstControls[1] = master;

            // Controls
            RectTransform controls = KitScrollPage(kit, "Controls Page", pages, 6f, out ScrollRect controlsScroll);
            pageRoots[2] = controlsScroll.gameObject;
            row = 0;
            BarSlider mouse = AddSlider(kit, controls, ref row, MatchText.MouseSensitivity, "SettingsHelpMouseSensitivity", 0.25f, 3f);
            BarSlider stick = AddSlider(kit, controls, ref row, MatchText.StickSensitivity, "SettingsHelpStickSensitivity", 0.25f, 3f);
            SwitchControl invertY = AddSwitch(kit, controls, ref row, MatchText.InvertY, "SettingsHelpInvertY");
            firstControls[2] = mouse;
            AddControlsList(kit, controls);

            // Gameplay
            RectTransform gameplay = KitScrollPage(kit, "Gameplay Page", pages, 6f, out ScrollRect gameplayScroll);
            pageRoots[3] = gameplayScroll.gameObject;
            row = 0;
            ListPickerControl language = AddListPicker(kit, gameplay, ref row, MatchText.Language, "SettingsHelpLanguage");
            SwitchControl shake = AddSwitch(kit, gameplay, ref row, MatchText.ScreenShakeOption, "SettingsHelpScreenShake");
            BarSlider fov = AddSlider(kit, gameplay, ref row, MatchText.FirstPersonFov, "SettingsHelpFieldOfView", 60f, 100f, wholeNumbers: true);
            firstControls[3] = language;

            // The list that the Resolution and Language rows open, over the pages and under the reset confirmation.
            ListPickerPopup picker = KitPickerPopup(kit, dim.transform);
            Wire(resolution, ("popup", picker));
            Wire(language, ("popup", picker));

            // ---------- "Reset this page?" ----------
            Image confirmDim = CreateImage("Reset Confirmation", dim.transform, new Color(0f, 0f, 0f, 0.62f));
            Stretch(confirmDim.rectTransform);
            Image confirmFrame = KitPanel("Frame", confirmDim.transform, style.panelBorder);
            confirmFrame.rectTransform.anchorMin = confirmFrame.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            confirmFrame.rectTransform.sizeDelta = new Vector2(840f, 330f);
            Image confirmBody = KitPanel("Box", confirmFrame.transform, style.panel);
            Stretch(confirmBody.rectTransform, 5f);
            TMP_Text confirmText = KitText(kit, "Message", confirmBody.transform, MatchText.SettingsResetConfirm, 34f, style.text, TextAlignmentOptions.Center);
            Place(confirmText.rectTransform, Vector2.zero, Vector2.one, 40f, 130f, 40f, 30f);
            GlowButton yes = KitButton(kit, "Reset", confirmBody.transform, MatchText.SettingsResetAction, highlight: true, fontSize: 30f);
            Corner(yes.targetGraphic.rectTransform, new Vector2(0.5f, 0f), new Vector2(300f, 70f), new Vector2(-170f, 44f));
            GlowButton no = KitButton(kit, "Cancel", confirmBody.transform, MatchText.Cancel, highlight: false, fontSize: 30f);
            Corner(no.targetGraphic.rectTransform, new Vector2(0.5f, 0f), new Vector2(300f, 70f), new Vector2(170f, 44f));
            AddFocusRoot(confirmDim.gameObject, 36, modal: true, first: no, cancel: no);

            Wire(panel, ("openButton", openButton), ("root", dim.gameObject), ("style", style), ("backButton", back), ("resetButton", reset),
                ("pageTitle", pageTitle), ("helpText", help),
                ("confirmRoot", confirmDim.gameObject), ("confirmText", confirmText), ("confirmYes", yes), ("confirmNo", no),
                ("windowMode", windowMode), ("resolution", resolution), ("vsync", vsync), ("maxFps", maxFps), ("maxFpsRow", maxFpsGroup),
                ("uiScale", uiScale), ("showFps", showFps), ("brightness", brightness), ("qualityPreset", qualityPreset),
                ("shadowQuality", shadowQuality), ("antiAliasing", antiAliasing), ("renderScale", renderScale),
                ("masterVolume", master), ("musicVolume", music), ("effectsVolume", effects), ("uiVolume", ui),
                ("mouseSensitivity", mouse), ("stickSensitivity", stick), ("invertY", invertY),
                ("language", language), ("picker", picker), ("screenShake", shake), ("firstPersonFov", fov));
            WireArray(panel, "pageButtons", pageButtons);
            WireArray(panel, "pageRoots", pageRoots);
            WireArray(panel, "firstControls", firstControls);
            AddFocusRoot(dim.gameObject, 35, modal: true, first: pageButtons[0], cancel: back);
            return panel;
        }

        /// <summary>Anchors a fixed-size rect to a corner or edge of its parent (the anchor is also the pivot).</summary>
        private static void Corner(RectTransform rect, Vector2 anchor, Vector2 size, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        /// <summary>A line of the page list: plain text that becomes an accent box while its page is open.</summary>
        private static PageListButton KitPageButton(Kit kit, Transform list, string label)
        {
            Image box = KitPanel(label, list, Color.clear, raycastTarget: true);
            Size(box.rectTransform, height: 80f);
            var button = box.gameObject.AddComponent<PageListButton>();
            button.targetGraphic = box;
            button.transition = UnityEngine.UI.Selectable.Transition.None;
            TMP_Text text = KitText(kit, "Label", box.transform, label, kit.Style.pageFontSize, kit.Style.text, TextAlignmentOptions.MidlineLeft, outlined: true);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            Place(text.rectTransform, Vector2.zero, Vector2.one, 26f, 0f, 10f, 0f);
            Wire(button, ("box", box), ("label", text), ("style", kit.Style));
            box.gameObject.AddComponent<ButtonSound>();
            return button;
        }

        private static StepperControl AddStepper(Kit kit, Transform page, ref int row, string label, string helpKey)
        {
            RectTransform rowRect = KitRow(kit, page, label, row++, out RectTransform host);
            return KitStepper(kit, rowRect, host, helpKey);
        }

        /// <summary>
        /// The "what do I press" list under the Controls sliders: inactive templates (group heading, column titles, row with a keyboard and a
        /// gamepad cell, key cap) that <see cref="ControlsListView"/> fills from the input actions.
        /// </summary>
        private static void AddControlsList(Kit kit, RectTransform page)
        {
            SettingsStyle style = kit.Style;
            const float keyboardX = 440f;
            const float gamepadX = 860f;

            TMP_Text group = KitText(kit, "Group Template", page, "-", style.rowFontSize - 2f, style.accent, TextAlignmentOptions.BottomLeft);
            group.textWrappingMode = TextWrappingModes.NoWrap;
            Size(group, height: 56f);
            group.margin = new Vector4(26f, 0f, 0f, 4f);

            RectTransform columns = CreateRect("Columns Template", page);
            Size(columns, height: 40f);
            TMP_Text keyboardHeader = KitText(kit, "Keyboard Header", columns, "-", 22f, style.mutedText, TextAlignmentOptions.MidlineLeft);
            Corner(keyboardHeader.rectTransform, new Vector2(0f, 0.5f), new Vector2(400f, 40f), new Vector2(keyboardX, 0f));
            TMP_Text gamepadHeader = KitText(kit, "Gamepad Header", columns, "-", 22f, style.mutedText, TextAlignmentOptions.MidlineLeft);
            Corner(gamepadHeader.rectTransform, new Vector2(0f, 0.5f), new Vector2(300f, 40f), new Vector2(gamepadX, 0f));

            Image row = KitPanel("Row Template", page, style.rowA);
            Size(row, height: style.rowHeight);
            TMP_Text label = KitText(kit, "Label", row.transform, "-", style.rowFontSize, style.text, TextAlignmentOptions.MidlineLeft);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            Corner(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(keyboardX - 40f, style.rowHeight), new Vector2(26f, 0f));
            KeyCell(row.transform, "Keyboard", keyboardX, 400f, style.rowHeight);
            KeyCell(row.transform, "Gamepad", gamepadX, 300f, style.rowHeight);

            Image cap = KitPanel("Cap Template", page, style.controlBack);
            AddHorizontalLayout(cap.gameObject, 0, 0f, TextAnchor.MiddleCenter).padding = new RectOffset(14, 14, 2, 2);
            TMP_Text capText = KitText(kit, "Text", cap.transform, "-", style.rowFontSize - 6f, style.text, TextAlignmentOptions.Center);
            capText.textWrappingMode = TextWrappingModes.NoWrap;
            Size(capText, height: 36f);

            var view = page.gameObject.AddComponent<ControlsListView>();
            Wire(view, ("actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath)), ("style", style), ("groupTemplate", group),
                ("columnsTemplate", columns.gameObject), ("rowTemplate", row.gameObject), ("capTemplate", cap.gameObject));
        }

        /// <summary>A strip inside a row that holds the key caps of one column, side by side.</summary>
        private static void KeyCell(Transform row, string name, float x, float width, float height)
        {
            RectTransform cell = CreateRect(name, row);
            Corner(cell, new Vector2(0f, 0.5f), new Vector2(width, height - 16f), new Vector2(x, 0f));
            HorizontalLayoutGroup layout = AddHorizontalLayout(cell.gameObject, 0, 8f, TextAnchor.MiddleLeft);
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static ListPickerControl AddListPicker(Kit kit, Transform page, ref int row, string label, string helpKey)
        {
            RectTransform rowRect = KitRow(kit, page, label, row++, out RectTransform host);
            return KitListPicker(kit, rowRect, host, helpKey);
        }

        private static SwitchControl AddSwitch(Kit kit, Transform page, ref int row, string label, string helpKey)
        {
            RectTransform rowRect = KitRow(kit, page, label, row++, out RectTransform host);
            return KitSwitch(kit, rowRect, host, helpKey);
        }

        private static BarSlider AddSlider(Kit kit, Transform page, ref int row, string label, string helpKey, float min, float max, bool wholeNumbers = false,
            float controlWidth = 0f)
        {
            RectTransform rowRect = KitRow(kit, page, label, row++, out RectTransform host, controlWidth);
            return KitBarSlider(kit, rowRect, host, helpKey, min, max, wholeNumbers);
        }
    }
}
