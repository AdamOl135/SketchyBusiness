using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;

namespace Scrubble.UI
{
    /// <summary>
    /// Every player-facing match string, looked up by key in the "UI" string table (Unity Localization; the English
    /// text lives in the table). Formatting that depends on game data lives here too, with the wording in the table.
    /// </summary>
    public static class MatchText
    {
        public static string LobbyTitle => Loc.Get(nameof(LobbyTitle));
        public static string WaitingForHost => Loc.Get(nameof(WaitingForHost));
        public static string Ready => Loc.Get(nameof(Ready));
        public static string NotReady => Loc.Get(nameof(NotReady));
        public static string MarkReady => Loc.Get(nameof(MarkReady));
        public static string MarkNotReady => Loc.Get(nameof(MarkNotReady));
        public static string Start => Loc.Get(nameof(Start));
        public static string HostLabel => Loc.Get(nameof(HostLabel));
        public static string Drawing => Loc.Get(nameof(Drawing));
        public static string GuessedLabel => Loc.Get(nameof(GuessedLabel));
        public static string ChooseAWord => Loc.Get(nameof(ChooseAWord));
        public static string BackToLobby => Loc.Get(nameof(BackToLobby));
        public static string GameOverTitle => Loc.Get(nameof(GameOverTitle));
        public static string SaboteurLabel => Loc.Get(nameof(SaboteurLabel));
        public static string NoPointsThisTurn => Loc.Get(nameof(NoPointsThisTurn));
        public static string DrawerSuffix => Loc.Get(nameof(DrawerSuffix));
        public static string Leave => Loc.Get(nameof(Leave));
        public static string CloseLobby => Loc.Get(nameof(CloseLobby));
        public static string ConfirmCloseLobby => Loc.Get(nameof(ConfirmCloseLobby));
        public static string ConfirmEndGame => Loc.Get(nameof(ConfirmEndGame));
        public static string ConfirmLeaveGame => Loc.Get(nameof(ConfirmLeaveGame));
        public static string Yes => Loc.Get(nameof(Yes));
        public static string Cancel => Loc.Get(nameof(Cancel));
        public static string Copy => Loc.Get(nameof(Copy));
        public static string Copied => Loc.Get(nameof(Copied));
        public static string JoinCodeLabel => Loc.Get(nameof(JoinCodeLabel));
        public static string DirectAddressHint => Loc.Get(nameof(DirectAddressHint));
        public static string CustomWordsOnly => Loc.Get(nameof(CustomWordsOnly));
        public static string ChatFilter => Loc.Get(nameof(ChatFilter));
        public static string CustomWordsLabel => Loc.Get(nameof(CustomWordsLabel));
        public static string CustomWordCount => Loc.Get(nameof(CustomWordCount));
        public static string ChatPlaceholder => Loc.Get(nameof(ChatPlaceholder));
        public static string Send => Loc.Get(nameof(Send));
        public static string ControlsHintGamepad => Loc.Get(nameof(ControlsHintGamepad));
        public static string ControlsHint => Loc.Get(nameof(ControlsHint));
        public static string HighPing => Loc.Get(nameof(HighPing));
        public static string PingFormat => Loc.Get(nameof(PingFormat));
        public static string AimHint => Loc.Get(nameof(AimHint));
        public static string AimHintGamepad => Loc.Get(nameof(AimHintGamepad));
        public static string ThrowHint => Loc.Get(nameof(ThrowHint));
        public static string ThrowHintGamepad => Loc.Get(nameof(ThrowHintGamepad));
        public static string ThrowReady => Loc.Get(nameof(ThrowReady));
        public static string WipeHint => Loc.Get(nameof(WipeHint));
        public static string WipeHintGamepad => Loc.Get(nameof(WipeHintGamepad));
        public static string PickUpPrompt => Loc.Get(nameof(PickUpPrompt));
        public static string PickUpPromptGamepad => Loc.Get(nameof(PickUpPromptGamepad));
        public static string HandsFull => Loc.Get(nameof(HandsFull));
        public static string GuessToPickUp => Loc.Get(nameof(GuessToPickUp));
        public static string CarryHint => Loc.Get(nameof(CarryHint));
        public static string Settings => Loc.Get(nameof(Settings));
        public static string Close => Loc.Get(nameof(Close));
        public static string SettingsPageGraphics => Loc.Get(nameof(SettingsPageGraphics));
        public static string SettingsPageAudio => Loc.Get(nameof(SettingsPageAudio));
        public static string SettingsPageControls => Loc.Get(nameof(SettingsPageControls));
        public static string SettingsPageGameplay => Loc.Get(nameof(SettingsPageGameplay));
        public static string SettingsBack => Loc.Get(nameof(SettingsBack));
        public static string SettingsReset => Loc.Get(nameof(SettingsReset));
        public static string SettingsResetAction => Loc.Get(nameof(SettingsResetAction));
        public static string SettingsResetConfirm => Loc.Get(nameof(SettingsResetConfirm));
        public static string SettingsHelpDefault => Loc.Get(nameof(SettingsHelpDefault));
        public static string SettingsHints => Loc.Get(nameof(SettingsHints));
        public static string MaxFps => Loc.Get(nameof(MaxFps));
        public static string SettingsSectionDisplay => Loc.Get(nameof(SettingsSectionDisplay));
        public static string SettingsSectionQuality => Loc.Get(nameof(SettingsSectionQuality));
        public static string Brightness => Loc.Get(nameof(Brightness));
        public static string QualityPreset => Loc.Get(nameof(QualityPreset));
        public static string ShadowQuality => Loc.Get(nameof(ShadowQuality));
        public static string AntiAliasing => Loc.Get(nameof(AntiAliasing));
        public static string RenderScale => Loc.Get(nameof(RenderScale));
        public static string Accessibility => Loc.Get(nameof(Accessibility));
        public static string ShowFps => Loc.Get(nameof(ShowFps));
        public static string ScreenShakeOption => Loc.Get(nameof(ScreenShakeOption));
        public static string AudioSection => Loc.Get(nameof(AudioSection));
        public static string ControlsSection => Loc.Get(nameof(ControlsSection));
        public static string DisplaySection => Loc.Get(nameof(DisplaySection));
        public static string MasterVolume => Loc.Get(nameof(MasterVolume));
        public static string MusicVolume => Loc.Get(nameof(MusicVolume));
        public static string EffectsVolume => Loc.Get(nameof(EffectsVolume));
        public static string UiVolume => Loc.Get(nameof(UiVolume));
        public static string MouseSensitivity => Loc.Get(nameof(MouseSensitivity));
        public static string InvertY => Loc.Get(nameof(InvertY));
        public static string StickSensitivity => Loc.Get(nameof(StickSensitivity));
        public static string WindowMode => Loc.Get(nameof(WindowMode));
        public static string WindowBorderless => Loc.Get(nameof(WindowBorderless));
        public static string WindowFullscreen => Loc.Get(nameof(WindowFullscreen));
        public static string WindowWindowed => Loc.Get(nameof(WindowWindowed));
        public static string Resolution => Loc.Get(nameof(Resolution));
        public static string Language => Loc.Get(nameof(Language));
        public static string NativeResolution => Loc.Get(nameof(NativeResolution));
        public static string VSync => Loc.Get(nameof(VSync));
        public static string Quality => Loc.Get(nameof(Quality));
        public static string DefaultQuality => Loc.Get(nameof(DefaultQuality));
        public static string UiScale => Loc.Get(nameof(UiScale));
        public static string Customize => Loc.Get(nameof(Customize));
        public static string Colour => Loc.Get(nameof(Colour));
        public static string Accessory => Loc.Get(nameof(Accessory));
        public static string NoAccessory => Loc.Get(nameof(NoAccessory));
        public static string Spin => Loc.Get(nameof(Spin));
        public static string Done => Loc.Get(nameof(Done));

