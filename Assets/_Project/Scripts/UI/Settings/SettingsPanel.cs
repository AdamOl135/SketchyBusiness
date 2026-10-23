using System;
using System.Collections.Generic;
using Scrubble.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The player's own settings (menu and in-game): Audio, Controls, Display and Accessibility. Changes apply live
    /// so the player hears and sees them straight away, and are saved to <see cref="PlayerSettingsStore"/> on Close.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        private static readonly FullScreenMode[] WindowModes =
            { FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed };

        [SerializeField] private Button openButton;
        [SerializeField] private GameObject root;
        [SerializeField] private Button closeButton;

        [Header("Audio")]
        [SerializeField] private Slider masterVolume;
        [SerializeField] private Slider musicVolume;
        [SerializeField] private Slider effectsVolume;
        [SerializeField] private Slider uiVolume;

        [Header("Controls")]
        [SerializeField] private Slider mouseSensitivity;
        [SerializeField] private Toggle invertY;
        [SerializeField] private Slider stickSensitivity;
        [SerializeField] private Slider firstPersonFov;

        [Header("Display")]
        [SerializeField] private TMP_Dropdown windowMode;
        [SerializeField] private TMP_Dropdown resolution;
        [SerializeField] private Toggle vsync;
        [SerializeField] private Toggle unlimitedFps;
        [SerializeField] private Slider frameRateLimit;
        [SerializeField] private TMP_Dropdown quality;
        [SerializeField] private Slider uiScale;

        [Header("Accessibility")]
        [SerializeField] private Toggle screenShake;
        [SerializeField] private Toggle showFps;

        private readonly List<Vector2Int> resolutions = new();
        private PlayerSettings working;

        private void Start()
        {
            root.SetActive(false);
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);

            BindSlider(masterVolume, (s, v) => s.MasterVolume = v);
            BindSlider(musicVolume, (s, v) => s.MusicVolume = v);
            BindSlider(effectsVolume, (s, v) => s.EffectsVolume = v);
            BindSlider(uiVolume, (s, v) => s.UiVolume = v);
            BindSlider(mouseSensitivity, (s, v) => s.MouseSensitivity = v);
            BindSlider(stickSensitivity, (s, v) => s.StickSensitivity = v);
            BindSlider(uiScale, (s, v) => s.UiScale = v);
            BindSlider(firstPersonFov, (s, v) => s.FirstPersonFov = v);
            BindSlider(frameRateLimit, (s, v) => s.FrameRateLimit = Mathf.RoundToInt(v));
            BindToggle(invertY, (s, v) => s.InvertY = v);
            BindToggle(vsync, (s, v) =>
            {
                s.VSync = v;
                RefreshFrameRateControls(s);
            });
            BindToggle(unlimitedFps, (s, v) =>
            {
                s.UnlimitedFps = v;
                RefreshFrameRateControls(s);
            });
            BindToggle(screenShake, (s, v) => s.ScreenShake = v);
            BindToggle(showFps, (s, v) => s.ShowFps = v);
            windowMode.onValueChanged.AddListener(i => Change(s => s.WindowMode = WindowModes[Mathf.Clamp(i, 0, WindowModes.Length - 1)]));
            resolution.onValueChanged.AddListener(i => Change(s =>
            {
                Vector2Int size = i > 0 && i <= resolutions.Count ? resolutions[i - 1] : Vector2Int.zero;
                s.ResolutionWidth = size.x;
                s.ResolutionHeight = size.y;
            }));
            quality.onValueChanged.AddListener(i => Change(s => s.QualityLevel = i - 1));
            FillOptions();
        }

        public void Open()
        {
            working = PlayerSettingsStore.Current.Clone();
            Show(working);
            root.SetActive(true);
        }

        public void Close()
        {
            root.SetActive(false);
            PlayerSettingsStore.SaveCurrent();
        }

        private void Show(PlayerSettings settings)
        {
            masterVolume.SetValueWithoutNotify(settings.MasterVolume);
            musicVolume.SetValueWithoutNotify(settings.MusicVolume);
            effectsVolume.SetValueWithoutNotify(settings.EffectsVolume);
            uiVolume.SetValueWithoutNotify(settings.UiVolume);
            mouseSensitivity.SetValueWithoutNotify(settings.MouseSensitivity);
            stickSensitivity.SetValueWithoutNotify(settings.StickSensitivity);
            uiScale.SetValueWithoutNotify(settings.UiScale);
            firstPersonFov.SetValueWithoutNotify(settings.FirstPersonFov);
            frameRateLimit.SetValueWithoutNotify(settings.FrameRateLimit);
            RefreshFrameRateControls(settings);
            unlimitedFps.interactable = !settings.VSync;
            unlimitedFps.SetIsOnWithoutNotify(settings.UnlimitedFps);
            invertY.SetIsOnWithoutNotify(settings.InvertY);
            vsync.SetIsOnWithoutNotify(settings.VSync);
            screenShake.SetIsOnWithoutNotify(settings.ScreenShake);
            showFps.SetIsOnWithoutNotify(settings.ShowFps);
            windowMode.SetValueWithoutNotify(Mathf.Max(0, Array.IndexOf(WindowModes, settings.WindowMode)));
            resolution.SetValueWithoutNotify(Mathf.Max(0, resolutions.IndexOf(new Vector2Int(settings.ResolutionWidth, settings.ResolutionHeight)) + 1));
            quality.SetValueWithoutNotify(Mathf.Clamp(settings.QualityLevel + 1, 0, quality.options.Count - 1));
            foreach (Slider slider in new[] { masterVolume, musicVolume, effectsVolume, uiVolume, mouseSensitivity, stickSensitivity, uiScale, firstPersonFov, frameRateLimit })
                UpdateValueLabel(slider);
        }

        private void FillOptions()
        {
            windowMode.ClearOptions();
            windowMode.AddOptions(new List<string> { MatchText.WindowBorderless, MatchText.WindowFullscreen, MatchText.WindowWindowed });

            resolutions.Clear();
            foreach (Resolution option in Screen.resolutions)
            {
                var size = new Vector2Int(option.width, option.height);
                if (!resolutions.Contains(size))
                    resolutions.Add(size);
            }
            resolutions.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y));
            var resolutionLabels = new List<string> { MatchText.NativeResolution };
            foreach (Vector2Int size in resolutions)
                resolutionLabels.Add($"{size.x} × {size.y}");
            resolution.ClearOptions();
            resolution.AddOptions(resolutionLabels);

            var qualityLabels = new List<string> { MatchText.DefaultQuality };
            qualityLabels.AddRange(QualitySettings.names);
            quality.ClearOptions();
            quality.AddOptions(qualityLabels);
        }

        private void BindSlider(Slider slider, Action<PlayerSettings, float> set)
        {
            slider.onValueChanged.AddListener(value =>
            {
                UpdateValueLabel(slider);
                Change(s => set(s, value));
            });
        }

        /// <summary>The cap slider only matters when neither VSync (the monitor decides) nor Unlimited is on.</summary>
        private void RefreshFrameRateControls(PlayerSettings settings)
        {
            frameRateLimit.interactable = !settings.VSync && !settings.UnlimitedFps;
            unlimitedFps.interactable = !settings.VSync;
        }

        private void BindToggle(Toggle toggle, Action<PlayerSettings, bool> set) =>
            toggle.onValueChanged.AddListener(value => Change(s => set(s, value)));

        private void Change(Action<PlayerSettings> change)
        {
            if (working == null)
                return;
            change(working);
            PlayerSettingsStore.Apply(working, persist: false);
        }

        /// <summary>Sliders show their value in a sibling text named "Value" (percent for 0..1 ranges, otherwise ×N).</summary>
        private static void UpdateValueLabel(Slider slider)
        {
            Transform label = slider.transform.parent.Find("Value");
            if (label == null || !label.TryGetComponent(out TMP_Text text))
                return;
            text.text = slider.wholeNumbers
                ? (slider.maxValue > 200f ? Loc.Format("FpsValue", Mathf.RoundToInt(slider.value)) : Loc.Format("DegreesValue", Mathf.RoundToInt(slider.value)))
                : slider.maxValue <= 1f ? $"{Mathf.RoundToInt(slider.value * 100f)}%" : $"×{slider.value:0.00}";
        }
    }
}
