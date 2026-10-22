using System;
using Scrubble.Game;
using Unity.Collections;
using Unity.Netcode;

namespace Scrubble.Gameplay
{
    /// <summary>Wire form of <see cref="MatchSettings"/> (unmanaged, so it can live in a NetworkVariable).</summary>
    public struct NetMatchSettings : INetworkSerializable, IEquatable<NetMatchSettings>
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
        public SabotageMode Sabotage;
        public ViewMode View;
        public int Map;
        public FixedString32Bytes LanguageCode;

        public static NetMatchSettings From(MatchSettings settings)
        {
            var language = new FixedString32Bytes();
            language.CopyFromTruncated(settings.LanguageCode ?? string.Empty);
            return new NetMatchSettings
            {
                Rounds = settings.Rounds,
                DrawSeconds = settings.DrawSeconds,
                ChooseSeconds = settings.ChooseSeconds,
                WordChoices = settings.WordChoices,
                Hints = settings.Hints,
                MaxPlayers = settings.MaxPlayers,
                RoundIntroSeconds = settings.RoundIntroSeconds,
                ResultsSeconds = settings.ResultsSeconds,
                GameOverSeconds = settings.GameOverSeconds,
                CustomWordsOnly = settings.CustomWordsOnly,
                ChatFilterEnabled = settings.ChatFilterEnabled,
                Sabotage = settings.Sabotage,
                View = settings.View,
                Map = settings.Map,
                LanguageCode = language
            };
        }

        public MatchSettings ToSettings() => new()
        {
            Rounds = Rounds,
            DrawSeconds = DrawSeconds,
            ChooseSeconds = ChooseSeconds,
            WordChoices = WordChoices,
            Hints = Hints,
            MaxPlayers = MaxPlayers,
            RoundIntroSeconds = RoundIntroSeconds,
            ResultsSeconds = ResultsSeconds,
            GameOverSeconds = GameOverSeconds,
            CustomWordsOnly = CustomWordsOnly,
            ChatFilterEnabled = ChatFilterEnabled,
            Sabotage = Sabotage,
            View = View,
            Map = Map,
            LanguageCode = LanguageCode.ToString()
        };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Rounds);
            serializer.SerializeValue(ref DrawSeconds);
            serializer.SerializeValue(ref ChooseSeconds);
            serializer.SerializeValue(ref WordChoices);
            serializer.SerializeValue(ref Hints);
            serializer.SerializeValue(ref MaxPlayers);
            serializer.SerializeValue(ref RoundIntroSeconds);
            serializer.SerializeValue(ref ResultsSeconds);
            serializer.SerializeValue(ref GameOverSeconds);
            serializer.SerializeValue(ref CustomWordsOnly);
            serializer.SerializeValue(ref ChatFilterEnabled);
            serializer.SerializeValue(ref Sabotage);
            serializer.SerializeValue(ref View);
            serializer.SerializeValue(ref Map);
            serializer.SerializeValue(ref LanguageCode);
        }

        public bool Equals(NetMatchSettings other) =>
            Rounds == other.Rounds && DrawSeconds == other.DrawSeconds && ChooseSeconds == other.ChooseSeconds &&
            WordChoices == other.WordChoices && Hints == other.Hints && MaxPlayers == other.MaxPlayers &&
            RoundIntroSeconds == other.RoundIntroSeconds && ResultsSeconds == other.ResultsSeconds &&
            GameOverSeconds == other.GameOverSeconds && CustomWordsOnly == other.CustomWordsOnly &&
            ChatFilterEnabled == other.ChatFilterEnabled && Sabotage == other.Sabotage && View == other.View && Map == other.Map && LanguageCode.Equals(other.LanguageCode);

        public override bool Equals(object obj) => obj is NetMatchSettings other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Rounds, DrawSeconds, WordChoices, MaxPlayers);
    }
}