        // Static labels in the generated scenes.
        public static string PlayersHeader => Loc.Get(nameof(PlayersHeader));
        public static string ChatHeader => Loc.Get(nameof(ChatHeader));
        public static string Eraser => Loc.Get(nameof(Eraser));
        public static string Fill => Loc.Get(nameof(Fill));
        public static string Clear => Loc.Get(nameof(Clear));
        public static string GameTitle => Loc.Get(nameof(GameTitle));
        public static string YourName => Loc.Get(nameof(YourName));
        public static string JoinCodeOrIp => Loc.Get(nameof(JoinCodeOrIp));
        public static string JoinPlaceholder => Loc.Get(nameof(JoinPlaceholder));
        public static string Join => Loc.Get(nameof(Join));
        public static string HostAGame => Loc.Get(nameof(HostAGame));
        public static string HomeHostGame => Loc.Get(nameof(HomeHostGame));
        public static string HomeJoinGame => Loc.Get(nameof(HomeJoinGame));
        public static string HomeOptions => Loc.Get(nameof(HomeOptions));
        public static string HomeCredits => Loc.Get(nameof(HomeCredits));
        public static string HomeQuit => Loc.Get(nameof(HomeQuit));
        public static string HomeDiscord => Loc.Get(nameof(HomeDiscord));
        public static string HomeLogo => Loc.Get(nameof(HomeLogo));
        public static string HomeBack => Loc.Get(nameof(HomeBack));
        public static string CreditsBody => Loc.Get(nameof(CreditsBody));
        public static string PublicIpPlaceholder => Loc.Get(nameof(PublicIpPlaceholder));
        public static string CustomWordsPlaceholder => Loc.Get(nameof(CustomWordsPlaceholder));
        public static string AreYouSure => Loc.Get(nameof(AreYouSure));
        public static string Kick => Loc.Get(nameof(Kick));

