using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The player's own settings (main menu, pause menu, lobby): a full-screen page list on the left (Graphics, Audio, Controls,
    /// Gameplay) and the opened page on the right. Changes apply live so the player sees and hears them at once, and are saved when the
    /// screen closes. Each page has a "reset page to defaults" button; a one-line help explains the setting being pointed at.
    /// Q / E and LB / RB change page, Esc and B go back.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        private static readonly FullScreenMode[] WindowModes =
            { FullScreenMode.FullScreenWindow, FullScreenMode.ExclusiveFullScreen, FullScreenMode.Windowed };

        private static readonly string[] PageKeys = { "SettingsPageGraphics", "SettingsPageAudio", "SettingsPageControls", "SettingsPageGameplay" };

        /// <summary>A settings screen is open (the pause menu leaves Esc to it).</summary>
        public static bool IsOpen { get; private set; }

        private static int closedFrame = -1;

        /// <summary>The screen was closed earlier in this frame (so the same Esc press must not also close the pause menu).</summary>
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        [SerializeField] private Button openButton;
        [SerializeField] private GameObject root;
        [SerializeField] private SettingsStyle style;
        [SerializeField] private Button backButton;
        [SerializeField] private Button resetButton;
        [SerializeField] private TMP_Text pageTitle;
        [SerializeField] private TMP_Text helpText;
        [Tooltip("Screens drawn behind this one that are hidden while it is open (the main menu's home screen).")]
        [SerializeField] private CanvasGroup[] hideWhileOpen;

        [Header("Pages (same order as the SettingsPage enum)")]
        [SerializeField] private PageListButton[] pageButtons;
        [SerializeField] private GameObject[] pageRoots;
        [Tooltip("The control the controller lands on when a page is opened.")]
        [SerializeField] private Selectable[] firstControls;

        [Header("Reset confirmation")]
        [SerializeField] private GameObject confirmRoot;
        [SerializeField] private TMP_Text confirmText;
        [SerializeField] private Button confirmYes;
        [SerializeField] private Button confirmNo;

        [Header("Graphics")]
        [SerializeField] private StepperControl windowMode;
        [SerializeField] private StepperControl resolution;
        [SerializeField] private SwitchControl vsync;
        [SerializeField] private BarSlider maxFps;
        [SerializeField] private CanvasGroup maxFpsRow;
        [SerializeField] private BarSlider uiScale;
        [SerializeField] private SwitchControl showFps;
        [SerializeField] private StepperControl quality;

        [Header("Audio")]
        [SerializeField] private BarSlider masterVolume;
        [SerializeField] private BarSlider musicVolume;
        [SerializeField] private BarSlider effectsVolume;
        [SerializeField] private BarSlider uiVolume;

        [Header("Controls")]
        [SerializeField] private BarSlider mouseSensitivity;
        [SerializeField] private BarSlider stickSensitivity;
        [SerializeField] private SwitchControl invertY;

        [Header("Gameplay")]
        [SerializeField] private SwitchControl screenShake;
        [SerializeField] private BarSlider firstPersonFov;

        private readonly List<Vector2Int> resolutions = new();
        private PlayerSettings working;
        private SettingsPage page;

        private void OnEnable() => SettingFocus.Focused += ShowHelp;

        private void OnDisable()
        {
            SettingFocus.Focused -= ShowHelp;
            if (root != null && root.activeSelf)
            {
                IsOpen = false;
                SetBehindHidden(false);
            }
        }

        private void Start()
        {
            root.SetActive(false);
            confirmRoot.SetActive(false);
            if (openButton != null)
                openButton.onClick.AddListener(Open);
            backButton.onClick.AddListener(Close);
            resetButton.onClick.AddListener(AskReset);
            confirmYes.onClick.AddListener(ConfirmReset);
            confirmNo.onClick.AddListener(HideConfirm);
            for (int i = 0; i < pageButtons.Length; i++)
            {
                var target = (SettingsPage)i;
                pageButtons[i].onClick.AddListener(() => ShowPage(target));
            }

            BindSlider(masterVolume, Percent, (s, v) => s.MasterVolume = v);
            BindSlider(musicVolume, Percent, (s, v) => s.MusicVolume = v);
            BindSlider(effectsVolume, Percent, (s, v) => s.EffectsVolume = v);
            BindSlider(uiVolume, Percent, (s, v) => s.UiVolume = v);
            BindSlider(mouseSensitivity, Multiplier, (s, v) => s.MouseSensitivity = v);
            BindSlider(stickSensitivity, Multiplier, (s, v) => s.StickSensitivity = v);
            BindSlider(uiScale, Percent, (s, v) => s.UiScale = v);
            BindSlider(firstPersonFov, v => Loc.Format("DegreesValue", Mathf.RoundToInt(v)), (s, v) => s.FirstPersonFov = v);
            BindSlider(maxFps, MaxFpsText, (s, v) => SettingsPages.SetMaxFpsPosition(s, Mathf.RoundToInt(v)));
            BindSwitch(invertY, (s, v) => s.InvertY = v);
            BindSwitch(screenShake, (s, v) => s.ScreenShake = v);
            BindSwitch(showFps, (s, v) => s.ShowFps = v);
            BindSwitch(vsync, (s, v) =>
            {
                s.VSync = v;
                RefreshMaxFps(s);
            });
            windowMode.Changed += i => Change(s => s.WindowMode = WindowModes[Mathf.Clamp(i, 0, WindowModes.Length - 1)]);
            resolution.Changed += i => Change(s =>
            {
                Vector2Int size = i > 0 && i <= resolutions.Count ? resolutions[i - 1] : Vector2Int.zero;
                s.ResolutionWidth = size.x;
                s.ResolutionHeight = size.y;
            });
            quality.Changed += i => Change(s => s.QualityLevel = i - 1);

            // The volume sliders let you hear the level when you let go of them.
            masterVolume.Released += () => PlaySample(Sfx.PickUp);
            effectsVolume.Released += () => PlaySample(Sfx.PickUp);
            uiVolume.Released += () => PlaySample(Sfx.UiClick);
            FillOptions();
        }

        public void Open()
        {
            working = PlayerSettingsStore.Current.Clone();
            Show(working);
            confirmRoot.SetActive(false);
            root.SetActive(true);
            IsOpen = true;
            SetBehindHidden(true);
            ShowPage(SettingsPage.Graphics);
        }

        public void Close()
        {
            confirmRoot.SetActive(false);
            root.SetActive(false);
            IsOpen = false;
            SetBehindHidden(false);
            closedFrame = Time.frameCount;
            PlayerSettingsStore.SaveCurrent();
        }

        private void SetBehindHidden(bool hidden)
        {
            if (hideWhileOpen == null)
                return;
            foreach (CanvasGroup group in hideWhileOpen)
            {
                if (group == null)
                    continue;
                group.alpha = hidden ? 0f : 1f;
                group.interactable = !hidden;
                group.blocksRaycasts = !hidden;
            }
        }

        private void Update()
        {
            if (!root.activeSelf)
                return;

            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;

            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (confirmRoot.activeSelf)
                    HideConfirm();
                else
                    Close();
                return;
            }
            if (confirmRoot.activeSelf)
                return;

            int step = 0;
            if (keyboard != null)
                step = keyboard.eKey.wasPressedThisFrame ? 1 : keyboard.qKey.wasPressedThisFrame ? -1 : 0;
            if (pad != null)
                step = pad.rightShoulder.wasPressedThisFrame ? 1 : pad.leftShoulder.wasPressedThisFrame ? -1 : step;
            if (step == 0)
                return;

            ShowPage(SettingsPages.Step(page, step));
            if (InputPrompts.UsingGamepad && EventSystem.current != null && firstControls[(int)page] != null)
                EventSystem.current.SetSelectedGameObject(firstControls[(int)page].gameObject);
        }

        // ---------- Pages ----------

        private void ShowPage(SettingsPage target)
        {
            page = target;
            for (int i = 0; i < pageRoots.Length; i++)
            {
                bool open = i == (int)page;
                pageRoots[i].SetActive(open);
                pageButtons[i].SetCurrent(open);
            }
            pageTitle.text = Loc.Get(PageKeys[(int)page]);
            helpText.text = Loc.Get("SettingsHelpDefault");

            ScrollRect scroll = pageRoots[(int)page].GetComponentInChildren<ScrollRect>();
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;
        }

        private void ShowHelp(string key)
        {
            if (root == null || !root.activeSelf)
                return;
            helpText.text = string.IsNullOrEmpty(key) ? Loc.Get("SettingsHelpDefault") : Loc.Get(key);
        }

        // ---------- Reset ----------

        private void AskReset()
        {
            confirmText.text = Loc.Format("SettingsResetConfirm", pageTitle.text);
            confirmRoot.SetActive(true);
        }

        private void HideConfirm()
        {
            confirmRoot.SetActive(false);
            // Back to the page: the controller's selection was on a button that is gone now.
            if (InputPrompts.UsingGamepad && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resetButton.gameObject);
        }

        private void ConfirmReset()
        {
            working = SettingsPages.Reset(working, page);
            PlayerSettingsStore.Apply(working, persist: false);
            Show(working);
            HideConfirm();
        }

        // ---------- Showing and changing values ----------

        private void Show(PlayerSettings settings)
        {
            SetSlider(masterVolume, settings.MasterVolume);
            SetSlider(musicVolume, settings.MusicVolume);
            SetSlider(effectsVolume, settings.EffectsVolume);
            SetSlider(uiVolume, settings.UiVolume);
            SetSlider(mouseSensitivity, settings.MouseSensitivity);
            SetSlider(stickSensitivity, settings.StickSensitivity);
            SetSlider(uiScale, settings.UiScale);
            SetSlider(firstPersonFov, settings.FirstPersonFov);
            SetSlider(maxFps, SettingsPages.MaxFpsPosition(settings));
            invertY.SetValueWithoutNotify(settings.InvertY);
            screenShake.SetValueWithoutNotify(settings.ScreenShake);
            showFps.SetValueWithoutNotify(settings.ShowFps);
            vsync.SetValueWithoutNotify(settings.VSync);
            RefreshMaxFps(settings);
            windowMode.SetValueWithoutNotify(Mathf.Max(0, Array.IndexOf(WindowModes, settings.WindowMode)));
            resolution.SetValueWithoutNotify(Mathf.Max(0, resolutions.IndexOf(new Vector2Int(settings.ResolutionWidth, settings.ResolutionHeight)) + 1));
            quality.SetValueWithoutNotify(Mathf.Clamp(settings.QualityLevel + 1, 0, Mathf.Max(0, quality.OptionCount - 1)));
        }

        private void FillOptions()
        {
            windowMode.SetOptions(new[] { MatchText.WindowBorderless, MatchText.WindowFullscreen, MatchText.WindowWindowed }, 0);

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
            resolution.SetOptions(resolutionLabels, 0);

            var qualityLabels = new List<string> { MatchText.DefaultQuality };
            qualityLabels.AddRange(QualitySettings.names);
            quality.SetOptions(qualityLabels, 0);
        }

        private void BindSlider(BarSlider slider, Func<float, string> format, Action<PlayerSettings, float> set)
        {
            slider.SetFormat(format);
            slider.onValueChanged.AddListener(value => Change(s => set(s, value)));
        }

        private void BindSwitch(SwitchControl control, Action<PlayerSettings, bool> set) =>
            control.Changed += value => Change(s => set(s, value));

        private static void SetSlider(BarSlider slider, float value)
        {
            slider.SetValueWithoutNotify(value);
            slider.RefreshText();
        }

        /// <summary>The Max FPS slider only matters when VSync is off (with VSync the monitor decides).</summary>
        private void RefreshMaxFps(PlayerSettings settings)
        {
            bool adjustable = SettingsPages.MaxFpsAdjustable(settings);
            maxFps.interactable = adjustable;
            maxFpsRow.alpha = adjustable ? 1f : style.greyedOutAlpha;
        }

        private void Change(Action<PlayerSettings> change)
        {
            if (working == null)
                return;
            change(working);
            PlayerSettingsStore.Apply(working, persist: false);
        }

        private static void PlaySample(Sfx sfx)
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(sfx, 0.8f);
        }

        private static string Percent(float value) => $"{Mathf.RoundToInt(value * 100f)}%";

        private static string Multiplier(float value) => $"×{value:0.00}";

        private static string MaxFpsText(float value) =>
            Mathf.RoundToInt(value) >= SettingsPages.UnlimitedPosition ? Loc.Get("SettingsUnlimited") : Loc.Format("FpsValue", Mathf.RoundToInt(value));
    }
}
