using Scrubble.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>The player's Settings dialog: Audio, Controls, Display and Accessibility in one scrolling list.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const float SettingRowHeight = 40f;

        /// <summary>The player's own settings dialog (menu and in-game), opened by <paramref name="openButton"/>.</summary>
        private static SettingsPanel CreateSettingsPanel(Transform parent, Button openButton)
        {
            RectTransform holder = CreateRect("Settings Panel", parent);
            Stretch(holder);
            var panel = holder.gameObject.AddComponent<SettingsPanel>();

            Image dim = CreateImage("Dim", holder, ThemeColor.Dim);
            Stretch(dim.rectTransform);
            Image box = CreatePanel("Box", dim.transform, ThemeColor.Overlay);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(720f, 680f);
            AddVerticalLayout(box.gameObject, 24, 10f);

            Size(CreateText("Title", box.transform, MatchText.Settings, 32f, FontStyles.Bold), height: 42f);
            RectTransform list = CreateScrollList("Settings List", box.transform, out ScrollRect scroll, 6f);
            Size(scroll, flexibleHeight: 1f);

            Section(list, MatchText.AudioSection);
            Slider master = SliderRow(list, MatchText.MasterVolume, 0f, 1f);
            Slider music = SliderRow(list, MatchText.MusicVolume, 0f, 1f);
            Slider effects = SliderRow(list, MatchText.EffectsVolume, 0f, 1f);
            Slider ui = SliderRow(list, MatchText.UiVolume, 0f, 1f);

            Section(list, MatchText.ControlsSection);
            Slider mouse = SliderRow(list, MatchText.MouseSensitivity, 0.25f, 3f);
            Slider fov = SliderRow(list, MatchText.FirstPersonFov, 60f, 100f, wholeNumbers: true);
            Toggle invert = ToggleRow(list, MatchText.InvertY);
            Slider stick = SliderRow(list, MatchText.StickSensitivity, 0.25f, 3f);

            Section(list, MatchText.DisplaySection);
            TMP_Dropdown window = DropdownRow(list, MatchText.WindowMode);
            TMP_Dropdown resolution = DropdownRow(list, MatchText.Resolution);
            Toggle vsync = ToggleRow(list, MatchText.VSync);
            Toggle unlimited = ToggleRow(list, MatchText.UnlimitedFps);
            Slider frameRate = SliderRow(list, MatchText.FrameRateLimit, 30f, 240f, wholeNumbers: true);
            Toggle fps = ToggleRow(list, MatchText.ShowFps);
            TMP_Dropdown quality = DropdownRow(list, MatchText.Quality);
            Slider scale = SliderRow(list, MatchText.UiScale, 0.8f, 1.2f);

            Section(list, MatchText.Accessibility);
            Toggle shake = ToggleRow(list, MatchText.ScreenShakeOption);

            RectTransform buttons = CreateRect("Buttons", box.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 0f, TextAnchor.MiddleCenter);
            Size(buttons, height: 52f);
            Button close = CreateTextButton("Close", buttons, MatchText.Close, Vector2.zero);
            Size(close, 200f, 48f);

            Wire(panel, ("openButton", openButton), ("root", dim.gameObject), ("closeButton", close),
                ("masterVolume", master), ("musicVolume", music), ("effectsVolume", effects), ("uiVolume", ui),
                ("mouseSensitivity", mouse), ("invertY", invert), ("stickSensitivity", stick),
                ("windowMode", window), ("resolution", resolution), ("vsync", vsync), ("frameRateLimit", frameRate), ("firstPersonFov", fov), ("quality", quality), ("uiScale", scale),
                ("screenShake", shake), ("showFps", fps), ("unlimitedFps", unlimited));
            AddFocusRoot(dim.gameObject, 30, modal: true, first: master, cancel: close);
            return panel;
        }

        private static void Section(Transform list, string title)
        {
            TMP_Text header = CreateText(title, list, title, 22f, FontStyles.Bold);
            header.color = Tint(ThemeColor.Accent);
            Size(header, height: 34f);
        }

        /// <summary>Label, slider and a "Value" text the panel keeps up to date.</summary>
        private static Slider SliderRow(Transform list, string label, float min, float max, bool wholeNumbers = false)
        {
            RectTransform row = SettingRow(list, label);
            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources { standard = UiSprite, background = BackgroundSprite, knob = KnobSprite });
            sliderObject.name = "Slider";
            sliderObject.transform.SetParent(row, false);
            var slider = sliderObject.GetComponent<Slider>();
            Highlight(slider);
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.fillRect.GetComponent<Image>().color = Tint(ThemeColor.Accent);
            Size(slider, height: 22f, flexibleWidth: 1f);
            TMP_Text value = CreateText("Value", row, string.Empty, 17f, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            Size(value, 64f, SettingRowHeight - 4f);
            return slider;
        }

        private static Toggle ToggleRow(Transform list, string label)
        {
            Toggle toggle = CreateToggle(label, list, label);
            Size(toggle, height: SettingRowHeight);
            return toggle;
        }

        private static TMP_Dropdown DropdownRow(Transform list, string label)
        {
            RectTransform row = SettingRow(list, label);
            TMP_Dropdown dropdown = CreateDropdown("Dropdown", row);
            Size(dropdown, height: 34f, flexibleWidth: 1f);
            return dropdown;
        }

        private static RectTransform SettingRow(Transform list, string label)
        {
            RectTransform row = CreateRect(label, list);
            AddHorizontalLayout(row.gameObject, 0, 14f);
            Size(row, height: SettingRowHeight);
            Size(CreateText("Label", row, label, 18f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft), 230f, SettingRowHeight - 4f);
            return row;
        }
    }
}