        public static string PauseTitle => Loc.Get(nameof(PauseTitle));
        public static string Resume => Loc.Get(nameof(Resume));
        public static string UnlimitedFps => Loc.Get(nameof(UnlimitedFps));
        public static string FrameRateLimit => Loc.Get(nameof(FrameRateLimit));
        public static string FirstPersonFov => Loc.Get(nameof(FirstPersonFov));

        public static string CameraView => Loc.Get(nameof(CameraView));
        public static string LobbyRules => Loc.Get(nameof(LobbyRules));
        public static string LobbyAddress => Loc.Get(nameof(LobbyAddress));
        public static string PublicIpLabel => Loc.Get(nameof(PublicIpLabel));
        public static string HideLobby => Loc.Get(nameof(HideLobby));
        public static string OpenLobby => Loc.Get(nameof(OpenLobby));
        public static string SabotageRow => Loc.Get(nameof(SabotageRow));
        public static string MapRow => Loc.Get(nameof(MapRow));
        public static string CustomWordsRow => Loc.Get(nameof(CustomWordsRow));
        public static string SabotageOption(SabotageMode mode) => Loc.Get("SabotageOption" + mode);
        public static string MapOption(string mapName) => mapName ?? Loc.Get("MapRandom");
        public static string ColourPresets => Loc.Get(nameof(ColourPresets));
        public static string ViewOption(ViewMode mode) => Loc.Get(mode == ViewMode.FirstPerson ? "ViewOptionFirst" : "ViewOptionThird");
        public static string ViewButton(ViewMode mode) => Loc.Get(mode == ViewMode.FirstPerson ? "ViewFirstPerson" : "ViewThirdPerson");

        /// <summary>The map button: the chosen map's name, or Random.</summary>
        public static string MapButton(string mapName) => Loc.Format("MapButton", mapName ?? Loc.Get("MapRandom"));

        public static string SabotageButton(SabotageMode mode) => Loc.Get(mode switch
        {
            SabotageMode.Low => "SabotageLow",
            SabotageMode.Off => "SabotageOff",
            _ => "SabotageNormal"
        });

