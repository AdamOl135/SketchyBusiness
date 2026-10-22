using System;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>Default match settings, their allowed ranges, and chat/roster tunables.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Match Rules Config", fileName = "MatchRulesConfig")]
    public sealed class MatchRulesConfig : ScriptableObject
    {
        [Serializable]
        public struct IntRule
        {
            public MatchSettingField Field;
            public int Default;
            public int Min;
            public int Max;
            [Tooltip("Lobby +/- step.")]
            public int Step;

            public IntRule(MatchSettingField field, int defaultValue, int min, int max, int step)
            {
                Field = field;
                Default = defaultValue;
                Min = min;
                Max = max;
                Step = step;
            }
        }

        [SerializeField] private IntRule[] intRules =
        {
            new(MatchSettingField.Rounds, 3, 1, 10, 1),
            new(MatchSettingField.DrawSeconds, 80, 30, 240, 10),
            new(MatchSettingField.ChooseSeconds, 15, 5, 30, 5),
            new(MatchSettingField.WordChoices, 3, 1, 5, 1),
            new(MatchSettingField.Hints, 2, 0, 5, 1),
            new(MatchSettingField.MaxPlayers, 8, 2, 12, 1),
            new(MatchSettingField.RoundIntroSeconds, 3, 1, 10, 1),
            new(MatchSettingField.ResultsSeconds, 5, 2, 15, 1),
            new(MatchSettingField.GameOverSeconds, 10, 5, 60, 5)
        };

        [SerializeField] private bool defaultCustomWordsOnly;
        [SerializeField] private bool defaultChatFilterEnabled = true;
        [SerializeField] private string defaultLanguageCode = "en";

        [Header("Scoring")]
        [Tooltip("Points for a correct guess when time is nearly up.")]
        [SerializeField] private int minGuesserPoints = 100;
        [Tooltip("Points for a correct guess right at the start of drawing.")]
        [SerializeField] private int maxGuesserPoints = 300;
        [SerializeField] private int firstGuessBonus = 50;
        [Tooltip("Drawer earns this fraction of everything the guessers earned that turn.")]
        [Range(0f, 2f)]
        [SerializeField] private float drawerShare = 0.5f;

        [Header("Chat")]
        [SerializeField] private int maxChatLength = 100;
        [SerializeField] private int rateLimitMessages = 5;
        [SerializeField] private float rateLimitWindowSeconds = 5f;

        [Header("Custom words")]
        [SerializeField] private int maxCustomWords = 500;

        [Header("Roster")]
        [Tooltip("How often the host measures and shares each player's ping.")]
        [SerializeField] private float pingRefreshSeconds = 2f;
        [Tooltip("Ping above this is flagged in the player list.")]
        [SerializeField] private int highPingWarningMs = 250;

        public ScoreRules Scoring => new(minGuesserPoints, maxGuesserPoints, firstGuessBonus, drawerShare);
        public int MaxChatLength => maxChatLength;
        public int RateLimitMessages => rateLimitMessages;
        public float RateLimitWindowSeconds => rateLimitWindowSeconds;
        public int MaxCustomWords => maxCustomWords;
        public float PingRefreshSeconds => pingRefreshSeconds;
        public int HighPingWarningMs => highPingWarningMs;

        public MatchSettings CreateDefaults()
        {
            var settings = new MatchSettings
            {
                CustomWordsOnly = defaultCustomWordsOnly,
                ChatFilterEnabled = defaultChatFilterEnabled,
                LanguageCode = defaultLanguageCode
            };

            foreach (IntRule rule in intRules)
                settings = MatchSettingsAccess.With(settings, rule.Field, rule.Default);
            return settings;
        }

        /// <summary>Forces every value into its allowed range. The host applies this to anything it receives or loads.</summary>
        public MatchSettings Clamp(MatchSettings settings)
        {
            foreach (IntRule rule in intRules)
            {
                int value = MatchSettingsAccess.Get(settings, rule.Field);
                settings = MatchSettingsAccess.With(settings, rule.Field, Mathf.Clamp(value, rule.Min, rule.Max));
            }

            if (string.IsNullOrWhiteSpace(settings.LanguageCode))
                settings.LanguageCode = defaultLanguageCode;
            if (settings.Sabotage > SabotageMode.Off)
                settings.Sabotage = SabotageMode.Normal;
            if (settings.View > ViewMode.FirstPerson)
                settings.View = ViewMode.ThirdPerson;
            if (settings.Map < MapChoice.Random)
                settings.Map = MapChoice.Random;
            return settings;
        }

        /// <summary>Moves one setting by its step (direction -1 or +1), clamped.</summary>
        public MatchSettings Step(MatchSettings settings, MatchSettingField field, int direction)
        {
            IntRule rule = GetRule(field);
            int value = MatchSettingsAccess.Get(settings, field) + Math.Sign(direction) * Mathf.Max(1, rule.Step);
            return MatchSettingsAccess.With(settings, field, Mathf.Clamp(value, rule.Min, rule.Max));
        }

        public IntRule GetRule(MatchSettingField field)
        {
            foreach (IntRule rule in intRules)
            {
                if (rule.Field == field)
                    return rule;
            }
            throw new ArgumentException($"No rule configured for {field}.", nameof(field));
        }
    }
}
