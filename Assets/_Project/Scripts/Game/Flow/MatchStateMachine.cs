using System;
using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>
    /// The authoritative game flow, run only on the host:
    /// Lobby → RoundIntro → (ChoosingWord → Drawing → TurnResults) per drawer → … → GameOver → Lobby.
    /// Plain C#: time comes from an injected clock and randomness from a seed, so it is fully unit-testable.
    /// The network layer feeds it players, requests and ticks, and mirrors its state to clients.
    /// </summary>
    public sealed class MatchStateMachine
    {
        private readonly Func<double> clock;
        private readonly Dictionary<MatchPhase, MatchState> states;
        private readonly List<PlayerId> players = new();
        private readonly HashSet<PlayerId> ready = new();
        private readonly HashSet<PlayerId> guessed = new();
        private MatchState current;
        private IReadOnlyList<string> wordChoices = Array.Empty<string>();

        public MatchStateMachine(PlayerId hostId, MatchSettings settings, IWordSource words, Func<double> clock, int seed)
        {
            HostId = hostId;
            Settings = settings;
            Words = words;
            this.clock = clock;
            Random = new Random(seed);
            TurnOrder = new TurnOrder();

            states = new Dictionary<MatchPhase, MatchState>
            {
                { MatchPhase.Lobby, new LobbyState(this) },
                { MatchPhase.RoundIntro, new RoundIntroState(this) },
                { MatchPhase.ChoosingWord, new ChoosingWordState(this) },
                { MatchPhase.Drawing, new DrawingState(this) },
                { MatchPhase.TurnResults, new TurnResultsState(this) },
                { MatchPhase.GameOver, new GameOverState(this) }
            };
            current = states[MatchPhase.Lobby];
        }

        // ---------- Events (host side; the network layer forwards them) ----------

        public event Action PhaseChanged;
        /// <summary>Players, ready flags or guessed flags changed.</summary>
        public event Action RosterChanged;
        public event Action SettingsChanged;
        public event Action HintChanged;
        /// <summary>Word choices for the drawer (send to that player only).</summary>
        public event Action<PlayerId, IReadOnlyList<string>> WordChoicesOffered;
        /// <summary>A player is allowed to know the word: the drawer, or a guesser who just got it.</summary>
        public event Action<PlayerId, string> WordRevealed;
        public event Action<PlayerId> PlayerGuessed;
        public event Action<string, TurnEndReason> TurnEnded;
        public event Action<LobbyReturnReason> ReturnedToLobby;
        public event Action CanvasClearRequested;

        // ---------- State ----------

        public PlayerId HostId { get; }
        public MatchSettings Settings { get; private set; }
        public MatchPhase Phase => current.Phase;
        /// <summary>Clock time at which the current phase ends (0 in the lobby).</summary>
        public double PhaseEndsAt { get; internal set; }
        public int RoundIndex { get; internal set; }
        public PlayerId Drawer { get; internal set; }
        /// <summary>The secret word. Host only: never mirror this to clients.</summary>
        public string CurrentWord { get; internal set; } = string.Empty;
        public string HintMask { get; internal set; } = string.Empty;
        public string LastWord { get; private set; } = string.Empty;
        public TurnEndReason LastTurnEndReason { get; private set; }
        public LobbyReturnReason LastLobbyReturnReason { get; private set; }
        public IReadOnlyList<PlayerId> Players => players;
        public IReadOnlyList<string> WordChoices => wordChoices;

        internal IWordSource Words { get; }
        internal Random Random { get; }
        internal TurnOrder TurnOrder { get; }
        internal double Now => clock();

        public bool IsReady(PlayerId player) => player == HostId || ready.Contains(player);
        public bool HasGuessed(PlayerId player) => guessed.Contains(player);
        public bool IsPlayer(PlayerId player) => players.Contains(player);

        // ---------- Commands ----------

        /// <summary>Lobby only. Settings must already be clamped by <see cref="MatchRulesConfig"/>.</summary>
        public bool TrySetSettings(MatchSettings settings)
        {
            if (Phase != MatchPhase.Lobby)
                return false;

            Settings = settings;
            SettingsChanged?.Invoke();
            return true;
        }

        public void AddPlayer(PlayerId player)
        {
            if (!player.IsValid || players.Contains(player))
                return;

            players.Add(player);
            if (Phase != MatchPhase.Lobby && Phase != MatchPhase.GameOver)
                TurnOrder.AddLate(player);
            RosterChanged?.Invoke();
        }

        public void RemovePlayer(PlayerId player)
        {
            if (!players.Remove(player))
                return;

            ready.Remove(player);
            guessed.Remove(player);
            TurnOrder.Remove(player);
            RosterChanged?.Invoke();

            if (Phase == MatchPhase.Lobby)
                return;

            if (players.Count < 2)
            {
                ReturnToLobby(LobbyReturnReason.NotEnoughPlayers);
                return;
            }

            if (player == Drawer && (Phase == MatchPhase.ChoosingWord || Phase == MatchPhase.Drawing))
                EndTurn(TurnEndReason.DrawerLeft);
            else if (Phase == MatchPhase.Drawing && AllGuessersDone())
                EndTurn(TurnEndReason.AllGuessed);
        }

        public void SetReady(PlayerId player, bool isReady)
        {
            if (Phase != MatchPhase.Lobby || !players.Contains(player) || player == HostId)
                return;

            bool changed = isReady ? ready.Add(player) : ready.Remove(player);
            if (changed)
                RosterChanged?.Invoke();
        }

        public StartError CanStart()
        {
            if (Phase != MatchPhase.Lobby)
                return StartError.NotInLobby;
            if (players.Count < 2)
                return StartError.NotEnoughPlayers;
            foreach (PlayerId player in players)
            {
                if (!IsReady(player))
                    return StartError.PlayersNotReady;
            }
            if (!Words.HasEnoughWords(Settings.WordChoices, Settings.CustomWordsOnly))
                return StartError.NotEnoughCustomWords;
            return StartError.None;
        }

        public StartError TryStart()
        {
            StartError error = CanStart();
            if (error != StartError.None)
                return error;

            Words.ResetMatch();
            RoundIndex = 0;
            Transition(MatchPhase.RoundIntro);
            return StartError.None;
        }

        public bool TryChooseWord(PlayerId player, int choiceIndex)
        {
            if (Phase != MatchPhase.ChoosingWord || player != Drawer || choiceIndex < 0 || choiceIndex >= wordChoices.Count)
                return false;

            ChooseWord(choiceIndex);
            return true;
        }

        public GuessResult SubmitGuess(PlayerId player, string text)
        {
            if (Phase != MatchPhase.Drawing || player == Drawer || !players.Contains(player))
                return GuessResult.NotAGuess;
            if (guessed.Contains(player))
                return GuessResult.AlreadyGuessed;

            GuessResult result = GuessEvaluator.Evaluate(text, CurrentWord);
            if (result != GuessResult.Correct)
                return result;

            guessed.Add(player);
            PlayerGuessed?.Invoke(player);
            WordRevealed?.Invoke(player, CurrentWord);
            RosterChanged?.Invoke();

            if (AllGuessersDone())
                EndTurn(TurnEndReason.AllGuessed);
            return GuessResult.Correct;
        }

        /// <summary>Call every frame on the host.</summary>
        public void Tick() => current.Tick(Now);

        public void ReturnToLobby(LobbyReturnReason reason)
        {
            LastLobbyReturnReason = reason;
            ready.Clear();
            guessed.Clear();
            Transition(MatchPhase.Lobby);
            ReturnedToLobby?.Invoke(reason);
            RosterChanged?.Invoke();
        }

        // ---------- Used by states ----------

        internal void Transition(MatchPhase phase)
        {
            current.Exit();
            current = states[phase];
            current.Enter(Now);
            PhaseChanged?.Invoke();
        }

        internal void StartNextTurn()
        {
            while (TurnOrder.TryNext(out PlayerId next))
            {
                if (!players.Contains(next))
                    continue;

                Drawer = next;
                Transition(MatchPhase.ChoosingWord);
                return;
            }

            if (RoundIndex + 1 < Settings.Rounds)
            {
                RoundIndex++;
                Transition(MatchPhase.RoundIntro);
            }
            else
            {
                Transition(MatchPhase.GameOver);
            }
        }

        internal void OfferWordChoices(IReadOnlyList<string> choices)
        {
            wordChoices = choices;
            WordChoicesOffered?.Invoke(Drawer, choices);
        }

        internal void ChooseWord(int choiceIndex)
        {
            CurrentWord = wordChoices[choiceIndex];
            Transition(MatchPhase.Drawing);
        }

        internal void BeginDrawing()
        {
            guessed.Clear();
            HintMask = HintRevealer.CreateMask(CurrentWord);
            WordRevealed?.Invoke(Drawer, CurrentWord);
            RosterChanged?.Invoke();
        }

        internal void SetHintMask(string mask)
        {
            HintMask = mask;
            HintChanged?.Invoke();
        }

        internal void EndTurn(TurnEndReason reason)
        {
            LastWord = CurrentWord;
            LastTurnEndReason = reason;
            Transition(MatchPhase.TurnResults);
            TurnEnded?.Invoke(LastWord, reason);
        }

        internal void ClearTurnState()
        {
            CurrentWord = string.Empty;
            HintMask = string.Empty;
            wordChoices = Array.Empty<string>();
        }

        internal void RequestCanvasClear() => CanvasClearRequested?.Invoke();

        private bool AllGuessersDone()
        {
            foreach (PlayerId player in players)
            {
                if (player != Drawer && !guessed.Contains(player))
                    return false;
            }
            return true;
        }
    }
}
