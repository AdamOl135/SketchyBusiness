using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Game;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    public static partial class ScrubbleSceneBuilder
    {
        // The home screen as designed in Figma (file "SPiel", frame 1920 x 1080): positions are from its top-left corner, in reference pixels.
        private static readonly Vector2 HomeTitlePosition = new(231f, 100f);
        private static readonly Vector2 HomeTitleSize = new(420f, 146f);
        private static readonly Vector2 HomeLogoPosition = new(121f, 111f);
        private const float HomeLogoSize = 110f;
        private static readonly Vector2 HomeMenuPosition = new(153f, 362f);
        private const float HomeMenuPitch = 112f;
        private const float HomeMenuItemHeight = 73f;
        private static readonly Vector2 HomeDiscordCenterTop = new(1715.5f, 959f);

        private static void BuildMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateBootstrapGuard();
            CreateCamera();
            CreateEventSystem();
            AvatarPreview preview = BuildAvatarPreview(addLight: true);
            TitleScreenDirector director = BuildTitleBackground();

            // No solid background: the theater shows behind the home screen.
            Canvas canvas = CreateCanvas("Menu Canvas");

            // The Figma layout (title, logo, entries, Discord) has its own canvas that ignores Settings > UI scale: that setting would scale
            // the positions away from the corners (towards the middle). The panels below still follow it.
            Canvas homeCanvas = CreateCanvas("Home Canvas", -1);
            Object.DestroyImmediate(homeCanvas.GetComponent<UiScaler>());
            homeCanvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f; // Sized by the screen height: the same 1080-high frame on every aspect ratio.
            Material homeMaterial = MadimiHomeMaterial(out TMP_FontAsset homeFont);

            // The title, the quadratic Nib & Tie logo, the five menu entries and the Discord text, placed as in the Figma frame.
            TMP_Text title = HomeText("Title", homeCanvas.transform, MatchText.GameTitle, 55f, TextAlignmentOptions.Top, homeFont, homeMaterial);
            TopLeft(title.rectTransform, HomeTitlePosition, HomeTitleSize);

            Sprite logoSprite = LoadHomeLogoSprite();
            Image logo = CreatePanel("Logo", homeCanvas.transform, logoSprite != null ? Color.white : new Color32(0x1B, 0x5B, 0xD1, 255));
            logo.sprite = logoSprite;
            logo.preserveAspect = true;
            logo.raycastTarget = false;
            TopLeft(logo.rectTransform, HomeLogoPosition, new Vector2(HomeLogoSize, HomeLogoSize));
            if (logoSprite == null)
            {
                TMP_Text logoText = HomeText("Logo Text", logo.transform, MatchText.HomeLogo, 48f, TextAlignmentOptions.Center, homeFont, homeMaterial);
                logoText.textWrappingMode = TextWrappingModes.NoWrap;
                Stretch(logoText.rectTransform);
            }

            RectTransform homeItems = CreateRect("Home Items", homeCanvas.transform);
            Stretch(homeItems);
            Button hostEntry = HomeEntry("Host Game Button", homeItems, MatchText.HomeHostGame, 0, homeFont, homeMaterial);
            Button joinEntry = HomeEntry("Join Game Button", homeItems, MatchText.HomeJoinGame, 1, homeFont, homeMaterial);
            Button optionsEntry = HomeEntry("Options Button", homeItems, MatchText.HomeOptions, 2, homeFont, homeMaterial);
            Button creditsEntry = HomeEntry("Credits Button", homeItems, MatchText.HomeCredits, 3, homeFont, homeMaterial);
            Button quitEntry = HomeEntry("Quit Button", homeItems, MatchText.HomeQuit, 4, homeFont, homeMaterial);

            Button discordButton = HomeEntry("Discord Button", homeCanvas.transform, MatchText.HomeDiscord, 0, homeFont, homeMaterial, fontSize: 48f);
            var discordRect = (RectTransform)discordButton.transform;
            // Pinned to the bottom-right corner, at the distances the Figma frame has (centre 204.5 from the right edge, 58 above the bottom).
            discordRect.anchorMin = discordRect.anchorMax = new Vector2(1f, 0f);
            discordRect.pivot = new Vector2(0.5f, 0f);
            discordRect.sizeDelta = new Vector2(220f, 63f);
            discordRect.anchoredPosition = new Vector2(-(1920f - HomeDiscordCenterTop.x), 1080f - HomeDiscordCenterTop.y - 63f);
            discordButton.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.Center;

            // Host game, Join game and Credits are big windows in the Settings style; the home screen is hidden behind them.
            Kit kit = LoadKit();
            var homeGroup = homeCanvas.gameObject.AddComponent<CanvasGroup>();
            var hideHome = new Object[] { homeGroup };

            // ---------- Host game ----------
            WindowParts hostParts = KitWindow(kit, canvas.transform, "Host Window", MatchText.HomeHostGame, null, MatchText.HomeBack);
            WireArray(hostParts.Window, "hideWhileOpen", hideHome);
            RectTransform hostPreviewColumn = CreateRect("Preview Column", hostParts.Content);
            hostPreviewColumn.anchorMin = Vector2.zero;
            hostPreviewColumn.anchorMax = new Vector2(0f, 1f);
            hostPreviewColumn.pivot = new Vector2(0f, 0.5f);
            hostPreviewColumn.sizeDelta = new Vector2(440f, 0f);
            hostPreviewColumn.anchoredPosition = Vector2.zero;
            RawImage hostPreview = CreateRawImage("Preview", hostPreviewColumn, false);
            Corner(hostPreview.rectTransform, new Vector2(0f, 1f), new Vector2(440f, 440f), Vector2.zero);
            GlowButton customize = KitButton(kit, "Customize Button", hostPreviewColumn, MatchText.Customize, highlight: false, fontSize: 32f);
            Corner(customize.targetGraphic.rectTransform, new Vector2(0f, 1f), new Vector2(440f, 76f), new Vector2(0f, -464f));

            RectTransform hostRows = CreateRect("Rows", hostParts.Content);
            Place(hostRows, Vector2.zero, Vector2.one, 490f, 0f, 0f, 0f);
            AddVerticalLayout(hostRows.gameObject, 0, 6f);
            KitRow(kit, hostRows, MatchText.YourName, 0, out RectTransform hostNameHost, 400f);
            TMP_InputField hostNameField = KitInputField(kit, hostNameHost, MatchText.YourName);
            RectTransform viewRow = KitRow(kit, hostRows, MatchText.CameraView, 1, out RectTransform viewHost, 400f);
            StepperControl viewStepper = KitStepper(kit, viewRow, viewHost, null);
            Size(CreateRect("Spacer", hostRows), flexibleHeight: 1f);
            GlowButton hostButton = KitButton(kit, "Host Button", hostRows, MatchText.HostAGame, highlight: true, fontSize: 42f);
            Size(hostButton.targetGraphic.rectTransform, height: 96f);
            TMP_Text hostStatus = KitText(kit, "Status", hostRows, string.Empty, 26f, kit.Style.mutedText, TextAlignmentOptions.Center);
            Size(hostStatus, height: 60f);
            AddFocusRoot(hostParts.Dim.gameObject, 5, modal: true, first: hostButton, cancel: hostParts.Back);

            // ---------- Join game ----------
            WindowParts joinParts = KitWindow(kit, canvas.transform, "Join Window", MatchText.HomeJoinGame, null, MatchText.HomeBack);
            WireArray(joinParts.Window, "hideWhileOpen", hideHome);
            RectTransform joinRows = CreateRect("Rows", joinParts.Content);
            Stretch(joinRows);
            AddVerticalLayout(joinRows.gameObject, 0, 6f);
            KitRow(kit, joinRows, MatchText.YourName, 0, out RectTransform joinNameHost);
            TMP_InputField joinNameField = KitInputField(kit, joinNameHost, MatchText.YourName);
            KitRow(kit, joinRows, MatchText.JoinCodeOrIp, 1, out RectTransform codeHost, 620f);
            RectTransform codeInputHost = CreateRect("Input Host", codeHost);
            Place(codeInputHost, Vector2.zero, Vector2.one, 0f, 0f, 170f, 0f);
            TMP_InputField joinField = KitInputField(kit, codeInputHost, MatchText.JoinPlaceholder);
            GlowButton joinButton = KitButton(kit, "Join Button", codeHost, MatchText.Join, highlight: true, fontSize: 30f);
            Corner(joinButton.targetGraphic.rectTransform, new Vector2(1f, 0.5f), new Vector2(160f, 46f), Vector2.zero);
            KitSection(kit, joinRows, SessionMessages.SearchingLan);
            RectTransform listContent = KitScrollPage(kit, "LAN List", joinRows, 6f, out ScrollRect lanScroll);
            Size(lanScroll, flexibleHeight: 1f);
            GlowButton template = KitButton(kit, "Listing Template", listContent, "Game", highlight: false, fontSize: 30f);
            Size(template.targetGraphic.rectTransform, height: 72f);
            TMP_Text templateLabel = template.GetComponentInChildren<TMP_Text>();
            templateLabel.alignment = TextAlignmentOptions.MidlineLeft;
            templateLabel.margin = new Vector4(24f, 0f, 0f, 0f);
            TMP_Text empty = KitText(kit, "No Games", listContent, SessionMessages.NoLanGames, 26f, kit.Style.mutedText, TextAlignmentOptions.Center);
            Size(empty, height: 70f);
            TMP_Text joinStatus = KitText(kit, "Status", joinRows, string.Empty, 26f, kit.Style.mutedText, TextAlignmentOptions.Center);
            Size(joinStatus, height: 60f);
            AddFocusRoot(joinParts.Dim.gameObject, 5, modal: true, first: joinButton, cancel: joinParts.Back);

            // ---------- Credits ----------
            WindowParts creditsParts = KitWindow(kit, canvas.transform, "Credits Window", MatchText.HomeCredits, null, MatchText.HomeBack);
            WireArray(creditsParts.Window, "hideWhileOpen", hideHome);
            RectTransform creditsContent = KitScrollPage(kit, "Credits List", creditsParts.Content, 6f, out ScrollRect creditsScroll);
            TMP_Text creditsText = KitText(kit, "Credits Text", creditsContent, MatchText.CreditsBody, 30f, kit.Style.text, TextAlignmentOptions.TopLeft);
            creditsText.richText = true;
            AddFocusRoot(creditsParts.Dim.gameObject, 5, modal: true, first: creditsParts.Back, cancel: creditsParts.Back);

            AddFocusRoot(homeCanvas.gameObject, 0, modal: true, first: hostEntry);
            CustomizePanel customizePanel = CreateCustomizePanel(canvas.transform, preview, customize);
            var menu = canvas.gameObject.AddComponent<MenuScreen>();
            Wire(menu,
                ("hostWindow", hostParts.Window), ("hostNameField", hostNameField), ("hostButton", hostButton), ("viewStepper", viewStepper),
                ("rules", AssetDatabase.LoadAssetAtPath<MatchRulesConfig>(MatchRulesPath)), ("hostStatusText", hostStatus),
                ("hostPreviewImage", hostPreview), ("preview", preview), ("customizePanel", customizePanel),
                ("joinWindow", joinParts.Window), ("joinNameField", joinNameField), ("joinField", joinField), ("joinButton", joinButton),
                ("joinStatusText", joinStatus), ("listingContainer", listContent), ("listingTemplate", template), ("noListingsText", empty),
                ("homeHostButton", hostEntry), ("homeJoinButton", joinEntry), ("homeCreditsButton", creditsEntry), ("homeQuitButton", quitEntry),
                ("discordButton", discordButton), ("creditsWindow", creditsParts.Window));

            SettingsPanel settingsPanel = CreateSettingsPanel(canvas.transform, optionsEntry);
            // The full-screen settings hide the home screen behind them (its entries would show through the dimming).
            WireArray(settingsPanel, "hideWhileOpen", hideHome);

            // The greeting plays again whenever one of the windows above the home screen closes.
            Transform customizeDim = canvas.transform.Find("Customize Panel/Dim");
            Transform settingsDim = canvas.transform.Find("Settings Panel/Dim");
            WireArray(director, "overlays", new Object[]
            {
                hostParts.Dim.gameObject, joinParts.Dim.gameObject, creditsParts.Dim.gameObject,
                customizeDim != null ? customizeDim.gameObject : null, settingsDim != null ? settingsDim.gameObject : null
            });
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        /// <summary>A rectangle placed by its top-left corner, in reference pixels from the top-left of the screen (as Figma gives them).</summary>
        private static void TopLeft(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = size;
            rect.anchoredPosition = new Vector2(position.x, -position.y);
        }

        /// <summary>Home-screen text: the Madimi One font with a thin dark edge so it reads over the theater, white.</summary>
        private static TMP_Text HomeText(string name, Transform parent, string content, float fontSize, TextAlignmentOptions alignment,
            TMP_FontAsset font, Material material)
        {
            TMP_Text text = CreateText(name, parent, content, fontSize, FontStyles.Normal, alignment);
            if (text.TryGetComponent(out Themed themed))
                Object.DestroyImmediate(themed); // The theme would put its own font back.
            text.font = font;
            text.fontSharedMaterial = material;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        /// <summary>One entry of the home list: white text that turns gold when hovered or selected with the gamepad.</summary>
        private static Button HomeEntry(string name, Transform parent, string label, int index, TMP_FontAsset font, Material material, float fontSize = 55f)
        {
            TMP_Text text = HomeText(name, parent, label, fontSize, TextAlignmentOptions.MidlineLeft, font, material);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = true;
            TopLeft(text.rectTransform, new Vector2(HomeMenuPosition.x, HomeMenuPosition.y + index * HomeMenuPitch), new Vector2(420f, HomeMenuItemHeight));

            var button = text.gameObject.AddComponent<Button>();
            button.targetGraphic = text;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.84f, 0.35f);
            colors.selectedColor = new Color(1f, 0.84f, 0.35f);
            colors.pressedColor = new Color(0.95f, 0.66f, 0.2f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            text.gameObject.AddComponent<ButtonSound>();
            return button;
        }

        private const string MadimiFolder = "Assets/_Project/Art/Fonts";

        /// <summary>
        /// The Madimi One font (SIL OFL) as a TextMeshPro font asset, and a copy of its material with a thin dark outline and a soft shadow for
        /// text that sits over the 3D background.
        /// </summary>
        private static Material MadimiHomeMaterial(out TMP_FontAsset fontAsset)
        {
            string assetPath = MadimiFolder + "/MadimiOne SDF.asset";
            fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (fontAsset == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>(MadimiFolder + "/MadimiOne-Regular.ttf");
                fontAsset = TMP_FontAsset.CreateFontAsset(font, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024,
                    AtlasPopulationMode.Dynamic, true);
                fontAsset.name = "MadimiOne SDF";
                AssetDatabase.CreateAsset(fontAsset, assetPath);
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                foreach (Texture2D atlas in fontAsset.atlasTextures)
                    AssetDatabase.AddObjectToAsset(atlas, fontAsset);
                fontAsset.TryAddCharacters(" !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~", out _);
                EditorUtility.SetDirty(fontAsset);
                AssetDatabase.SaveAssets();
            }

            string materialPath = MadimiFolder + "/MadimiOne Home.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(fontAsset.material) { name = "MadimiOne Home" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.EnableKeyword("OUTLINE_ON");
            material.SetColor("_OutlineColor", new Color(0.03f, 0.03f, 0.07f, 1f));
            material.SetFloat("_OutlineWidth", 0.24f);
            material.SetFloat("_OutlineSoftness", 0.05f);
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.5f));
            material.SetFloat("_UnderlayOffsetX", 0.5f);
            material.SetFloat("_UnderlayOffsetY", -0.5f);
            material.SetFloat("_UnderlaySoftness", 0.3f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // The two characters as the owner posed them in the theater (position, turn, colour, accessory 1 = party hat, 2 = propeller cap),
        // and the camera framing of that shot.
        private static readonly Vector3 TitleCameraPosition = new(-3.81f, 0.96f, -6.53f);
        private static readonly Vector3 TitleCameraEuler = new(358.8f, 23f, 0f);
        private const float TitleCameraFieldOfView = 60f;

        /// <summary>
        /// The living background of the title screen: the theater, two characters, the camera on the posed shot and the director that
        /// makes one wave and writes "Welcome!" on the board. Without the theater prefab (not built yet) the menu just has a plain background.
        /// </summary>
        private static TitleScreenDirector BuildTitleBackground()
        {
            var theaterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TheaterPrefabPath);
            Camera camera = Camera.main;
            camera.transform.SetPositionAndRotation(TitleCameraPosition, Quaternion.Euler(TitleCameraEuler));
            camera.fieldOfView = TitleCameraFieldOfView;
            camera.nearClipPlane = 0.1f;
            // Shifted a little so the posed shot sits in the free middle between the two menu panels.
            camera.usePhysicalProperties = true;
            camera.gateFit = Camera.GateFitMode.Vertical;
            camera.sensorSize = new Vector2(36f, 24f);
            camera.focalLength = 12f / Mathf.Tan(TitleCameraFieldOfView * 0.5f * Mathf.Deg2Rad); // The same vertical field of view as before.
            camera.lensShift = new Vector2(-0.035f, 0f);
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            AddPostProcessingVolume();
            if (theaterPrefab == null)
                return new GameObject("Title Director").AddComponent<TitleScreenDirector>();

            var theater = (GameObject)PrefabUtility.InstantiatePrefab(theaterPrefab);
            theater.name = "Theater";

            var avatarConfig = AssetDatabase.LoadAssetAtPath<AvatarConfig>(AvatarConfigPath);
            AvatarRig blue = TitleCharacter("Title Character (Waving)", new Vector3(-2.83f, 0.03f, 1.19f), 186.1f, avatarConfig);
            AvatarRig orange = TitleCharacter("Title Character (Propeller)", new Vector3(-2.16f, 0.01f, -4.49f), 231.4f, avatarConfig);

            var canvasObject = new GameObject("Title Board Canvas");
            var surface = canvasObject.AddComponent<CanvasSurface>();
            Wire(surface, ("config", AssetDatabase.LoadAssetAtPath<DrawingConfig>(DrawingConfigPath)),
                ("stampMaterial", AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath)),
                ("fillMaterial", AssetDatabase.LoadAssetAtPath<Material>(FillMaterialPath)));

            var director = new GameObject("Title Director").AddComponent<TitleScreenDirector>();
            Wire(director, ("map", theater.GetComponent<MapRoot>()), ("surface", surface),
                ("catalog", AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(AccessoryCatalogPath)), ("waver", blue.GetComponent<AvatarAnimator>()));
            SerializedObject serialized = new(director);
            SerializedProperty list = serialized.FindProperty("characters");
            list.arraySize = 2;
            SetTitleCharacter(list.GetArrayElementAtIndex(0), blue, new Color32(0x34, 0x9A, 0xF3, 255), 1);
            SetTitleCharacter(list.GetArrayElementAtIndex(1), orange, new Color32(0xFA, 0x84, 0x19, 255), 2);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return director;
        }

        private static AvatarRig TitleCharacter(string name, Vector3 position, float yaw, AvatarConfig config)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return BuildAvatarVisuals(root, config);
        }

        private static void SetTitleCharacter(SerializedProperty entry, AvatarRig rig, Color color, int accessory)
        {
            entry.FindPropertyRelative("Rig").objectReferenceValue = rig;
            entry.FindPropertyRelative("Color").colorValue = color;
            entry.FindPropertyRelative("Accessory").intValue = accessory;
        }
    }
}
