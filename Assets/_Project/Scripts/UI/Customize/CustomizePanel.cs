using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Networking;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Avatar customisation (main menu and lobby): any RGB colour through R/G/B sliders or a hex code, quick presets,
    /// and an accessory, with a 3D preview that turns by itself and can be turned by hand (drag or right stick; the Spin button restarts it). Done saves to <see cref="PlayerSettingsStore"/>; in a match the
    /// match controller forwards the new look to the host.
    /// </summary>
    public sealed class CustomizePanel : MonoBehaviour
    {
        [SerializeField] private Button[] openButtons;
        [SerializeField] private GameObject root;
        [SerializeField] private AvatarPreview preview;
        [SerializeField] private RawImage previewImage;
        [SerializeField] private AccessoryCatalog catalog;
        [Tooltip("Makes the preview turn by itself again after it was turned by hand.")]
        [SerializeField] private Button spinButton;

        [Header("Colour")]
        [SerializeField] private Slider redSlider;
        [SerializeField] private Slider greenSlider;
        [SerializeField] private Slider blueSlider;
        [SerializeField] private TMP_Text redValue;
        [SerializeField] private TMP_Text greenValue;
        [SerializeField] private TMP_Text blueValue;
        [SerializeField] private TMP_InputField hexField;
        [SerializeField] private Image swatch;
        [Tooltip("Inactive template; one copy per preset colour.")]
        [SerializeField] private Button presetTemplate;

        [Header("Accessory")]
        [Tooltip("Inactive template; one copy for 'None' plus one per catalog entry. Its first TMP_Text shows the name.")]
        [SerializeField] private Button accessoryTemplate;
        [SerializeField] private Color accessoryNormal = new(0.92f, 0.93f, 0.97f);
        [SerializeField] private Color accessorySelected = new(0.55f, 0.85f, 0.6f);

        [Header("Buttons")]
        [SerializeField] private Button doneButton;
        [SerializeField] private Button cancelButton;

        private readonly List<Button> accessoryButtons = new();
        private Color32 color;
        private byte accessory;
        private bool built;

        private void Start()
        {
            root.SetActive(false);
            foreach (Button button in openButtons)
            {
                if (button != null)
                    button.onClick.AddListener(Open);
            }
            spinButton.onClick.AddListener(preview.Spin);
            doneButton.onClick.AddListener(Save);
            cancelButton.onClick.AddListener(Close);
            redSlider.onValueChanged.AddListener(_ => SetFromSliders());
            greenSlider.onValueChanged.AddListener(_ => SetFromSliders());
            blueSlider.onValueChanged.AddListener(_ => SetFromSliders());
            hexField.onEndEdit.AddListener(SetFromHex);
            previewImage.texture = preview.Texture;
        }

        public void Open()
        {
            BuildButtons();
            RefreshAccessoryNames();
            PlayerAppearance saved = PlayerSettingsStore.Current.Appearance;
            color = saved.HasColor ? PlayerAppearance.Unpack(saved.ColorRgb) : (Color32)PlayerColors.For(LocalPlayerId());
            accessory = catalog.IsValid(saved.Accessory) ? saved.Accessory : (byte)0;
            root.SetActive(true);
            preview.ResetView();
            Refresh();
        }

        // The right stick turns the preview (the mouse drags it: see PreviewDrag).
        private void Update()
        {
            if (!root.activeSelf || Gamepad.current == null)
                return;

            float stick = Gamepad.current.rightStick.ReadValue().x;
            if (Mathf.Abs(stick) > 0.2f)
                preview.TurnWithStick(stick, Time.unscaledDeltaTime);
        }

        public void Close()
        {
            root.SetActive(false);
            preview.Hide();
        }

        private void Save()
        {
            PlayerSettings settings = PlayerSettingsStore.Current.Clone();
            settings.Appearance = new PlayerAppearance(color, accessory);
            PlayerSettingsStore.Apply(settings);
            Close();
        }

        private void SetFromSliders()
        {
            color = new Color32((byte)redSlider.value, (byte)greenSlider.value, (byte)blueSlider.value, 255);
            Refresh();
        }

        private void SetFromHex(string text)
        {
            if (PlayerAppearance.TryParseHex(text, out uint rgb))
                color = PlayerAppearance.Unpack(rgb);
            Refresh(); // Invalid input snaps back to the current colour.
        }

        private void SetPreset(Color32 preset)
        {
            color = preset;
            Refresh();
        }

        private void SetAccessory(byte index)
        {
            accessory = index;
            Refresh();
        }

        private void Refresh()
        {
            redSlider.SetValueWithoutNotify(color.r);
            greenSlider.SetValueWithoutNotify(color.g);
            blueSlider.SetValueWithoutNotify(color.b);
            redValue.text = color.r.ToString();
            greenValue.text = color.g.ToString();
            blueValue.text = color.b.ToString();
            hexField.SetTextWithoutNotify("#" + PlayerAppearance.ToHex(PlayerAppearance.Pack(color)));
            swatch.color = color;

            for (int i = 0; i < accessoryButtons.Count; i++)
                accessoryButtons[i].targetGraphic.color = i == accessory ? accessorySelected : accessoryNormal;

            preview.Show(color, accessory);
        }

        private void BuildButtons()
        {
            if (built)
                return;
            built = true;

            presetTemplate.gameObject.SetActive(false);
            foreach (Color32 preset in PlayerColors.Presets)
            {
                Button button = Instantiate(presetTemplate, presetTemplate.transform.parent);
                button.targetGraphic.color = preset;
                button.onClick.AddListener(() => SetPreset(preset));
                button.gameObject.SetActive(true);
            }

            accessoryTemplate.gameObject.SetActive(false);
            AddAccessoryButton(0, string.Empty);
            for (byte index = 1; index <= catalog.Count; index++)
                AddAccessoryButton(index, string.Empty);
        }

        /// <summary>Writes the accessory names in the current language (it may have been changed in Settings since the buttons were made).</summary>
        private void RefreshAccessoryNames()
        {
            for (int index = 0; index < accessoryButtons.Count; index++)
            {
                string name = MatchText.NoAccessory;
                if (index > 0 && catalog.TryGet((byte)index, out AccessoryCatalog.Entry entry))
                    name = Loc.GetOr("Accessory_" + entry.Id, entry.DisplayName);
                accessoryButtons[index].GetComponentInChildren<TMP_Text>().text = name;
            }
        }

        private void AddAccessoryButton(byte index, string label)
        {
            Button button = Instantiate(accessoryTemplate, accessoryTemplate.transform.parent);
            button.GetComponentInChildren<TMP_Text>().text = label;
            button.onClick.AddListener(() => SetAccessory(index));
            button.gameObject.SetActive(true);
            accessoryButtons.Add(button);
        }

        private static PlayerId LocalPlayerId()
        {
            SessionServices services = SessionServices.Instance;
            return services != null ? services.Identity.PlayerId : default;
        }
    }
}
