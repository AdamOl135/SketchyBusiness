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
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    public static partial class ScrubbleSceneBuilder
    {
        // HUD regions at the 1920x1080 reference resolution (insets from the screen edges).
        private const float Margin = 16f;
        private const float TopBarHeight = 80f;
        private const float SideTop = Margin + TopBarHeight + Margin;
        private const float LeftPanelWidth = 330f;
        private const float RightPanelWidth = 460f;
        private const float CenterLeft = Margin + LeftPanelWidth + Margin;
        private const float ToolbarHeight = 120f;
        private static readonly Color HudPanelColor = new(0.18f, 0.2f, 0.28f, 0.85f);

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

            // Canvas systems (plain MonoBehaviours, no networking).
            var systems = new GameObject("Canvas Systems");
            var surface = systems.AddComponent<CanvasSurface>();
            var painter = systems.AddComponent<CanvasPainter>();
            var tools = systems.AddComponent<DrawingToolState>();
            var input = systems.AddComponent<DrawingInputController>();

            // The 3D theater: the canvas lives on its big screen.
            TheaterRefs theater = BuildTheater(surface);
            CameraModeController cameraController = CreateGameCamera(cameraConfig, theater);
            var pointer = theater.Screen.gameObject.AddComponent<ScreenSurfacePointer>();
            Wire(pointer, ("surface", theater.Screen), ("rayCamera", cameraController.GetComponent<Camera>()));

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
            SabotageRefs sabotage = BuildSabotage(match, controller, state, roster, cameraController, theater);

            var station = new GameObject("Drawer Station").AddComponent<DrawerStation>();
            var ceremony = new GameObject("Stage Ceremony").AddComponent<StageCeremony>();
            ScorePopups popups = CreateScorePopups();

            Canvas canvas = CreateCanvas("Game HUD");
            ConfirmDialog confirm;
            DrawingToolbar toolbar = CreateToolbar(canvas.transform);
            CreatePlayerList(canvas.transform, roster, state, controller, rules);
            CreateChat(canvas.transform, chat, rules);
            CreateControlsHint(canvas.transform);
            CreateSabotageHud(canvas.transform, sabotage, state);
            RectTransform overlays = CreateRect("Overlays", canvas.transform);
            Stretch(overlays);
            CreateLobbyOverlay(overlays, state, roster, controller);
            CreateWordChoiceOverlay(overlays, state, words);
            CreateBannerOverlay(overlays, state, roster, controller);
            DebugOverlay debugOverlay = CreateDebugOverlay(canvas.transform);
            confirm = CreateConfirmDialog(canvas.transform);
            Button settingsButton = CreateTopBar(canvas.transform, state, roster, words, confirm);
            CreateSettingsPanel(canvas.transform, settingsButton);
            CreateSabotageOverlay(sabotage.Controller, state);

            // Wiring.
            Wire(spawner, ("avatarPrefab", avatarPrefab.GetComponent<NetworkObject>()), ("spawnArea", theater.SpawnArea));
            Wire(guard, ("config", avatarConfig), ("bounds", theater.Bounds), ("spawnArea", theater.SpawnArea), ("podium", theater.Podium));
            WireArray(guard, "extraZones", theater.StagePlaces);
            Wire(ceremony, ("state", state), ("roster", roster), ("cameraController", cameraController), ("cameraConfig", cameraConfig),
                ("cameraPose", theater.CeremonyPose), ("spawnArea", theater.SpawnArea));
            WireArray(ceremony, "places", theater.StagePlaces);
            Wire(popups, ("roster", roster));
            Wire(station, ("state", state), ("podium", theater.Podium), ("spawnArea", theater.SpawnArea), ("cameraController", cameraController));
            Wire(surface, ("config", drawingConfig), ("stampMaterial", stampMaterial));
            Wire(painter, ("surface", surface), ("config", drawingConfig), ("palette", palette));
            Wire(tools, ("config", drawingConfig), ("palette", palette));
            Wire(input,
                ("view", pointer), ("painter", painter), ("tools", tools), ("config", drawingConfig),
                ("pointAction", ActionReference("Drawing", "Point")),
                ("drawAction", ActionReference("Drawing", "Draw")),
                ("toggleEraserAction", ActionReference("Drawing", "ToggleEraser")),
                ("brushSizeUpAction", ActionReference("Drawing", "BrushSizeUp")),
                ("brushSizeDownAction", ActionReference("Drawing", "BrushSizeDown")));
            SetBool(drawerRole, "hostIsDefaultDrawer", false);
            Wire(drawingSync, ("drawerRole", drawerRole), ("painter", painter), ("input", input), ("config", drawingConfig), ("palette", palette));
            Wire(chat, ("controller", controller));
            Wire(words, ("controller", controller), ("state", state));
            Wire(controller,
                ("state", state), ("roster", roster), ("chat", chat), ("words", words), ("drawerRole", drawerRole),
                ("drawingSync", drawingSync), ("rules", rules), ("library", library));
            Wire(toolbar, ("tools", tools), ("input", input), ("palette", palette), ("config", drawingConfig));
            SetFloat(toolbar, "disabledAlpha", 0f);
            Wire(debugOverlay, ("drawerRole", drawerRole), ("drawingSync", drawingSync), ("painter", painter), ("matchState", state),
                ("toggleAction", ActionReference("Debug", "ToggleOverlay")));

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        /// <summary>Round, word, timer, Settings and Leave. Returns the Settings button.</summary>
        private static Button CreateTopBar(Transform parent, MatchNetworkState state, MatchRoster roster, WordDelivery words, ConfirmDialog confirm)
        {
            Image bar = CreatePanel("Top Bar", parent, PanelColor);
            Place(bar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), Margin, -(Margin + TopBarHeight), Margin, Margin);
            AddHorizontalLayout(bar.gameObject, 12, 16f);

            TMP_Text round = CreateText("Round", bar.transform, string.Empty, 26f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            Size(round, 300f, 56f);
            TMP_Text word = CreateText("Word", bar.transform, string.Empty, 38f, FontStyles.Bold, TextAlignmentOptions.Center);
            word.characterSpacing = 4f;
            Size(word, height: 56f, flexibleWidth: 1f);
            TMP_Text timer = CreateText("Timer", bar.transform, string.Empty, 38f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(timer, 120f, 56f);
            Button settings = CreateTextButton("Settings", bar.transform, MatchText.Settings, Vector2.zero);
            Size(settings, 160f, 52f);
            Button leave = CreateTextButton("Leave", bar.transform, MatchText.Leave, Vector2.zero);
            Size(leave, 200f, 52f);

            var hud = bar.gameObject.AddComponent<MatchHud>();
            Wire(hud, ("state", state), ("roster", roster), ("words", words), ("roundText", round), ("wordText", word),
                ("timerText", timer), ("leaveButton", leave), ("leaveButtonLabel", leave.GetComponentInChildren<TMP_Text>()),
                ("confirmDialog", confirm));
            return settings;
        }

        private static CameraModeController CreateGameCamera(CameraRigConfig config, TheaterRefs theater)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetPositionAndRotation(theater.OverviewPose.position, theater.OverviewPose.rotation);
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            camera.fieldOfView = config.FollowFieldOfView;
            camera.nearClipPlane = 0.1f;
            cameraObject.AddComponent<AudioListener>();

            var controller = cameraObject.AddComponent<CameraModeController>();
            Wire(controller,
                ("config", config), ("screenFocus", theater.Screen), ("overviewPose", theater.OverviewPose),
                ("lookAction", PlayerAction("Look")), ("lookHoldAction", PlayerAction("LookHold")),
                ("zoomAction", PlayerAction("Zoom")), ("focusAction", PlayerAction("FocusScreen")));
            SetLayerMask(controller, "collisionMask", 1 << theater.EnvironmentLayer);
            return controller;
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

        private static void CreateControlsHint(Transform parent)
        {
            TMP_Text hint = CreateText("Controls Hint", parent, MatchText.ControlsHint, 17f, FontStyles.Normal, TextAlignmentOptions.Center);
            hint.color = new Color(1f, 1f, 1f, 0.7f);
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            Place(hint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), CenterLeft, -(SideTop + 28f), RightPanelWidth + 2f * Margin, SideTop);
        }

        private static DrawingToolbar CreateToolbar(Transform parent)
        {
            RectTransform bar = CreateRect("Toolbar", parent);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(1060f, ToolbarHeight);
            bar.anchoredPosition = new Vector2(0f, Margin);
            bar.gameObject.AddComponent<Image>().color = HudPanelColor;

            var group = bar.gameObject.AddComponent<CanvasGroup>();
            AddHorizontalLayout(bar.gameObject, 0, 24f, TextAnchor.MiddleCenter, false);

            RectTransform colors = CreateRect("Colors", bar);
            colors.sizeDelta = new Vector2(12 * 40f, 2 * 40f);
            var grid = colors.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(36f, 36f);
            grid.spacing = new Vector2(4f, 4f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 12;
            Button colorTemplate = CreateSimpleButton("Color Template", colors, new Vector2(36f, 36f), Color.white);

            RectTransform sizes = CreateRect("Sizes", bar);
            sizes.sizeDelta = new Vector2(5 * 50f, 46f);
            AddHorizontalLayout(sizes.gameObject, 0, 6f, TextAnchor.MiddleCenter, false);
            Button sizeTemplate = CreateSimpleButton("Size Template", sizes, new Vector2(44f, 44f), new Color(0.85f, 0.85f, 0.9f));
            Image dot = CreateImage("Dot", sizeTemplate.transform, Color.black, false);
            dot.sprite = KnobSprite;

            Button eraser = CreateTextButton("Eraser", bar, "Eraser", new Vector2(120f, 46f));
            Button clear = CreateTextButton("Clear", bar, "Clear", new Vector2(120f, 46f));

            var toolbar = bar.gameObject.AddComponent<DrawingToolbar>();
            Wire(toolbar,
                ("group", group), ("colorContainer", colors.transform), ("colorButtonTemplate", colorTemplate),
                ("sizeContainer", sizes.transform), ("sizeButtonTemplate", sizeTemplate),
                ("eraserButton", eraser), ("clearButton", clear));
            return toolbar;
        }

        private static void CreatePlayerList(Transform parent, MatchRoster roster, MatchNetworkState state, MatchController controller, MatchRulesConfig rules)
        {
            Image panel = CreatePanel("Players Panel", parent, HudPanelColor);
            Place(panel.rectTransform, Vector2.zero, new Vector2(0f, 1f), Margin, Margin, -(Margin + LeftPanelWidth), SideTop);
            AddVerticalLayout(panel.gameObject, 12, 8f);

            Size(CreateText("Header", panel.transform, "Players", 26f, FontStyles.Bold), height: 36f);
            RectTransform content = CreateScrollList("Player List", panel.transform, out ScrollRect scroll, 4f);
            Size(scroll, flexibleHeight: 1f);

            // Entry template.
            Image row = CreateImage("Player Template", content, new Color(1f, 1f, 1f, 0.06f));
            Size(row, height: 60f);
            AddHorizontalLayout(row.gameObject, 6, 8f);

            Image highlight = CreateImage("Highlight", row.transform, new Color(0.25f, 0.6f, 0.35f, 0.35f), false);
            Stretch(highlight.rectTransform);
            highlight.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            Image avatarImage = CreateImage("Avatar", row.transform, Color.gray, false);
            avatarImage.sprite = KnobSprite;
            Size(avatarImage, 44f, 44f);
            TMP_Text initials = CreateText("Initials", avatarImage.transform, "?", 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(initials.rectTransform);
            var avatar = avatarImage.gameObject.AddComponent<PlayerAvatarView>();
            Wire(avatar, ("background", avatarImage), ("initials", initials));

            RectTransform labels = CreateRect("Labels", row.transform);
            AddVerticalLayout(labels.gameObject, 0, 0f);
            Size(labels, flexibleWidth: 1f);
            TMP_Text nameText = CreateText("Name", labels, "Player", 20f, FontStyles.Bold);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Truncate;
            Size(nameText, height: 26f);
            TMP_Text statusText = CreateText("Status", labels, string.Empty, 16f);
            Size(statusText, height: 22f);

            // Score above ping in one narrow column.
            RectTransform numbers = CreateRect("Numbers", row.transform);
            AddVerticalLayout(numbers.gameObject, 0, 0f);
            Size(numbers, 76f, 48f);
            TMP_Text scoreText = CreateText("Score", numbers, string.Empty, 17f, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            scoreText.textWrappingMode = TextWrappingModes.NoWrap;
            Size(scoreText, height: 26f);
            TMP_Text pingText = CreateText("Ping", numbers, string.Empty, 13f, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            pingText.textWrappingMode = TextWrappingModes.NoWrap;
            Size(pingText, height: 20f);
            Button kick = CreateTextButton("Kick", row.transform, "Kick", Vector2.zero, 14f);
            Size(kick, 46f, 30f);

            var entry = row.gameObject.AddComponent<PlayerEntryView>();
            Wire(entry, ("avatar", avatar), ("nameText", nameText), ("statusText", statusText), ("pingText", pingText),
                ("kickButton", kick), ("highlight", highlight), ("scoreText", scoreText));

            var list = panel.gameObject.AddComponent<PlayerListView>();
            Wire(list, ("roster", roster), ("state", state), ("controller", controller), ("rules", rules),
                ("container", content), ("entryTemplate", entry));
        }

        private static void CreateChat(Transform parent, MatchChat chat, MatchRulesConfig rules)
        {
            Image panel = CreatePanel("Chat Panel", parent, HudPanelColor);
            Place(panel.rectTransform, new Vector2(1f, 0f), Vector2.one, -(Margin + RightPanelWidth), Margin, Margin, SideTop);
            AddVerticalLayout(panel.gameObject, 12, 8f);

            Size(CreateText("Header", panel.transform, "Chat & guesses", 26f, FontStyles.Bold), height: 36f);
            RectTransform content = CreateScrollList("Chat Log", panel.transform, out ScrollRect scroll, 0f);
            Size(scroll, flexibleHeight: 1f);
            TMP_Text log = CreateText("Log", content, string.Empty, 19f);
            log.richText = true;

            RectTransform inputRow = CreateRect("Input Row", panel.transform);
            AddHorizontalLayout(inputRow.gameObject, 0, 8f);
            Size(inputRow, height: 52f);
            TMP_InputField field = CreateInputField("Chat Input", inputRow, MatchText.ChatPlaceholder, 20f);
            Size(field, height: 52f, flexibleWidth: 1f);
            Button send = CreateTextButton("Send", inputRow, MatchText.Send, Vector2.zero);
            Size(send, 100f, 52f);

            var chatView = panel.gameObject.AddComponent<ChatView>();
            Wire(chatView, ("chat", chat), ("rules", rules), ("log", log), ("scroll", scroll), ("input", field), ("sendButton", send),
                ("focusChatAction", PlayerAction("FocusChat")));
        }

        private static void CreateLobbyOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller)
        {
            RectTransform holder = CreateRect("Lobby Overlay", parent);
            Stretch(holder);
            // Docked at the bottom so players can still see the room and walk around while waiting.
            Image root = CreatePanel("Lobby Root", holder, HudPanelColor);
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
            TMP_InputField customAddress = CreateInputField("Custom Address", addressRow, "or type your public IP", 18f);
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
            AddHorizontalLayout(toggles.gameObject, 0, 24f);
            Size(toggles, height: 34f);
            Toggle customOnly = CreateToggle("Custom Only", toggles, MatchText.CustomWordsOnly);
            Size(customOnly, 250f, 36f);
            Toggle filter = CreateToggle("Chat Filter", toggles, MatchText.ChatFilter);
            Size(filter, 190f, 36f);
            Button sabotageMode = CreateTextButton("Sabotage Mode", toggles, MatchText.SabotageButton(SabotageMode.Normal), Vector2.zero, 18f);
            Size(sabotageMode, 240f, 36f);

            RectTransform customGroup = CreateRect("Custom Words", root.transform);
            AddHorizontalLayout(customGroup.gameObject, 0, 10f);
            Size(customGroup, height: 40f);
            Size(CreateText("Label", customGroup, MatchText.CustomWordsLabel, 16f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft), 250f, 38f);
            TMP_InputField customWords = CreateInputField("Words Field", customGroup, "pizza, rocket, haunted house", 16f);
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
            Size(start, 280f, 52f);
            Button ready = CreateTextButton("Ready", buttons, MatchText.MarkReady, Vector2.zero, 24f);
            Size(ready, 280f, 52f);

            var settingsView = root.gameObject.AddComponent<LobbySettingsView>();
            Wire(settingsView, ("controller", controller), ("customWordsOnlyToggle", customOnly), ("chatFilterToggle", filter),
                ("sabotageButton", sabotageMode), ("sabotageLabel", sabotageMode.GetComponentInChildren<TMP_Text>()),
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
            Image root = CreatePanel("Word Choice Root", holder, OverlayColor);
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

            var panel = holder.gameObject.AddComponent<WordChoicePanel>();
            Wire(panel, ("state", state), ("root", root.gameObject), ("words", words), ("title", title), ("timerText", timer),
                ("buttonContainer", buttons), ("choiceTemplate", template));
        }

        private static void CreateBannerOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller)
        {
            RectTransform holder = CreateRect("Banner Overlay", parent);
            Stretch(holder);
            Image root = CreatePanel("Banner Root", holder, OverlayColor);
            // Bottom centre, so the stage (game-over ceremony) and the screen stay visible above it.
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            root.rectTransform.pivot = new Vector2(0.5f, 0f);
            root.rectTransform.anchoredPosition = new Vector2(0f, Margin);
            root.rectTransform.sizeDelta = new Vector2(820f, 460f);
            AddVerticalLayout(root.gameObject, 28, 16f, TextAnchor.MiddleCenter);

            TMP_Text title = CreateText("Title", root.transform, string.Empty, 48f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(title, height: 80f);
            TMP_Text body = CreateText("Body", root.transform, string.Empty, 28f, FontStyles.Normal, TextAlignmentOptions.Center);
            Size(body, height: 230f);
            Button back = CreateTextButton("Back To Lobby", root.transform, MatchText.BackToLobby, Vector2.zero, 24f);
            Size(back, 320f, 60f);

            var panel = holder.gameObject.AddComponent<PhaseBannerPanel>();
            Wire(panel, ("state", state), ("root", root.gameObject), ("controller", controller), ("roster", roster), ("title", title),
                ("body", body), ("backToLobbyButton", back));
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
