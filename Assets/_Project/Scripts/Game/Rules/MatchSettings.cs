using System;

namespace Scrubble.Game
{
    /// <summary>
    /// Host-configurable rules for one match. Plain fields so it can be saved with JsonUtility and
    /// copied to the network layer. Always pass it through <see cref="MatchRulesConfig.Clamp"/> on the host.
    /// </summary>
    [Serializable]
    public struct MatchSettings
    {
        public int Rounds;
        public int DrawSeconds;
        public int ChooseSeconds;
        public int WordChoices;
        public int Hints;
        public int MaxPlayers;
        public int RoundIntroSeconds;
        public int ResultsSeconds;
        public int GameOverSeconds;
        public bool CustomWordsOnly;
        public bool ChatFilterEnabled;
        /// <summary>Whether saboteurs can throw, and how strong the effects are.</summary>
        public SabotageMode Sabotage;
        /// <summary>First or third person for everyone (the host's rule).</summary>
        public ViewMode View;
        /// <summary>Which map to play: an index into the map catalog, or <see cref="MapChoice.Random"/>.</summary>
        public int Map;
        /// <summary>Word pack language, e.g. "en".</summary>
        public string LanguageCode;
    }

    /// <summary>The integer settings, so UI and clamping can treat them uniformly.</summary>
    public enum MatchSettingField : byte
    {
        Rounds,
        DrawSeconds,
        ChooseSeconds,
        WordChoices,
        Hints,
        MaxPlayers,
        RoundIntroSeconds,
        ResultsSeconds,
        GameOverSeconds
    }

    public static class MatchSettingsAccess
    {
        public static int Get(in MatchSettings settings, MatchSettingField field) => field switch
        {
            MatchSettingField.Rounds => settings.Rounds,
            MatchSettingField.DrawSeconds => settings.DrawSeconds,
            MatchSettingField.ChooseSeconds => settings.ChooseSeconds,
            MatchSettingField.WordChoices => settings.WordChoices,
            MatchSettingField.Hints => settings.Hints,
            MatchSettingField.MaxPlayers => settings.MaxPlayers,
            MatchSettingField.RoundIntroSeconds => settings.RoundIntroSeconds,
            MatchSettingField.ResultsSeconds => settings.ResultsSeconds,
            MatchSettingField.GameOverSeconds => settings.GameOverSeconds,
            _ => throw new ArgumentOutOfRangeException(nameof(field))
        };

        public static MatchSettings With(MatchSettings settings, MatchSettingField field, int value)
        {
            switch (field)
            {
                case MatchSettingField.Rounds: settings.Rounds = value; break;
                case MatchSettingField.DrawSeconds: settings.DrawSeconds = value; break;
                case MatchSettingField.ChooseSeconds: settings.ChooseSeconds = value; break;
                case MatchSettingField.WordChoices: settings.WordChoices = value; break;
                case MatchSettingField.Hints: settings.Hints = value; break;
                case MatchSettingField.MaxPlayers: settings.MaxPlayers = value; break;
                case MatchSettingField.RoundIntroSeconds: settings.RoundIntroSeconds = value; break;
                case MatchSettingField.ResultsSeconds: settings.ResultsSeconds = value; break;
                case MatchSettingField.GameOverSeconds: settings.GameOverSeconds = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(field));
            }
            return settings;
        }
    }
}