        public static string SaboteurAmmo(int tomatoes, int carried, int shakeBombs) =>
            Loc.Format(carried > 0 ? "SaboteurAmmoCarried" : "SaboteurAmmo", tomatoes, carried, shakeBombs);

        public static string NeedleHint => Loc.Get(nameof(NeedleHint));
        public static string NeedleHintGamepad => Loc.Get(nameof(NeedleHintGamepad));
        public static string SerumHint => Loc.Get(nameof(SerumHint));
        public static string SerumHintGamepad => Loc.Get(nameof(SerumHintGamepad));
        public static string SerumActiveHint => Loc.Get(nameof(SerumActiveHint));
        public static string SerumActiveHintGamepad => Loc.Get(nameof(SerumActiveHintGamepad));
        public static string CarryingHint => Loc.Get(nameof(CarryingHint));
        public static string CarryingHintGamepad => Loc.Get(nameof(CarryingHintGamepad));
        public static string ChainsawHint => Loc.Get(nameof(ChainsawHint));
        public static string ChainsawHintGamepad => Loc.Get(nameof(ChainsawHintGamepad));
        public static string SwingHint => Loc.Get(nameof(SwingHint));
        public static string SwingHintGamepad => Loc.Get(nameof(SwingHintGamepad));

        /// <summary>The pick-up prompt for a pickup prop (the key or button depends on the device in use).</summary>
        public static string PickUpPromptFor(byte variant)
        {
            string suffix = variant switch
            {
                Scrubble.Gameplay.PickupVariants.Bat => "Bat",
                Scrubble.Gameplay.PickupVariants.PoopPile => "Poop",
                Scrubble.Gameplay.PickupVariants.ShakeBomb => "Bomb",
                Scrubble.Gameplay.PickupVariants.Needle => "Needle",
                Scrubble.Gameplay.PickupVariants.Serum => "Serum",
                Scrubble.Gameplay.PickupVariants.NeckBomb => "NeckBomb",
                Scrubble.Gameplay.PickupVariants.Potion => "Potion",
                Scrubble.Gameplay.PickupVariants.Chainsaw => "Chainsaw",
                _ => string.Empty
            };
            return Loc.Get((InputPrompts.UsingGamepad ? "PickUpPromptGamepad" : "PickUpPrompt") + suffix);
        }

        public static string Carrying(int carried) => carried == 1 ? Loc.Get("CarryingOne") : Loc.Format("CarryingMany", carried);

        public static string NextThrowIn(float seconds) => Loc.Format("NextThrowIn", seconds);

        public static string ThrowBlocked(SabotageDenial denial, SabotageKind kind) => denial switch
        {
            SabotageDenial.Cooldown => Loc.Get("BlockedCooldown"),
            SabotageDenial.NoAmmo => Loc.Get(kind switch
            {
                SabotageKind.ShakeBomb => "BlockedNoShakeBombs",
                SabotageKind.Poop => "BlockedNoPoop",
                SabotageKind.Needle => "BlockedNoNeedles",
                SabotageKind.Serum => "BlockedNoSerum",
                SabotageKind.NeckBomb => "BlockedNoNeckBombs",
                SabotageKind.Potion => "BlockedNoPotions",
                SabotageKind.Chainsaw => "BlockedNoChainsaw",
                _ => "BlockedNoTomatoes"
            }),
            SabotageDenial.NoBat => Loc.Get("BlockedNoBat"),
            SabotageDenial.HandsFull when kind == SabotageKind.Serum => Loc.Get("BlockedSerumActive"),
            SabotageDenial.Disabled => Loc.Get("BlockedDisabled"),
            _ => string.Empty
        };

        public static string RoundLabel(int roundIndex, int roundCount) => Loc.Format("RoundLabel", roundIndex + 1, roundCount);

