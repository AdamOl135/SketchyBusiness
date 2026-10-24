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
        private readonly ScoreBoard scores = new();
        private readonly ScoreRules scoring;
        private MatchState current;
        private IReadOnlyList<string> wordChoices = Array.Empty<string>();

        public MatchStateMachine(PlayerId hostId, MatchSettings settings, IWordSource words, Func<double> clock, int seed)
            : this(hostId, settings, words, clock, seed, ScoreRules.Default)
        {
        }

        public MatchStateMachine(PlayerId hostId, MatchSettings settings, IWordSource words, Func<double> clock, int seed, ScoreRules scoring)
        {
            HostId = hostId;
            Settings = settings;
            Words = words;
            this.scoring = scoring;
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
        /// <summary>A guesser got the word (and how many points it earned them).</summary>
        public event Action<PlayerId, int> PlayerGuessed;
        /// <summary>Any points awarded (guessers and the drawer's end-of-turn share).</summary>
        public event Action<PlayerId, int> PointsAwarded;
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

        public int ScoreOf(PlayerId player) => scores.TotalOf(player);
        public int TurnPointsOf(PlayerId player) => scores.TurnPointsOf(player);

        /// <summary>Still guessing this turn: a player who is not the drawer and has not guessed yet.</summary>
        public bool IsGuesser(PlayerId player) =>
            Phase == MatchPhase.Drawing && players.Contains(player) && player != Drawer && !guessed.Contains(player);

        /// <summary>Guessed the word this turn; stays a saboteur until the turn ends. Never the drawer.</summary>
        public bool IsSaboteur(PlayerId player) =>
            Phase == MatchPhase.Drawing && player != Drawer && guessed.Contains(player);

        /// <summary>The one permission check for sabotage effects (Phase 5): saboteurs may only hit players still guessing.</summary>
        public bool CanSabotage(PlayerId saboteur, PlayerId target) => IsSaboteur(saboteur) && IsGuesser(target);

        /// <summary>Current standings of everyone in the match (ties share a rank).</summary>
        public List<Standing> GetStandings()
        {
            var entries = new List<(PlayerId, int)>(players.Count);
            foreach (PlayerId player in players)
                entries.Add((player, scores.TotalOf(player)));
            return ScoreBoard.Rank(entries);
        }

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
            scores.Add(player);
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
            scores.Remove(player);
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
            scores.ResetMatch();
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

        /// <summary>
        /// Gives a player bonus points for something other than guessing (a mission), while a turn is being drawn. Mission points
        /// count in the score but not in the drawer's share.
        /// </summary>
        public bool AwardBonus(PlayerId player, int points)
        {
            if (Phase != MatchPhase.Drawing || points <= 0 || !players.Contains(player))
                return false;

            scores.AwardBonus(player, points);
            PointsAwarded?.Invoke(player, points);
            RosterChanged?.Invoke();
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

            bool isFirst = guessed.Count == 0;
            guessed.Add(player);

            double timeLeft = Settings.DrawSeconds > 0 ? (PhaseEndsAt - Now) / Settings.DrawSeconds : 0d;
            int points = scoring.GuesserPoints(timeLeft, isFirst);
            scores.Award(player, points);
            PointsAwarded?.Invoke(player, points);
            PlayerGuessed?.Invoke(player, points);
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
            // The drawer earns a share of what the guessers earned (not if they left).
            if (reason != TurnEndReason.DrawerLeft && players.Contains(Drawer))
            {
                int drawerPoints = scoring.DrawerPoints(scores.TurnTotalExcluding(Drawer));
                if (drawerPoints > 0)
                {
                    scores.Award(Drawer, drawerPoints);
                    PointsAwarded?.Invoke(Drawer, drawerPoints);
                }
            }

            LastWord = CurrentWord;
            LastTurnEndReason = reason;
            Transition(MatchPhase.TurnResults);
            TurnEnded?.Invoke(LastWord, reason);
            RosterChanged?.Invoke();
        }

        internal void ClearTurnState()
        {
            scores.BeginTurn();
            guessed.Clear();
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
