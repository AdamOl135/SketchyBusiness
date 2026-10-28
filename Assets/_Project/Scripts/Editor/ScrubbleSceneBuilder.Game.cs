using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using Scrubble.World;
using Scrubble.UI;
using TMPro;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    public static partial class ScrubbleSceneBuilder
    {
        // HUD regions at the 1920x1080 reference resolution (insets from the screen edges), from the UI theme.
        private static float Margin => Theme.Margin;
        private static float TopBarHeight => Theme.TopBarHeight;
        private static float SideTop => Margin + TopBarHeight + Margin;
        private static float LeftPanelWidth => Theme.PlayerListWidth;
        private static float RightPanelWidth => Theme.ChatWidth;
        private static float CenterLeft => Margin + LeftPanelWidth + Margin;
        private static float ToolbarHeight => Theme.ToolbarHeight;

        private static void BuildGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var drawingConfig = AssetDatabase.LoadAssetAtPath<DrawingConfig>(DrawingConfigPath);
            var palette = AssetDatabase.LoadAssetAtPath<ColorPalette>(PalettePath);
            var rules = AssetDatabase.LoadAssetAtPath<MatchRulesConfig>(MatchRulesPath);
            var library = AssetDatabase.LoadAssetAtPath<WordLibrary>(WordLibraryPath);
            var stampMaterial = AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath);
            var avatarConfig = AssetDatabase.LoadAssetAtPath<AvatarConfig>(AvatarConfigPath);
            var cameraConfig = AssetDatabase.LoadAssetAtPath<CameraRigConfig>(CameraRigConfigPath);
            var avatarPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPrefabPath);

            CreateBootstrapGuard();
            CreateEventSystem();
            CreatePostProcessing();

            // Canvas systems (plain MonoBehaviours, no networking).
            var systems = new GameObject("Canvas Systems");
            var surface = systems.AddComponent<CanvasSurface>();
            var painter = systems.AddComponent<CanvasPainter>();
            var tools = systems.AddComponent<DrawingToolState>();
            var input = systems.AddComponent<DrawingInputController>();

            // The map (a prefab built by BuildTheaterMap) is instantiated at runtime by the MapLoader; the canvas lives on its big screen.
            TheaterRefs theater = BuildTheaterMap();
            BuildHangarMap();
            BuildShipMap();
            BuildVillageMap();
            var mapLoader = new GameObject("Map Loader").AddComponent<MapLoader>();
            CameraModeController cameraController = CreateGameCamera(cameraConfig, theater, mapLoader);
            AvatarPreview avatarPreview = BuildAvatarPreview(addLight: false);
            var pointer = systems.AddComponent<ScreenSurfacePointer>();
            Wire(pointer, ("rayCamera", cameraController.GetComponent<Camera>()));

            // The networked match (one in-scene NetworkObject).
            var match = new GameObject("Match Session");
            match.AddComponent<NetworkObject>();
            match.AddComponent<SessionPlayerRegistry>();
            var drawerRole = match.AddComponent<DrawerRole>();
            var drawingSync = match.AddComponent<DrawingNetworkSync>();
            var state = match.AddComponent<MatchNetworkState>();
            var roster = match.AddComponent<MatchRoster>();
            var chat = match.AddComponent<MatchChat>();
            var words = match.AddComponent<WordDelivery>();
            var controller = match.AddComponent<MatchController>();
            var spawner = match.AddComponent<AvatarSpawner>();
            var guard = match.AddComponent<AvatarBoundsGuard>();
            SabotageRefs sabotage = BuildSabotage(match, controller, state, roster, cameraController, theater, mapLoader);
            MissionController missions = BuildMissions(match, controller, sabotage.Controller);

            var station = new GameObject("Drawer Station").AddComponent<DrawerStation>();
            var ceremony = new GameObject("Stage Ceremony").AddComponent<StageCeremony>();
            ScorePopups popups = CreateScorePopups();

            Canvas canvas = CreateCanvas("Game HUD");
            var viewRule = cameraController.gameObject.AddComponent<ViewRuleApplier>();
            Wire(viewRule, ("state", state), ("cameraController", cameraController));
            var sounds = canvas.gameObject.AddComponent<MatchSounds>();
            Wire(sounds, ("state", state), ("chat", chat));
            ConfirmDialog confirm;
            DrawingToolbar toolbar = CreateToolbar(canvas.transform);
            CreatePlayerList(canvas.transform, roster, state, controller, rules);
            CreateChat(canvas.transform, chat, rules);
            CreateControlsHint(canvas.transform, state);
            CreateSabotageHud(canvas.transform, sabotage, state);
            CreateMissionHud(canvas.transform, missions, sabotage.Controller);
            CreateConfusionHud(canvas.transform, sabotage.Controller);
            RectTransform overlays = CreateRect("Overlays", canvas.transform);
            Stretch(overlays);
            Button customizeButton = CreateLobbyOverlay(overlays, state, roster, controller);
            CreateWordChoiceOverlay(overlays, state, words);
            CreateBannerOverlay(overlays, state, roster, controller);
            DebugOverlay debugOverlay = CreateDebugOverlay(canvas.transform);
            confirm = CreateConfirmDialog(canvas.transform);
            Button settingsButton = CreateTopBar(canvas.transform, state, roster, words, confirm, out MatchHud hud);
            CreateCustomizePanel(canvas.transform, avatarPreview, customizeButton);
            SettingsPanel settingsPanel = CreateSettingsPanel(canvas.transform, settingsButton);
            CreatePauseAndCursor(canvas.transform, state, roster, cameraController, settingsPanel, hud);
            CreateStaminaBar(canvas.transform);
            CreateSabotageOverlay(sabotage.Controller, state, sabotage.Shake);
            CreateEmotes(match, canvas.transform);

            // Wiring.
            Wire(mapLoader, ("catalog", AssetDatabase.LoadAssetAtPath<MapCatalog>(MapCatalogPath)), ("state", state),
                ("canvasSurface", surface), ("pointer", pointer));
            Wire(spawner, ("avatarPrefab", avatarPrefab.GetComponent<NetworkObject>()), ("maps", mapLoader));
            Wire(guard, ("config", avatarConfig), ("maps", mapLoader), ("missions", missions));
            Wire(ceremony, ("state", state), ("roster", roster), ("cameraController", cameraController), ("cameraConfig", cameraConfig),
                ("maps", mapLoader));
            Wire(popups, ("roster", roster));
            Wire(station, ("state", state), ("maps", mapLoader), ("cameraController", cameraController));
            Wire(surface, ("config", drawingConfig), ("stampMaterial", stampMaterial), ("fillMaterial", AssetDatabase.LoadAssetAtPath<Material>(FillMaterialPath)));
            Wire(painter, ("surface", surface), ("config", drawingConfig), ("palette", palette));
            Wire(tools, ("config", drawingConfig), ("palette", palette));
            GamepadCursor gamepadCursor = CreateGamepadCursor(systems, canvas.transform);
            Wire(input,
                ("view", pointer), ("painter", painter), ("tools", tools), ("config", drawingConfig), ("gamepadCursor", gamepadCursor),
                ("pointAction", ActionReference("Drawing", "Point")),
                ("drawAction", ActionReference("Drawing", "Draw")),
                ("toggleEraserAction", ActionReference("Drawing", "ToggleEraser")),
                ("toggleFillAction", ActionReference("Drawing", "ToggleFill")),
                ("brushSizeUpAction", ActionReference("Drawing", "BrushSizeUp")),
                ("brushSizeDownAction", ActionReference("Drawing", "BrushSizeDown")));
            SetBool(drawerRole, "hostIsDefaultDrawer", false);
            Wire(drawingSync, ("drawerRole", drawerRole), ("painter", painter), ("input", input), ("config", drawingConfig), ("palette", palette));
            Wire(chat, ("controller", controller));
            Wire(words, ("controller", controller), ("state", state));
            Wire(controller,
                ("state", state), ("roster", roster), ("chat", chat), ("words", words), ("drawerRole", drawerRole),
                ("drawingSync", drawingSync), ("rules", rules), ("library", library), ("maps", AssetDatabase.LoadAssetAtPath<MapCatalog>(MapCatalogPath)),
                ("accessories", AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(AccessoryCatalogPath)));
            Wire(toolbar, ("tools", tools), ("input", input), ("palette", palette), ("config", drawingConfig));
            SetFloat(toolbar, "disabledAlpha", 0f);
            Wire(debugOverlay, ("drawerRole", drawerRole), ("drawingSync", drawingSync), ("painter", painter), ("matchState", state),
                ("toggleAction", ActionReference("Debug", "ToggleOverlay")));

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        /// <summary>Round, word, timer, Settings and Leave. Returns the Settings button.</summary>
        private static Button CreateTopBar(Transform parent, MatchNetworkState state, MatchRoster roster, WordDelivery words, ConfirmDialog confirm,
            out MatchHud matchHud)
        {
            Image bar = CreatePanel("Top Bar", parent, ThemeColor.HudPanel);
            Place(bar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Margin, -(Margin + TopBarHeight), Margin, Margin);
            AddHorizontalLayout(bar.gameObject, 8, 12f);

            TMP_Text round = CreateText("Round", bar.transform, string.Empty, 20f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            Size(round, 220f, TopBarHeight - 16f);
            TMP_Text word = CreateText("Word", bar.transform, string.Empty, 30f, FontStyles.Bold, TextAlignmentOptions.Center);
            word.characterSpacing = 4f;
            Size(word, height: TopBarHeight - 16f, flexibleWidth: 1f);
            TMP_Text timer = CreateText("Timer", bar.transform, string.Empty, 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(timer, 80f, TopBarHeight - 16f);
            Button settings = CreateTextButton("Settings", bar.transform, MatchText.Settings, Vector2.zero, 18f);
            Size(settings, 130f, TopBarHeight - 16f);
            Button leave = CreateTextButton("Leave", bar.transform, MatchText.Leave, Vector2.zero, 18f);
            Size(leave, 150f, TopBarHeight - 16f);

            var hud = bar.gameObject.AddComponent<MatchHud>();
            matchHud = hud;
            Wire(hud, ("state", state), ("roster", roster), ("words", words), ("roundText", round), ("wordText", word),
                ("timerText", timer), ("leaveButton", leave), ("leaveButtonLabel", leave.GetComponentInChildren<TMP_Text>()),
                ("confirmDialog", confirm));
            return settings;
        }

        private static CameraModeController CreateGameCamera(CameraRigConfig config, TheaterRefs theater, MapLoader maps)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(theater.OverviewPose.position, theater.OverviewPose.rotation);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Tint(ThemeColor.Background);
            camera.fieldOfView = config.FollowFieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.cullingMask = ~(1 << EnsureLayer(PreviewLayerName));
            cameraObject.AddComponent<AudioListener>();
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderPostProcessing = true;

            var controller = cameraObject.AddComponent<CameraModeController>();
            Wire(controller,
                ("config", config), ("maps", maps),
                ("lookAction", PlayerAction("Look")),
                ("zoomAction", PlayerAction("Zoom")));
            SetLayerMask(controller, "collisionMask", 1 << theater.EnvironmentLayer);
            BuildFirstPersonArms(cameraObject.transform, controller);
            return controller;
        }

        /// <summary>Placeholder first-person arms, children of the camera, shown only in first person.</summary>
        private static void BuildFirstPersonArms(Transform camera, CameraModeController controller)
        {
            Material skin = ToonMaterial("Toon_AvatarPart", Color.white);
            Transform root = Pivot("First Person Arms", camera, Vector3.zero);
            // Little arms reaching forward from the lower corners (a capsule's long axis is Y, so +70 degrees about X points it ahead).
            Transform left = Pivot("Arm L", root, new Vector3(-0.26f, -0.27f, 0.36f));
            Transform right = Pivot("Arm R", root, new Vector3(0.26f, -0.27f, 0.36f));
            left.localRotation = Quaternion.Euler(72f, 10f, 0f);
            right.localRotation = Quaternion.Euler(72f, -10f, 0f);
            var tinted = new Object[2];
            tinted[0] = Part("Hand", left, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.07f, 0.1f, 0.07f), skin);
            tinted[1] = Part("Hand", right, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.07f, 0.1f, 0.07f), skin);
            // Tinted with the player's colour while shown (see FirstPersonArms).
            var arms = camera.gameObject.AddComponent<FirstPersonArms>();
            Wire(arms, ("cameraController", controller), ("root", root), ("leftArm", left), ("rightArm", right));
            WireArray(arms, "tintedRenderers", tinted);
            root.gameObject.SetActive(false);
        }

        private static ScorePopups CreateScorePopups()
        {
            var popups = new GameObject("Score Popups").AddComponent<ScorePopups>();
            var template = new GameObject("Popup Template").AddComponent<TextMeshPro>();
            template.transform.SetParent(popups.transform, false);
            template.text = "+0";
            template.fontSize = 5f;
            template.fontStyle = FontStyles.Bold;
            template.alignment = TextAlignmentOptions.Center;
            template.textWrappingMode = TextWrappingModes.NoWrap;
            template.rectTransform.sizeDelta = new Vector2(3f, 1f);
            template.gameObject.SetActive(false);
            Wire(popups, ("template", template));
            return popups;
        }

        /// <summary>The controls line: shown in the lobby, hidden in play (F1 / View toggles it).</summary>
        private static void CreateControlsHint(Transform parent, MatchNetworkState state)
        {
            TMP_Text hint = CreateText("Controls Hint", parent, MatchText.ControlsHint, 15f, FontStyles.Normal, TextAlignmentOptions.Center);
            hint.color = Tint(ThemeColor.MutedText);
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), CenterLeft, -(SideTop + 24f), RightPanelWidth + 2f * Margin, SideTop);

            var toggle = new GameObject("Controls Hint Toggle").AddComponent<ControlsHint>();
            toggle.transform.SetParent(parent, false);
            Wire(toggle, ("state", state), ("hint", hint), ("helpAction", PlayerAction("Help")));
        }

        private static DrawingToolbar CreateToolbar(Transform parent)
        {
            const float swatch = 24f;
            const float gap = 3f;
            RectTransform bar = CreateRect("Toolbar", parent);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(900f, ToolbarHeight);
            bar.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            Image background = bar.gameObject.AddComponent<Image>();
            background.color = Tint(ThemeColor.HudPanel);
            AddTheme(background, ThemeColor.HudPanel);

            var group = bar.gameObject.AddComponent<CanvasGroup>();
            AddHorizontalLayout(bar.gameObject, 0, 18f, TextAnchor.MiddleCenter, false);

            RectTransform colors = CreateRect("Colors", bar);
            colors.sizeDelta = new Vector2(12 * (swatch + gap), 2 * (swatch + gap));
            var grid = colors.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(swatch, swatch);
            grid.spacing = new Vector2(gap, gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 12;
            Button colorTemplate = CreateSimpleButton("Color Template", colors, new Vector2(swatch, swatch), Color.white);

            RectTransform sizes = CreateRect("Sizes", bar);
            sizes.sizeDelta = new Vector2(5 * 40f, 36f);
            AddHorizontalLayout(sizes.gameObject, 0, 6f, TextAnchor.MiddleCenter, false);
            Button sizeTemplate = CreateSimpleButton("Size Template", sizes, new Vector2(34f, 34f), new Color(0.85f, 0.85f, 0.9f));
            Image dot = CreateImage("Dot", sizeTemplate.transform, Color.black, false);
            dot.sprite = KnobSprite;

            Button eraser = CreateTextButton("Eraser", bar, MatchText.Eraser, new Vector2(90f, 34f), 18f);
            Button fill = CreateTextButton("Fill", bar, MatchText.Fill, new Vector2(90f, 34f), 18f);
            Button clear = CreateTextButton("Clear", bar, MatchText.Clear, new Vector2(90f, 34f), 18f);

            AddFocusRoot(bar.gameObject, 5, modal: false); // Start picks colours and sizes; B returns to drawing.
            var toolbar = bar.gameObject.AddComponent<DrawingToolbar>();
            Wire(toolbar,
                ("group", group), ("colorContainer", colors.transform), ("colorButtonTemplate", colorTemplate),
                ("sizeContainer", sizes.transform), ("sizeButtonTemplate", sizeTemplate),
                ("eraserButton", eraser), ("fillButton", fill), ("clearButton", clear));
            return toolbar;
        }

        /// <summary>Compact player list in the top-left corner, only as tall as its rows.</summary>
        private static void CreatePlayerList(Transform parent, MatchRoster roster, MatchNetworkState state, MatchController controller, MatchRulesConfig rules)
        {
            float row = Theme.PlayerRowHeight;
            Image panel = CreatePanel("Players Panel", parent, ThemeColor.HudPanel);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = panel.rectTransform.pivot = new Vector2(0f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(LeftPanelWidth, 0f);
            panel.rectTransform.anchoredPosition = new Vector2(Margin, -SideTop);
            AddVerticalLayout(panel.gameObject, 8, 4f);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Size(CreateText("Header", panel.transform, MatchText.PlayersHeader, 18f, FontStyles.Bold), height: 22f);
            RectTransform content = CreateRect("Players", panel.transform);
            AddVerticalLayout(content.gameObject, 0, 3f);

            // Entry template.
            Image entryRow = CreateImage("Player Template", content, new Color(1f, 1f, 1f, 0.06f));
            Size(entryRow, height: row);
            AddHorizontalLayout(entryRow.gameObject, 4, 6f);

            Image highlight = CreateImage("Highlight", entryRow.transform, new Color(0.25f, 0.6f, 0.35f, 0.35f), false);
            Stretch(highlight.rectTransform);
            highlight.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            Image avatarImage = CreateImage("Avatar", entryRow.transform, Color.gray, false);
            avatarImage.sprite = KnobSprite;
            Size(avatarImage, row - 12f, row - 12f);
            TMP_Text initials = CreateText("Initials", avatarImage.transform, "?", 13f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(initials.rectTransform);
            var avatar = avatarImage.gameObject.AddComponent<PlayerAvatarView>();
            Wire(avatar, ("background", avatarImage), ("initials", initials));

            RectTransform labels = CreateRect("Labels", entryRow.transform);
            AddVerticalLayout(labels.gameObject, 0, 0f);
            Size(labels, flexibleWidth: 1f);
            TMP_Text nameText = CreateText("Name", labels, "Player", 15f, FontStyles.Bold);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Truncate;
            Size(nameText, height: 19f);
            TMP_Text statusText = CreateText("Status", labels, string.Empty, 11f);
            statusText.textWrappingMode = TextWrappingModes.NoWrap;
            Size(statusText, height: 14f);

            // Score above ping in one narrow column.
            RectTransform numbers = CreateRect("Numbers", entryRow.transform);
            AddVerticalLayout(numbers.gameObject, 0, 0f);
            Size(numbers, 58f, row - 6f);
            TMP_Text scoreText = CreateText("Score", numbers, string.Empty, 14f, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            scoreText.textWrappingMode = TextWrappingModes.NoWrap;
            Size(scoreText, height: 19f);
            TMP_Text pingText = CreateText("Ping", numbers, string.Empty, 10f, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            pingText.textWrappingMode = TextWrappingModes.NoWrap;
            Size(pingText, height: 14f);
            Button kick = CreateTextButton("Kick", entryRow.transform, MatchText.Kick, Vector2.zero, 11f);
            Size(kick, 36f, 22f);

            var entry = entryRow.gameObject.AddComponent<PlayerEntryView>();
            Wire(entry, ("avatar", avatar), ("nameText", nameText), ("statusText", statusText), ("pingText", pingText),
                ("kickButton", kick), ("highlight", highlight), ("scoreText", scoreText));

            var list = panel.gameObject.AddComponent<PlayerListView>();
            Wire(list, ("roster", roster), ("state", state), ("controller", controller), ("rules", rules),
                ("container", content), ("entryTemplate", entry));
        }

        /// <summary>Compact chat in the bottom-right corner; see-through until the player types or points at it.</summary>
        private static void CreateChat(Transform parent, MatchChat chat, MatchRulesConfig rules)
        {
            Image panel = CreatePanel("Chat Panel", parent, Tint(ThemeColor.HudPanelIdle));
            Place(panel.rectTransform, new Vector2(1f, 0f), new Vector2(1f, Theme.ChatHeightFraction), -(Margin + RightPanelWidth), Margin, Margin, 0f);
            AddVerticalLayout(panel.gameObject, 8, 6f);

            Size(CreateText("Header", panel.transform, MatchText.ChatHeader, 17f, FontStyles.Bold), height: 22f);
            RectTransform content = CreateScrollList("Chat Log", panel.transform, out ScrollRect scroll, 0f);
            scroll.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.12f);
            Size(scroll, flexibleHeight: 1f);
            TMP_Text log = CreateText("Log", content, string.Empty, 16f);
            log.richText = true;

            RectTransform inputRow = CreateRect("Input Row", panel.transform);
            AddHorizontalLayout(inputRow.gameObject, 0, 6f);
            Size(inputRow, height: 38f);
            TMP_InputField field = CreateInputField("Chat Input", inputRow, MatchText.ChatPlaceholder, 16f);
            Size(field, height: 38f, flexibleWidth: 1f);
            Button send = CreateTextButton("Send", inputRow, MatchText.Send, Vector2.zero, 16f);
            Size(send, 64f, 38f);

            var chatView = panel.gameObject.AddComponent<ChatView>();
            Wire(chatView, ("chat", chat), ("rules", rules), ("log", log), ("scroll", scroll), ("input", field), ("sendButton", send),
                ("focusChatAction", PlayerAction("FocusChat")));
            var fade = panel.gameObject.AddComponent<ChatFocusFade>();
            Wire(fade, ("theme", Theme), ("background", panel), ("input", field));
        }

        /// <summary>The lobby panel; returns its Customize button.</summary>
        private static Button CreateLobbyOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller)
        {
            RectTransform holder = CreateRect("Lobby Overlay", parent);
            Stretch(holder);
            // Docked at the bottom so players can still see the room and walk around while waiting.
            Image root = CreatePanel("Lobby Root", holder, ThemeColor.HudPanel);
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            root.rectTransform.pivot = new Vector2(0.5f, 0f);
            root.rectTransform.sizeDelta = new Vector2(820f, 470f);
            root.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            AddVerticalLayout(root.gameObject, 16, 5f);
            // Shrinks for guests, who do not get the join-code and address rows.
            root.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Join code (host).
            RectTransform codeRow = CreateRect("Join Code", root.transform);
            AddHorizontalLayout(codeRow.gameObject, 0, 16f);
            Size(codeRow, height: 48f);
            Size(CreateText("Label", codeRow, MatchText.JoinCodeLabel, 20f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft), 130f, 44f);
            TMP_Text code = CreateText("Code", codeRow, "-----", 34f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            code.characterSpacing = 6f;
            Size(code, height: 44f, flexibleWidth: 1f);
            Button copy = CreateTextButton("Copy", codeRow, MatchText.Copy, Vector2.zero, 18f);
            Size(copy, 110f, 40f);

            // Direct-IP address picker (host).
            RectTransform addressGroup = CreateRect("Address", root.transform);
            AddVerticalLayout(addressGroup.gameObject, 0, 4f);
            Size(addressGroup, height: 64f);
            RectTransform addressRow = CreateRect("Row", addressGroup);
            AddHorizontalLayout(addressRow.gameObject, 0, 12f);
            Size(addressRow, height: 40f);
            TMP_Dropdown dropdown = CreateDropdown("Address Dropdown", addressRow);
            Size(dropdown, 260f, 38f);
            TMP_InputField customAddress = CreateInputField("Custom Address", addressRow, MatchText.PublicIpPlaceholder, 18f);
            Size(customAddress, height: 38f, flexibleWidth: 1f);
            TMP_Text hint = CreateText("Hint", addressGroup, string.Empty, 14f, FontStyles.Italic);
            Size(hint, height: 20f);

            // Settings.
            RectTransform grid = CreateRect("Settings Grid", root.transform);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(256f, 42f);
            gridLayout.spacing = new Vector2(8f, 6f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            Size(grid, height: 2 * 48f);
            MatchSettingField[] fields =
            {
                MatchSettingField.Rounds, MatchSettingField.DrawSeconds, MatchSettingField.ChooseSeconds,
                MatchSettingField.WordChoices, MatchSettingField.Hints, MatchSettingField.MaxPlayers
            };
            var steppers = new Object[fields.Length];
            for (int i = 0; i < fields.Length; i++)
                steppers[i] = CreateStepper(grid, fields[i]);

            RectTransform toggles = CreateRect("Toggles", root.transform);
            AddHorizontalLayout(toggles.gameObject, 0, 12f);
            Size(toggles, height: 34f);
            Toggle customOnly = CreateToggle("Custom Only", toggles, MatchText.CustomWordsOnly);
            Size(customOnly, 200f, 36f);
            Toggle filter = CreateToggle("Chat Filter", toggles, MatchText.ChatFilter);
            Size(filter, 140f, 36f);
            Button sabotageMode = CreateTextButton("Sabotage Mode", toggles, MatchText.SabotageButton(SabotageMode.Normal), Vector2.zero, 16f);
            Size(sabotageMode, 190f, 36f);
            Button viewMode = CreateTextButton("View Mode", toggles, MatchText.ViewButton(ViewMode.ThirdPerson), Vector2.zero, 16f);
            Size(viewMode, 200f, 36f);
            RectTransform mapRow = CreateRect("Map Row", root.transform);
            AddHorizontalLayout(mapRow.gameObject, 0, 12f);
            Size(mapRow, height: 36f);
            Button mapButton = CreateTextButton("Map Button", mapRow, MatchText.MapButton(null), Vector2.zero, 16f);
            Size(mapButton, 260f, 36f);

            RectTransform customGroup = CreateRect("Custom Words", root.transform);
            AddHorizontalLayout(customGroup.gameObject, 0, 10f);
            Size(customGroup, height: 40f);
            Size(CreateText("Label", customGroup, MatchText.CustomWordsLabel, 16f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft), 250f, 38f);
            TMP_InputField customWords = CreateInputField("Words Field", customGroup, MatchText.CustomWordsPlaceholder, 16f);
            Size(customWords, height: 38f, flexibleWidth: 1f);
            TMP_Text wordCount = CreateText("Word Count", root.transform, string.Empty, 15f, FontStyles.Italic);
            Size(wordCount, height: 20f);

            TMP_Text notice = CreateText("Notice", root.transform, string.Empty, 17f, FontStyles.Bold);
            notice.color = new Color(1f, 0.75f, 0.35f);
            Size(notice, height: 22f);
            TMP_Text status = CreateText("Status", root.transform, string.Empty, 17f, FontStyles.Italic);
            Size(status, height: 22f);

            RectTransform buttons = CreateRect("Buttons", root.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 24f, TextAnchor.MiddleCenter);
            Size(buttons, height: 56f);
            Button start = CreateTextButton("Start", buttons, MatchText.Start, Vector2.zero, 24f);
            Size(start, 240f, 52f);
            Button ready = CreateTextButton("Ready", buttons, MatchText.MarkReady, Vector2.zero, 24f);
            Size(ready, 240f, 52f);
            Button customize = CreateTextButton("Customize", buttons, MatchText.Customize, Vector2.zero, 22f);
            Size(customize, 200f, 52f);

            var settingsView = root.gameObject.AddComponent<LobbySettingsView>();
            Wire(settingsView, ("controller", controller), ("customWordsOnlyToggle", customOnly), ("chatFilterToggle", filter),
                ("sabotageButton", sabotageMode), ("sabotageLabel", sabotageMode.GetComponentInChildren<TMP_Text>()),
                ("viewButton", viewMode), ("viewLabel", viewMode.GetComponentInChildren<TMP_Text>()),
                ("maps", AssetDatabase.LoadAssetAtPath<MapCatalog>(MapCatalogPath)),
                ("mapButton", mapButton), ("mapLabel", mapButton.GetComponentInChildren<TMP_Text>()),
                ("customWordsGroup", customGroup.gameObject), ("customWordsField", customWords), ("customWordCountText", wordCount));
            WireArray(settingsView, "steppers", steppers);

            var lobby = holder.gameObject.AddComponent<LobbyPanel>();
            Wire(lobby,
                ("state", state), ("root", root.gameObject), ("controller", controller), ("roster", roster), ("settingsView", settingsView),
                ("joinCodeGroup", codeRow.gameObject), ("joinCodeText", code), ("copyButton", copy),
                ("copyButtonLabel", copy.GetComponentInChildren<TMP_Text>()),
                ("addressGroup", addressGroup.gameObject), ("addressDropdown", dropdown), ("customAddressField", customAddress),
                ("addressHint", hint), ("startButton", start), ("readyButton", ready),
                ("readyButtonLabel", ready.GetComponentInChildren<TMP_Text>()), ("statusText", status), ("noticeText", notice));
            // Not modal: players walk around in the lobby; Start (gamepad) enters the panel, B leaves it.
            AddFocusRoot(root.gameObject, 10, modal: false, first: ready);
            return customize;
        }

        private static SettingStepper CreateStepper(Transform parent, MatchSettingField field)
        {
            Image row = CreateImage(field + " Stepper", parent, new Color(1f, 1f, 1f, 0.05f));
            AddHorizontalLayout(row.gameObject, 4, 8f);
            TMP_Text label = CreateText("Label", row.transform, field.ToString(), 16f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            Size(label, height: 40f, flexibleWidth: 1f);
            Button minus = CreateTextButton("Minus", row.transform, "-", Vector2.zero, 20f);
            Size(minus, 34f, 34f);
            TMP_Text value = CreateText("Value", row.transform, "0", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(value, 48f, 34f);
            Button plus = CreateTextButton("Plus", row.transform, "+", Vector2.zero, 20f);
            Size(plus, 34f, 34f);

            var stepper = row.gameObject.AddComponent<SettingStepper>();
            SetEnum(stepper, "field", (int)field);
            Wire(stepper, ("label", label), ("value", value), ("minusButton", minus), ("plusButton", plus));
            return stepper;
        }

        private static void CreateWordChoiceOverlay(Transform parent, MatchNetworkState state, WordDelivery words)
        {
            RectTransform holder = CreateRect("Word Choice Overlay", parent);
            Stretch(holder);
            Image root = CreatePanel("Word Choice Root", holder, ThemeColor.Overlay);
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            root.rectTransform.sizeDelta = new Vector2(800f, 320f);
            AddVerticalLayout(root.gameObject, 28, 12f, TextAnchor.MiddleCenter);

            TMP_Text title = CreateText("Title", root.transform, MatchText.ChooseAWord, 34f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(title, height: 50f);
            TMP_Text timer = CreateText("Timer", root.transform, string.Empty, 28f, FontStyles.Normal, TextAlignmentOptions.Center);
            Size(timer, height: 40f);
            RectTransform buttons = CreateRect("Choices", root.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 16f, TextAnchor.MiddleCenter);
            Size(buttons, height: 80f);
            Button template = CreateTextButton("Choice Template", buttons, "word", Vector2.zero, 24f);
            Size(template, 220f, 70f);

            AddFocusRoot(root.gameObject, 20, modal: true);
            var panel = holder.gameObject.AddComponent<WordChoicePanel>();
            Wire(panel, ("state", state), ("root", root.gameObject), ("words", words), ("title", title), ("timerText", timer),
                ("buttonContainer", buttons), ("choiceTemplate", template));
        }

        private static void CreateBannerOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller)
        {
            RectTransform holder = CreateRect("Banner Overlay", parent);
            Stretch(holder);
            Image root = CreatePanel("Banner Root", holder, ThemeColor.Overlay);
            // Bottom centre, so the stage (game-over ceremony) and the screen stay visible above it.
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            root.rectTransform.pivot = new Vector2(0.5f, 0f);
            root.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            root.rectTransform.sizeDelta = Theme.BannerSize;
            AddVerticalLayout(root.gameObject, 18, 10f, TextAnchor.MiddleCenter);

            TMP_Text title = CreateText("Title", root.transform, string.Empty, 34f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(title, height: 52f);
            TMP_Text body = CreateText("Body", root.transform, string.Empty, 20f, FontStyles.Normal, TextAlignmentOptions.Center);
            Size(body, height: Theme.BannerSize.y - 150f);
            Button back = CreateTextButton("Back To Lobby", root.transform, MatchText.BackToLobby, Vector2.zero, 20f);
            Size(back, 260f, 44f);

            AddFocusRoot(root.gameObject, 10, modal: false, first: back);
            var panel = holder.gameObject.AddComponent<PhaseBannerPanel>();
            Wire(panel, ("state", state), ("root", root.gameObject), ("controller", controller), ("roster", roster), ("title", title),
                ("body", body), ("backToLobbyButton", back));
        }

        /// <summary>The drawer's stick-driven cursor and its on-screen ring (drawn above the HUD).</summary>
        private static GamepadCursor CreateGamepadCursor(GameObject host, Transform hud)
        {
            Image ring = CreateImage("Gamepad Cursor", hud, new Color(1f, 1f, 1f, 0.95f), false);
            ring.sprite = KnobSprite;
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = Vector2.zero;
            ring.rectTransform.sizeDelta = new Vector2(22f, 22f);
            Image dot = CreateImage("Dot", ring.transform, new Color(0.1f, 0.1f, 0.12f, 1f), false);
            dot.sprite = KnobSprite;
            Stretch(dot.rectTransform, 7f);
            ring.gameObject.SetActive(false);

            var cursor = host.AddComponent<GamepadCursor>();
            Wire(cursor, ("moveAction", ActionReference("Drawing", "CursorMove")), ("visual", ring.rectTransform));
            return cursor;
        }

        /// <summary>The pause window (Esc / Start) and the controller that owns the cursor rules and opens it.</summary>
        private static void CreatePauseAndCursor(Transform parent, MatchNetworkState state, MatchRoster roster, CameraModeController cameraController,
            SettingsPanel settingsPanel, MatchHud hud)
        {
            Kit kit = LoadKit();
            WindowParts window = KitWindow(kit, parent, "Pause Menu", MatchText.PauseTitle, MatchText.PlayersHeader, null);
            SetBool(window.Window, "closeOnEscape", false); // The CursorController owns Esc: it opens and closes this window.
            // Over the busy game screen: fully opaque, so the HUD does not show through the title and the list.
            Color solid = window.Dim.color;
            solid.a = 1f;
            window.Dim.color = solid;
            var pause = window.Holder.gameObject.AddComponent<PauseMenu>();
            RectTransform holder = window.Holder;

            // The list on the left, like the Settings pages.
            RectTransform pageList = CreateRect("Page List", window.Dim.transform);
            Corner(pageList, new Vector2(0f, 1f), new Vector2(440f, 3 * 90f), new Vector2(110f, -200f));
            AddVerticalLayout(pageList.gameObject, 0, 10f);
            PageListButton resume = KitPageButton(kit, pageList, MatchText.Resume);
            PageListButton settings = KitPageButton(kit, pageList, MatchText.Settings);
            PageListButton leave = KitPageButton(kit, pageList, MatchText.Leave);

            // The round and the standings on the right.
            RectTransform standings = KitScrollPage(kit, "Standings", window.Content, 6f, out ScrollRect _);
            Image rowTemplate = KitPanel("Row Template", standings, kit.Style.rowA);
            Size(rowTemplate, height: kit.Style.rowHeight);
            TMP_Text rowName = KitText(kit, "Name", rowTemplate.transform, "?", kit.Style.rowFontSize, kit.Style.text, TextAlignmentOptions.MidlineLeft);
            rowName.textWrappingMode = TextWrappingModes.NoWrap;
            Place(rowName.rectTransform, Vector2.zero, Vector2.one, 26f, 0f, 220f, 0f);
            TMP_Text rowScore = KitText(kit, "Score", rowTemplate.transform, "0", kit.Style.rowFontSize, kit.Style.accent, TextAlignmentOptions.MidlineRight);
            rowScore.textWrappingMode = TextWrappingModes.NoWrap;
            Place(rowScore.rectTransform, Vector2.zero, Vector2.one, 300f, 0f, 26f, 0f);

            Wire(pause, ("window", window.Window), ("resumeButton", resume), ("settingsButton", settings), ("leaveButton", leave),
                ("settings", settingsPanel), ("hud", hud), ("state", state), ("roster", roster), ("headerText", window.PageTitle),
                ("rowTemplate", rowTemplate.gameObject));
            AddFocusRoot(window.Dim.gameObject, 25, modal: true, first: resume, cancel: resume);

            var cursor = holder.gameObject.AddComponent<CursorController>();
            Wire(cursor, ("state", state), ("cameraController", cameraController), ("pauseMenu", pause),
                ("toggleCursorAction", PlayerAction("ToggleCursor")), ("pauseAction", PlayerAction("Pause")));
        }

        /// <summary>A slim sprint stamina bar above the bottom HUD, hidden while full.</summary>
        private static void CreateStaminaBar(Transform parent)
        {
            RectTransform bar = CreateRect("Stamina Bar", parent);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(260f, 12f);
            bar.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, ToolbarHeight + Margin + 30f);
            var group = bar.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = 0f;

            Image background = CreateImage("Background", bar, new Color(0f, 0f, 0f, 0.45f), false);
            background.sprite = UiSprite;
            background.type = Image.Type.Sliced;
            Stretch(background.rectTransform);
            Image fill = CreateImage("Fill", bar, new Color(0.35f, 0.85f, 0.5f), false);
            fill.sprite = UiSprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(fill.rectTransform, 2f);

            var staminaBar = bar.gameObject.AddComponent<StaminaBar>();
            Wire(staminaBar, ("group", group), ("fill", fill));
        }

        private static DebugOverlay CreateDebugOverlay(Transform parent)
        {
            RectTransform holder = CreateRect("Debug Overlay", parent);
            Stretch(holder);
            Image panel = CreateImage("Debug Panel", holder, new Color(0f, 0f, 0f, 0.7f), false);
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0f, 1f);
            panel.rectTransform.pivot = new Vector2(0f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(460f, 300f);
            panel.rectTransform.anchoredPosition = new Vector2(CenterLeft + 8f, -(SideTop + 8f));
            TMP_Text text = CreateText("Debug Text", panel.transform, string.Empty, 16f);
            text.alignment = TextAlignmentOptions.TopLeft;
            Stretch(text.rectTransform, 10f);

            var overlay = holder.gameObject.AddComponent<DebugOverlay>();
            Wire(overlay, ("panel", panel.gameObject), ("text", text));
            return overlay;
        }
    }
}