        public static string RoundIntro(int roundIndex, int roundCount) => RoundLabel(roundIndex, roundCount);

        public static string IsChoosing(string drawerName) => Loc.Format("IsChoosing", drawerName);

        public static string YourWord(string word) => Loc.Format("YourWord", word);

        public static string TheWordWas(string word) =>
            string.IsNullOrEmpty(word) ? Loc.Get("NoWordThisTurn") : Loc.Format("TheWordWas", word);

        public static string TurnEnd(TurnEndReason reason, string drawerName) => reason switch
        {
            TurnEndReason.AllGuessed => Loc.Get("TurnEndAllGuessed"),
            TurnEndReason.TimeUp => Loc.Get("TurnEndTimeUp"),
            TurnEndReason.DrawerLeft => Loc.Format("TurnEndDrawerLeft", drawerName),
            _ => string.Empty
        };

        public static string LobbyNotice(LobbyReturnReason reason) => reason switch
        {
            LobbyReturnReason.NotEnoughPlayers => Loc.Get("LobbyNoticeNotEnoughPlayers"),
            LobbyReturnReason.HostRequested => Loc.Get("LobbyNoticeHostEnded"),
            _ => string.Empty
        };

        public static string StartBlocker(StartError error, int wordChoices) => error switch
        {
            StartError.NotEnoughPlayers => Loc.Get("StartNeedPlayers"),
            StartError.PlayersNotReady => Loc.Get("StartWaitingReady"),
            StartError.NotEnoughCustomWords => Loc.Format("StartNeedCustomWords", wordChoices),
            _ => string.Empty
        };

        public static string SettingLabel(MatchSettingField field) => Loc.Get("Setting" + field);

        /// <summary>Rich-text chat line. Names and text are sanitized again here (no rich-text tags from the network).</summary>
        public static string FormatChat(ChatLine line, string senderName, string senderColorHex)
        {
            string name = $"<color=#{senderColorHex}><b>{senderName}</b></color>";
            string text = TextSanitizer.SanitizeChat(line.TextString, 512);
            return line.Kind switch
            {
                ChatLineKind.Message => $"{name}: {text}",
                ChatLineKind.SolvedMessage => $"<color=#3FAE5A>{Loc.Get("ChatSolvedTag")}</color> {name}: <color=#3FAE5A>{text}</color>",
                ChatLineKind.PlayerJoined => $"<color=#8AA0C8>{Loc.Format("ChatJoined", Clean(text))}</color>",
                ChatLineKind.PlayerLeft => $"<color=#8AA0C8>{Loc.Format("ChatLeft", Clean(text))}</color>",
                ChatLineKind.Guessed => string.IsNullOrEmpty(text)
                    ? $"<color=#3FAE5A><b>{Loc.Format("ChatGuessed", senderName)}</b></color>"
                    : $"<color=#3FAE5A><b>{Loc.Format("ChatGuessedPoints", senderName, text)}</b></color>",
                ChatLineKind.CloseGuess => $"<color=#E0A030>{Loc.Get("ChatClose")}</color>",
                ChatLineKind.RateLimited => $"<color=#E06060>{Loc.Get("ChatRateLimited")}</color>",
                ChatLineKind.LeakBlocked => $"<color=#E06060>{Loc.Get("ChatLeakBlocked")}</color>",
                ChatLineKind.WordWas => $"<color=#C8B060>{Loc.Format("ChatWordWas", text)}</color>",
                _ => text
            };
        }

        public static string Points(int points) => $"+{points}";

        public static string Score(int score) => Loc.Format("Score", score);

        public static string StandingLine(int rank, string name, int score) => Loc.Format("StandingLine", rank, name, score);

        public static string TurnScoreLine(string name, int points, bool isDrawer) =>
            $"{name}{(isDrawer ? DrawerSuffix : string.Empty)}  +{points}";

        private static string Clean(string text) => string.IsNullOrEmpty(text) ? Loc.Get("Someone") : text;
    }
}
