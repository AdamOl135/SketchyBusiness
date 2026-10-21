using Scrubble.Game;
using Scrubble.Gameplay;

namespace Scrubble.UI
{
    /// <summary>
    /// Every player-facing match string in one place, so Phase 5 can move them into a Unity Localization
    /// string table. Formatting that depends on game data lives here too.
    /// </summary>
    public static class MatchText
    {
        public const string LobbyTitle = "Lobby";
        public const string WaitingForHost = "Waiting for the host to start...";
        public const string Ready = "Ready";
        public const string NotReady = "Not ready";
        public const string MarkReady = "I'm ready";
        public const string MarkNotReady = "Not ready";
        public const string Start = "Start game";
        public const string HostLabel = "Host";
        public const string Drawing = "Drawing";
        public const string GuessedLabel = "Guessed!";
        public const string ChooseAWord = "Choose a word to draw";
        public const string BackToLobby = "Back to lobby";
        public const string GameOverTitle = "Game over";
        public const string SaboteurLabel = "Saboteur";
        public const string NoPointsThisTurn = "Nobody scored this turn.";
        public const string DrawerSuffix = " (drawer)";
        public const string Leave = "Leave";
        public const string CloseLobby = "Close lobby";
        public const string ConfirmCloseLobby = "Close the lobby for everyone?";
        public const string ConfirmEndGame = "End the game for everyone?";
        public const string ConfirmLeaveGame = "Leave the game?";
        public const string Yes = "Yes";
        public const string Cancel = "Cancel";
        public const string Copy = "Copy";
        public const string Copied = "Copied!";
        public const string JoinCodeLabel = "Join code";
        public const string DirectAddressHint = "Friends outside your network need port {0} forwarded to this PC.";
        public const string CustomWordsOnly = "Custom words only";
        public const string ChatFilter = "Chat filter";
        public const string CustomWordsLabel = "Custom words (comma separated)";
        public const string CustomWordCount = "{0} custom words";
        public const string ChatPlaceholder = "Type your guess or chat here...";
        public const string Send = "Send";
        public const string ControlsHint =
            "WASD move  ·  Space jump  ·  Hold right mouse to look  ·  Scroll zoom  ·  F look at screen  ·  Enter chat";
        public const string HighPing = "(!)";
        public const string PingFormat = "{0} ms";

        // Sabotage.
        public const string AimHint = "Hold right mouse to aim";
        public const string ThrowHint = "Left click: tomato  ·  Q: shake bomb";
        public const string ThrowReady = "Ready to throw";
        public const string WipeHint = "Press R to wipe!";
        public const string PickUpPrompt = "[E] Pick up";
        public const string HandsFull = "Hands full";
        public const string CarryHint = "Throw them once you've guessed the word";
        public const string Settings = "Settings";
        public const string Close = "Close";
        public const string Accessibility = "Accessibility";
        public const string ScreenShakeOption = "Screen shake";

        public static string SabotageButton(SabotageMode mode) => mode switch
        {
            SabotageMode.Low => "Sabotage: Low",
            SabotageMode.Off => "Sabotage: Off",
            _ => "Sabotage: Normal"
        };

        public static string SaboteurAmmo(int tomatoes, int carried, int shakeBombs) =>
            carried > 0
                ? $"Tomatoes {tomatoes} (+{carried})  ·  Shake bombs {shakeBombs}"
                : $"Tomatoes {tomatoes}  ·  Shake bombs {shakeBombs}";

        public static string Carrying(int carried) => carried == 1 ? "Carrying 1 tomato" : $"Carrying {carried} tomatoes";

        public static string NextThrowIn(float seconds) => $"Next throw in {seconds:0.0} s";

        public static string ThrowBlocked(SabotageDenial denial, SabotageKind kind) => denial switch
        {
            SabotageDenial.Cooldown => "Not yet!",
            SabotageDenial.NoAmmo => kind == SabotageKind.ShakeBomb ? "No shake bombs left" : "Out of tomatoes",
            SabotageDenial.Disabled => "Sabotage is off",
            _ => string.Empty
        };

        public static string RoundLabel(int roundIndex, int roundCount) => $"Round {roundIndex + 1} of {roundCount}";

