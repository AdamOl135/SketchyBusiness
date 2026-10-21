using Scrubble.Drawing;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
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
        // Screen regions at the 1920x1080 reference resolution (insets from the screen edges).
        private const float Margin = 16f;
        private const float TopBarHeight = 80f;
        private const float SideTop = Margin + TopBarHeight + Margin;
        private const float LeftPanelWidth = 320f;
        private const float RightPanelWidth = 536f;
        private const float CenterLeft = Margin + LeftPanelWidth + Margin;
        private const float CenterRight = Margin + RightPanelWidth + Margin;
        private const float ToolbarHeight = 120f;

        private static void BuildGameScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var drawingConfig = AssetDatabase.LoadAssetAtPath<DrawingConfig>(DrawingConfigPath);
            var palette = AssetDatabase.LoadAssetAtPath<ColorPalette>(PalettePath);
            var rules = AssetDatabase.LoadAssetAtPath<MatchRulesConfig>(MatchRulesPath);
            var library = AssetDatabase.LoadAssetAtPath<WordLibrary>(WordLibraryPath);
            var stampMaterial = AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath);

            CreateBootstrapGuard();
            CreateCamera();
            CreateEventSystem();

            // Canvas systems (plain MonoBehaviours, no networking).
            var systems = new GameObject("Canvas Systems");
            var surface = systems.AddComponent<CanvasSurface>();
            var painter = systems.AddComponent<CanvasPainter>();
            var tools = systems.AddComponent<DrawingToolState>();
            var input = systems.AddComponent<DrawingInputController>();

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

            Canvas canvas = CreateCanvas("Game Canvas");
            Image background = CreateImage("Background", canvas.transform, BackgroundColor, false);
            Stretch(background.rectTransform);

            ConfirmDialog confirm;
            CanvasView view = CreateCanvasView(canvas.transform, surface, drawingConfig);
            DrawingToolbar toolbar = CreateToolbar(canvas.transform);
            CreatePlayerList(canvas.transform, roster, state, controller, rules);
            CreateChat(canvas.transform, chat, rules);
            RectTransform overlays = CreateRect("Overlays", canvas.transform);
            Place(overlays, Vector2.zero, Vector2.one, CenterLeft, Margin, CenterRight, SideTop);
            CreateLobbyOverlay(overlays, state, roster, controller);
            CreateWordChoiceOverlay(overlays, state, words);
            CreateBannerOverlay(overlays, state, controller);
            DebugOverlay debugOverlay = CreateDebugOverlay(canvas.transform);
            confirm = CreateConfirmDialog(canvas.transform);
            CreateTopBar(canvas.transform, state, roster, words, confirm);

            // Wiring.
            Wire(surface, ("config", drawingConfig), ("stampMaterial", stampMaterial));
            Wire(painter, ("surface", surface), ("config", drawingConfig), ("palette", palette));
            Wire(tools, ("config", drawingConfig), ("palette", palette));
            Wire(input,
                ("view", view), ("painter", painter), ("tools", tools), ("config", drawingConfig),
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
            Wire(debugOverlay, ("drawerRole", drawerRole), ("drawingSync", drawingSync), ("painter", painter), ("matchState", state),
                ("toggleAction", ActionReference("Debug", "ToggleOverlay")));

            EditorSceneManager.SaveScene(scene, GameScenePath);
        }

        private static void CreateTopBar(Transform parent, MatchNetworkState state, MatchRoster roster, WordDelivery words, ConfirmDialog confirm)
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
            Button leave = CreateTextButton("Leave", bar.transform, MatchText.Leave, Vector2.zero);
            Size(leave, 200f, 52f);

            var hud = bar.gameObject.AddComponent<MatchHud>();
            Wire(hud, ("state", state), ("roster", roster), ("words", words), ("roundText", round), ("wordText", word),
                ("timerText", timer), ("leaveButton", leave), ("leaveButtonLabel", leave.GetComponentInChildren<TMP_Text>()),
                ("confirmDialog", confirm));
        }

        private static CanvasView CreateCanvasView(Transform parent, CanvasSurface surface, DrawingConfig drawingConfig)
        {
            RectTransform area = CreateRect("Canvas Area", parent);
            Place(area, Vector2.zero, Vector2.one, CenterLeft, Margin + ToolbarHeight + Margin, CenterRight, SideTop);

            RectTransform frame = CreateRect("Canvas Frame", area);
            Stretch(frame);
            var fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = drawingConfig.CanvasSize.x / (float)drawingConfig.CanvasSize.y;

            RawImage artwork = CreateRawImage("Artwork Layer", frame, true);
            RawImage overlay = CreateRawImage("Overlay Layer", frame, false);

            var view = frame.gameObject.AddComponent<CanvasView>();
            Wire(view, ("surface", surface), ("artworkImage", artwork), ("overlayImage", overlay));
            return view;
        }

        private static DrawingToolbar CreateToolbar(Transform parent)
        {
            RectTransform bar = CreateRect("Toolbar", parent);
            Place(bar, Vector2.zero, new Vector2(1f, 0f), CenterLeft, Margin, CenterRight, -(Margin + ToolbarHeight));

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
            Image panel = CreatePanel("Players Panel", parent, PanelColor);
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

            TMP_Text pingText = CreateText("Ping", row.transform, string.Empty, 15f, FontStyles.Normal, TextAlignmentOptions.MidlineRight);
            Size(pingText, 72f, 40f);
            Button kick = CreateTextButton("Kick", row.transform, "Kick", Vector2.zero, 15f);
            Size(kick, 52f, 32f);

            var entry = row.gameObject.AddComponent<PlayerEntryView>();
            Wire(entry, ("avatar", avatar), ("nameText", nameText), ("statusText", statusText), ("pingText", pingText),
                ("kickButton", kick), ("highlight", highlight));

            var list = panel.gameObject.AddComponent<PlayerListView>();
            Wire(list, ("roster", roster), ("state", state), ("controller", controller), ("rules", rules),
                ("container", content), ("entryTemplate", entry));
        }

        private static void CreateChat(Transform parent, MatchChat chat, MatchRulesConfig rules)
        {
            Image panel = CreatePanel("Chat Panel", parent, PanelColor);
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
            Wire(chatView, ("chat", chat), ("rules", rules), ("log", log), ("scroll", scroll), ("input", field), ("sendButton", send));
        }

        private static void CreateLobbyOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller)
        {
            RectTransform holder = CreateRect("Lobby Overlay", parent);
            Stretch(holder);
            Image root = CreatePanel("Lobby Root", holder, OverlayColor);
            Stretch(root.rectTransform);
            AddVerticalLayout(root.gameObject, 28, 10f);

            Size(CreateText("Title", root.transform, MatchText.LobbyTitle, 40f, FontStyles.Bold), height: 50f);

            // Join code (host).
            RectTransform codeRow = CreateRect("Join Code", root.transform);
            AddHorizontalLayout(codeRow.gameObject, 0, 16f);
            Size(codeRow, height: 60f);
            Size(CreateText("Label", codeRow, MatchText.JoinCodeLabel, 24f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft), 160f, 56f);
            TMP_Text code = CreateText("Code", codeRow, "-----", 44f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            code.characterSpacing = 6f;
            Size(code, height: 56f, flexibleWidth: 1f);
            Button copy = CreateTextButton("Copy", codeRow, MatchText.Copy, Vector2.zero);
            Size(copy, 140f, 52f);

            // Direct-IP address picker (host).
            RectTransform addressGroup = CreateRect("Address", root.transform);
            AddVerticalLayout(addressGroup.gameObject, 0, 4f);
            Size(addressGroup, height: 80f);
            RectTransform addressRow = CreateRect("Row", addressGroup);
            AddHorizontalLayout(addressRow.gameObject, 0, 12f);
            Size(addressRow, height: 46f);
            TMP_Dropdown dropdown = CreateDropdown("Address Dropdown", addressRow);
            Size(dropdown, 320f, 44f);
            TMP_InputField customAddress = CreateInputField("Custom Address", addressRow, "or type your public IP", 20f);
            Size(customAddress, height: 44f, flexibleWidth: 1f);
            TMP_Text hint = CreateText("Hint", addressGroup, string.Empty, 16f, FontStyles.Italic);
            Size(hint, height: 24f);

            // Settings.
            RectTransform grid = CreateRect("Settings Grid", root.transform);
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(440f, 46f);
            gridLayout.spacing = new Vector2(24f, 6f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 2;
            Size(grid, height: 3 * 52f);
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
            Size(toggles, height: 40f);
            Toggle customOnly = CreateToggle("Custom Only", toggles, MatchText.CustomWordsOnly);
            Size(customOnly, 300f, 36f);
            Toggle filter = CreateToggle("Chat Filter", toggles, MatchText.ChatFilter);
            Size(filter, 300f, 36f);

            RectTransform customGroup = CreateRect("Custom Words", root.transform);
            AddVerticalLayout(customGroup.gameObject, 0, 4f);
            Size(customGroup, height: 130f);
            Size(CreateText("Label", customGroup, MatchText.CustomWordsLabel, 18f), height: 24f);
            TMP_InputField customWords = CreateInputField("Words Field", customGroup, "pizza, rocket, haunted house", 18f, true);
            Size(customWords, height: 96f);
            TMP_Text wordCount = CreateText("Word Count", root.transform, string.Empty, 18f, FontStyles.Italic);
            Size(wordCount, height: 24f);

            TMP_Text notice = CreateText("Notice", root.transform, string.Empty, 20f, FontStyles.Bold);
            notice.color = new Color(1f, 0.75f, 0.35f);
            Size(notice, height: 28f);
            TMP_Text status = CreateText("Status", root.transform, string.Empty, 20f, FontStyles.Italic);
            Size(status, height: 28f);

            RectTransform buttons = CreateRect("Buttons", root.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 24f, TextAnchor.MiddleCenter);
            Size(buttons, height: 64f);
            Button start = CreateTextButton("Start", buttons, MatchText.Start, Vector2.zero, 26f);
            Size(start, 320f, 60f);
            Button ready = CreateTextButton("Ready", buttons, MatchText.MarkReady, Vector2.zero, 26f);
            Size(ready, 320f, 60f);

            var settingsView = root.gameObject.AddComponent<LobbySettingsView>();
            Wire(settingsView, ("controller", controller), ("customWordsOnlyToggle", customOnly), ("chatFilterToggle", filter),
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
            TMP_Text label = CreateText("Label", row.transform, field.ToString(), 20f, FontStyles.Normal, TextAlignmentOptions.MidlineLeft);
            Size(label, height: 40f, flexibleWidth: 1f);
            Button minus = CreateTextButton("Minus", row.transform, "-", Vector2.zero, 24f);
            Size(minus, 44f, 38f);
            TMP_Text value = CreateText("Value", row.transform, "0", 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(value, 64f, 38f);
            Button plus = CreateTextButton("Plus", row.transform, "+", Vector2.zero, 24f);
            Size(plus, 44f, 38f);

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

        private static void CreateBannerOverlay(Transform parent, MatchNetworkState state, MatchController controller)
        {
            RectTransform holder = CreateRect("Banner Overlay", parent);
            Stretch(holder);
            Image root = CreatePanel("Banner Root", holder, OverlayColor);
            root.rectTransform.anchorMin = root.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            root.rectTransform.sizeDelta = new Vector2(820f, 320f);
            AddVerticalLayout(root.gameObject, 28, 16f, TextAnchor.MiddleCenter);

            TMP_Text title = CreateText("Title", root.transform, string.Empty, 48f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(title, height: 80f);
            TMP_Text body = CreateText("Body", root.transform, string.Empty, 28f, FontStyles.Normal, TextAlignmentOptions.Center);
            Size(body, height: 70f);
            Button back = CreateTextButton("Back To Lobby", root.transform, MatchText.BackToLobby, Vector2.zero, 24f);
            Size(back, 320f, 60f);

            var panel = holder.gameObject.AddComponent<PhaseBannerPanel>();
            Wire(panel, ("state", state), ("root", root.gameObject), ("controller", controller), ("title", title), ("body", body),
                ("backToLobbyButton", back));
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
