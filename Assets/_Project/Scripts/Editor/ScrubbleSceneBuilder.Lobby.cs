using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>The lobby window and the compact word choice and results dialogs, in the Settings style (see <c>ScrubbleSceneBuilder.UiKit.cs</c>).</summary>
    public static partial class ScrubbleSceneBuilder
    {
        /// <summary>The lobby as a big window; returns its Customize button.</summary>
        private static Button CreateLobbyOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller, out LobbyPanel lobby)
        {
            Kit kit = LoadKit();
            SettingsStyle style = kit.Style;

            RectTransform holder = CreateRect("Lobby Overlay", parent);
            Stretch(holder);
            lobby = holder.gameObject.AddComponent<LobbyPanel>();
            // Shown for as long as the lobby phase lasts; the window inside it can be hidden so players can walk around.
            RectTransform root = CreateRect("Lobby Root", holder);
            Stretch(root);
            WindowParts window = KitWindow(kit, root, "Lobby Window", MatchText.LobbyTitle, null, MatchText.HideLobby);
            // Over the busy game screen (players, chat): fully opaque, so the HUD does not show through.
            Color solid = window.Dim.color;
            solid.a = 1f;
            window.Dim.color = solid;

            // ---------- Left: the players, Settings, Leave ----------
            RectTransform playerArea = CreateRect("Players", window.Dim.transform);
            Corner(playerArea, new Vector2(0f, 1f), new Vector2(440f, 540f), new Vector2(110f, -200f));
            RectTransform playerList = KitScrollPage(kit, "Player List", playerArea, 6f, out ScrollRect _);
            Image rowTemplate = KitPanel("Player Template", playerList, style.rowA);
            Size(rowTemplate, height: 60f);
            TMP_Text rowName = KitText(kit, "Name", rowTemplate.transform, "?", style.rowFontSize - 2f, style.text, TextAlignmentOptions.MidlineLeft);
            rowName.textWrappingMode = TextWrappingModes.NoWrap;
            rowName.overflowMode = TextOverflowModes.Ellipsis;
            Place(rowName.rectTransform, Vector2.zero, Vector2.one, 18f, 0f, 190f, 0f);
            TMP_Text rowStatus = KitText(kit, "Status", rowTemplate.transform, string.Empty, style.rowFontSize - 4f, style.mutedText, TextAlignmentOptions.MidlineRight);
            rowStatus.textWrappingMode = TextWrappingModes.NoWrap;
            Place(rowStatus.rectTransform, Vector2.zero, Vector2.one, 214f, 0f, 16f, 0f);

            GlowButton settings = KitButton(kit, "Settings", window.Dim.transform, MatchText.Settings, highlight: false, fontSize: 30f);
            Corner(settings.targetGraphic.rectTransform, new Vector2(0f, 0f), new Vector2(280f, 64f), new Vector2(110f, 166f));
            GlowButton leave = KitButton(kit, "Leave", window.Dim.transform, MatchText.Leave, highlight: false, fontSize: 30f);
            Corner(leave.targetGraphic.rectTransform, new Vector2(0f, 0f), new Vector2(280f, 64f), new Vector2(110f, 244f));

            GlowButton open = KitButton(kit, "Open Lobby", root, MatchText.OpenLobby, highlight: true, fontSize: 32f);
            Corner(open.targetGraphic.rectTransform, new Vector2(0.5f, 0f), new Vector2(460f, 76f), new Vector2(-230f, 40f));
            open.targetGraphic.rectTransform.pivot = new Vector2(0.5f, 0f);
            open.targetGraphic.rectTransform.anchoredPosition = new Vector2(0f, 40f);
            open.gameObject.SetActive(false);

            // ---------- Right: actions at the bottom, the rules and the join code above ----------
            Transform content = window.Content;
            GlowButton start = KitButton(kit, "Start", content, MatchText.Start, highlight: true, fontSize: 38f);
            Corner(start.targetGraphic.rectTransform, new Vector2(1f, 0f), new Vector2(340f, 84f), Vector2.zero);
            GlowButton ready = KitButton(kit, "Ready", content, MatchText.MarkReady, highlight: true, fontSize: 38f);
            Corner(ready.targetGraphic.rectTransform, new Vector2(1f, 0f), new Vector2(340f, 84f), Vector2.zero);
            GlowButton customize = KitButton(kit, "Customize", content, MatchText.Customize, highlight: false, fontSize: 32f);
            Corner(customize.targetGraphic.rectTransform, new Vector2(1f, 0f), new Vector2(260f, 84f), new Vector2(-360f, 0f));

            RectTransform messages = CreateRect("Messages", content);
            Corner(messages, new Vector2(0f, 0f), new Vector2(520f, 90f), Vector2.zero);
            AddVerticalLayout(messages.gameObject, 0, 4f, TextAnchor.LowerLeft);
            TMP_Text notice = KitText(kit, "Notice", messages, string.Empty, 26f, new Color(1f, 0.75f, 0.35f), TextAlignmentOptions.MidlineLeft);
            Size(notice, height: 40f);
            TMP_Text status = KitText(kit, "Status", messages, string.Empty, 26f, style.mutedText, TextAlignmentOptions.MidlineLeft);
            Size(status, height: 40f);

            RectTransform rules = CreateRect("Rules", content);
            Place(rules, Vector2.zero, Vector2.one, 0f, 110f, 0f, 0f);
            RectTransform list = KitScrollPage(kit, "Lobby Page", rules, 6f, out ScrollRect _);
            int row = 0;

            // The join code (host).
            RectTransform codeGroup = CreateRect("Join Code", list);
            AddVerticalLayout(codeGroup.gameObject, 0, 6f);
            KitRow(kit, codeGroup, MatchText.JoinCodeLabel, row++, out RectTransform codeHost, 620f);
            TMP_Text code = KitText(kit, "Code", codeHost, "-----", 40f, style.accent, TextAlignmentOptions.MidlineLeft);
            code.fontStyle = FontStyles.Bold;
            code.characterSpacing = 6f;
            code.textWrappingMode = TextWrappingModes.NoWrap;
            Place(code.rectTransform, Vector2.zero, Vector2.one, 10f, 0f, 170f, 0f);
            GlowButton copy = KitButton(kit, "Copy", codeHost, MatchText.Copy, highlight: false, fontSize: 28f);
            Corner(copy.targetGraphic.rectTransform, new Vector2(1f, 0.5f), new Vector2(160f, 46f), Vector2.zero);

            // The address people connect to (direct IP only).
            RectTransform addressGroup = CreateRect("Address", list);
            AddVerticalLayout(addressGroup.gameObject, 0, 6f);
            RectTransform addressRow = KitRow(kit, addressGroup, MatchText.LobbyAddress, row++, out RectTransform addressHost, 620f);
            ListPickerControl addressPicker = KitListPicker(kit, addressRow, addressHost, null);
            KitRow(kit, addressGroup, MatchText.PublicIpLabel, row++, out RectTransform publicHost, 620f);
            TMP_InputField customAddress = KitInputField(kit, publicHost, MatchText.PublicIpPlaceholder);
            TMP_Text hint = KitText(kit, "Hint", addressGroup, string.Empty, 22f, style.mutedText, TextAlignmentOptions.TopLeft);
            hint.margin = new Vector4(26f, 0f, 26f, 0f);
            Size(hint, height: 64f);

            // The rules.
            KitSection(kit, list, MatchText.LobbyRules);
            MatchSettingField[] fields =
            {
                MatchSettingField.Rounds, MatchSettingField.DrawSeconds, MatchSettingField.ChooseSeconds,
                MatchSettingField.WordChoices, MatchSettingField.Hints, MatchSettingField.MaxPlayers
            };
            var steppers = new Object[fields.Length];
            for (int i = 0; i < fields.Length; i++)
            {
                RectTransform stripe = KitRow(kit, list, MatchText.SettingLabel(fields[i]), row++, out RectTransform host);
                StepperControl control = KitStepper(kit, stripe, host, null);
                var setting = stripe.gameObject.AddComponent<SettingStepper>();
                SetEnum(setting, "field", (int)fields[i]);
                Wire(setting, ("label", stripe.Find("Label").GetComponent<TMP_Text>()), ("stepper", control));
                steppers[i] = setting;
            }
            RectTransform sabotageRow = KitRow(kit, list, MatchText.SabotageRow, row++, out RectTransform sabotageHost);
            StepperControl sabotage = KitStepper(kit, sabotageRow, sabotageHost, null);
            RectTransform viewRow = KitRow(kit, list, MatchText.CameraView, row++, out RectTransform viewHost);
            StepperControl view = KitStepper(kit, viewRow, viewHost, null);
            RectTransform mapRow = KitRow(kit, list, MatchText.MapRow, row++, out RectTransform mapHost);
            StepperControl map = KitStepper(kit, mapRow, mapHost, null);
            SwitchControl chatFilter = AddSwitch(kit, list, ref row, MatchText.ChatFilter, null);
            SwitchControl customOnly = AddSwitch(kit, list, ref row, MatchText.CustomWordsOnly, null);

            RectTransform wordsGroup = CreateRect("Custom Words", list);
            AddVerticalLayout(wordsGroup.gameObject, 0, 6f);
            KitRow(kit, wordsGroup, MatchText.CustomWordsRow, row++, out RectTransform wordsHost, 620f);
            TMP_InputField customWords = KitInputField(kit, wordsHost, MatchText.CustomWordsPlaceholder);
            TMP_Text wordCount = KitText(kit, "Word Count", list, string.Empty, 24f, style.mutedText, TextAlignmentOptions.MidlineLeft);
            wordCount.margin = new Vector4(26f, 0f, 0f, 0f);
            Size(wordCount, height: 40f);

            // The list that the address picker opens, over the window.
            ListPickerPopup popup = KitPickerPopup(kit, window.Dim.transform);
            Wire(addressPicker, ("popup", popup));

            var settingsView = window.Holder.gameObject.AddComponent<LobbySettingsView>();
            Wire(settingsView, ("controller", controller), ("customWordsOnlySwitch", customOnly), ("chatFilterSwitch", chatFilter),
                ("sabotageStepper", sabotage), ("viewStepper", view), ("maps", AssetDatabase.LoadAssetAtPath<MapCatalog>(MapCatalogPath)),
                ("mapStepper", map), ("mapRow", mapRow.gameObject), ("customWordsGroup", wordsGroup.gameObject),
                ("customWordsField", customWords), ("customWordCountText", wordCount));
            WireArray(settingsView, "steppers", steppers);

            Wire(lobby,
                ("state", state), ("root", root.gameObject), ("controller", controller), ("roster", roster), ("settingsView", settingsView),
                ("window", window.Window), ("style", style), ("playerRowTemplate", rowTemplate.gameObject),
                ("leaveButton", leave), ("settingsButton", settings), ("openButton", open),
                ("joinCodeGroup", codeGroup.gameObject), ("joinCodeText", code), ("copyButton", copy),
                ("copyButtonLabel", copy.GetComponentInChildren<TMP_Text>()),
                ("addressGroup", addressGroup.gameObject), ("addressPicker", addressPicker), ("customAddressField", customAddress),
                ("addressHint", hint), ("startButton", start), ("readyButton", ready),
                ("readyButtonLabel", ready.GetComponentInChildren<TMP_Text>()), ("statusText", status), ("noticeText", notice));
            // Modal while the window is open; hiding it (Esc / B) gives the room back to the players.
            AddFocusRoot(window.Dim.gameObject, 10, modal: true, first: customize, cancel: window.Back);
            return customize;
        }

        private static void CreateWordChoiceOverlay(Transform parent, MatchNetworkState state, WordDelivery words)
        {
            Kit kit = LoadKit();
            SettingsStyle style = kit.Style;
            RectTransform holder = CreateRect("Word Choice Overlay", parent);
            Stretch(holder);
            Image frame = KitPanel("Word Choice Root", holder, style.panelBorder, raycastTarget: true);
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            frame.rectTransform.sizeDelta = new Vector2(940f, 380f);
            Image body = KitPanel("Body", frame.transform, style.panel);
            Stretch(body.rectTransform, 5f);
            AddVerticalLayout(body.gameObject, 30, 14, TextAnchor.MiddleCenter);

            TMP_Text title = KitText(kit, "Title", body.transform, MatchText.ChooseAWord, 46f, style.accent, TextAlignmentOptions.Center, outlined: true);
            Size(title, height: 70f);
            TMP_Text timer = KitText(kit, "Timer", body.transform, string.Empty, 40f, style.text, TextAlignmentOptions.Center);
            Size(timer, height: 56f);
            RectTransform buttons = CreateRect("Choices", body.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 18f, TextAnchor.MiddleCenter);
            Size(buttons, height: 100f);
            GlowButton template = KitButton(kit, "Choice Template", buttons, "word", highlight: false, fontSize: 36f);
            Size(template.targetGraphic.rectTransform, 270f, 90f);

            AddFocusRoot(frame.gameObject, 20, modal: false);
            var panel = holder.gameObject.AddComponent<WordChoicePanel>();
            Wire(panel, ("state", state), ("root", frame.gameObject), ("words", words), ("focusRoot", frame.GetComponent<FocusRoot>()),
                ("title", title), ("timerText", timer), ("buttonContainer", buttons), ("choiceTemplate", template));
        }

        private static void CreateBannerOverlay(Transform parent, MatchNetworkState state, MatchRoster roster, MatchController controller)
        {
            Kit kit = LoadKit();
            SettingsStyle style = kit.Style;
            RectTransform holder = CreateRect("Banner Overlay", parent);
            Stretch(holder);
            Image frame = KitPanel("Banner Root", holder, style.panelBorder, raycastTarget: true);
            // Bottom centre, so the stage (game-over ceremony) and the screen stay visible above it.
            frame.rectTransform.anchorMin = frame.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            frame.rectTransform.pivot = new Vector2(0.5f, 0f);
            frame.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            frame.rectTransform.sizeDelta = Theme.BannerSize;
            Image body = KitPanel("Body", frame.transform, style.panel);
            Stretch(body.rectTransform, 5f);
            AddVerticalLayout(body.gameObject, 18, 10f, TextAnchor.MiddleCenter);

            TMP_Text title = KitText(kit, "Title", body.transform, string.Empty, 40f, style.accent, TextAlignmentOptions.Center, outlined: true);
            Size(title, height: 56f);
            TMP_Text bodyText = KitText(kit, "Body", body.transform, string.Empty, 26f, style.text, TextAlignmentOptions.Center);
            bodyText.enableAutoSizing = true;
            bodyText.fontSizeMin = 16f;
            bodyText.fontSizeMax = 26f;
            Size(bodyText, height: Theme.BannerSize.y - 170f);
            GlowButton back = KitButton(kit, "Back To Lobby", body.transform, MatchText.BackToLobby, highlight: true, fontSize: 28f);
            Size(back.targetGraphic.rectTransform, 340f, 56f);

            AddFocusRoot(frame.gameObject, 10, modal: false, first: back);
            var panel = holder.gameObject.AddComponent<PhaseBannerPanel>();
            Wire(panel, ("state", state), ("root", frame.gameObject), ("controller", controller), ("roster", roster), ("title", title),
                ("body", bodyText), ("backToLobbyButton", back));
        }
    }
}