        public static string RoundIntro(int roundIndex, int roundCount) => RoundLabel(roundIndex, roundCount);

        public static string IsChoosing(string drawerName) => $"{drawerName} is choosing a word...";

        public static string YourWord(string word) => $"Your word: {word}";

        public static string TheWordWas(string word) =>
            string.IsNullOrEmpty(word) ? "No word this turn." : $"The word was: {word}";

        public static string TurnEnd(TurnEndReason reason, string drawerName) => reason switch
        {
            TurnEndReason.AllGuessed => "Everyone guessed it!",
            TurnEndReason.TimeUp => "Time's up!",
            TurnEndReason.DrawerLeft => $"{drawerName} left the game.",
            _ => string.Empty
        };

        public static string LobbyNotice(LobbyReturnReason reason) => reason switch
        {
            LobbyReturnReason.NotEnoughPlayers => "Not enough players to continue. Back in the lobby.",
            LobbyReturnReason.HostRequested => "The host ended the game.",
            _ => string.Empty
        };

        public static string StartBlocker(StartError error, int wordChoices) => error switch
        {
            StartError.NotEnoughPlayers => "Need at least 2 players.",
            StartError.PlayersNotReady => "Waiting for everyone to be ready.",
            StartError.NotEnoughCustomWords => $"Add at least {wordChoices} custom words.",
            StartError.NotInLobby => string.Empty,
            _ => string.Empty
        };

        public static string SettingLabel(MatchSettingField field) => field switch
        {
            MatchSettingField.Rounds => "Rounds",
            MatchSettingField.DrawSeconds => "Draw time (s)",
            MatchSettingField.ChooseSeconds => "Choose time (s)",
            MatchSettingField.WordChoices => "Word choices",
            MatchSettingField.Hints => "Letter hints",
            MatchSettingField.MaxPlayers => "Max players",
            MatchSettingField.RoundIntroSeconds => "Round intro (s)",
            MatchSettingField.ResultsSeconds => "Results (s)",
            MatchSettingField.GameOverSeconds => "Game over (s)",
            _ => field.ToString()
        };

        /// <summary>Rich-text chat line. Names and text are sanitized again here (no rich-text tags from the network).</summary>
        public static string FormatChat(ChatLine line, string senderName, string senderColorHex)
        {
            string name = $"<color=#{senderColorHex}><b>{senderName}</b></color>";
            string text = Scrubble.Core.TextSanitizer.SanitizeChat(line.TextString, 512);
            return line.Kind switch
            {
                ChatLineKind.Message => $"{name}: {text}",
                ChatLineKind.SolvedMessage => $"<color=#3FAE5A>[solved]</color> {name}: <color=#3FAE5A>{text}</color>",
                ChatLineKind.PlayerJoined => $"<color=#8AA0C8>{Clean(text)} joined.</color>",
                ChatLineKind.PlayerLeft => $"<color=#8AA0C8>{Clean(text)} left.</color>",
                ChatLineKind.Guessed => string.IsNullOrEmpty(text)
                    ? $"<color=#3FAE5A><b>{senderName} guessed the word!</b></color>"
                    : $"<color=#3FAE5A><b>{senderName} guessed the word! (+{text})</b></color>",
                ChatLineKind.CloseGuess => "<color=#E0A030>You're close!</color>",
                ChatLineKind.RateLimited => "<color=#E06060>Slow down! You're sending messages too fast.</color>",
                ChatLineKind.LeakBlocked => "<color=#E06060>You can't give away the word!</color>",
                ChatLineKind.WordWas => $"<color=#C8B060>The word was <b>{text}</b>.</color>",
                _ => text
            };
        }

        public static string Points(int points) => $"+{points}";

        public static string Score(int score) => $"{score} pts";

        public static string StandingLine(int rank, string name, int score) => $"{rank}. {name}  —  {score}";

        public static string TurnScoreLine(string name, int points, bool isDrawer) =>
            $"{name}{(isDrawer ? DrawerSuffix : string.Empty)}  +{points}";

        private static string Clean(string text) => string.IsNullOrEmpty(text) ? "Someone" : text;
    }
}
