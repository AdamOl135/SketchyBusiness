using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>Drives the host state machine with a fake clock through whole matches.</summary>
    public class MatchFlowTests
    {
        private sealed class FixedWords : IWordSource
        {
            public bool HasEnoughWords(int count, bool customOnly) => !customOnly;
            public IReadOnlyList<string> Pick(int count, bool customOnly) => new[] { "rocket", "banana", "castle" };
            public void ResetMatch() { }
        }

        private static readonly PlayerId Host = new(1);
        private static readonly PlayerId Ann = new(2);
        private static readonly PlayerId Bob = new(3);
        private static readonly PlayerId Cat = new(4);

        private double now;
        private MatchStateMachine machine;
        private readonly List<(PlayerId player, string word)> revealed = new();
        private readonly List<TurnEndReason> turnEnds = new();
        private int canvasClears;

        [SetUp]
        public void SetUp()
        {
            now = 1000;
            var settings = new MatchSettings
            {
                Rounds = 2, DrawSeconds = 80, ChooseSeconds = 15, WordChoices = 3, Hints = 2, MaxPlayers = 8,
                RoundIntroSeconds = 3, ResultsSeconds = 5, GameOverSeconds = 10, ChatFilterEnabled = true, LanguageCode = "en"
            };
            machine = new MatchStateMachine(Host, settings, new FixedWords(), () => now, 42);
            machine.WordRevealed += (player, word) => revealed.Add((player, word));
            machine.TurnEnded += (_, reason) => turnEnds.Add(reason);
            machine.CanvasClearRequested += () => canvasClears++;
            revealed.Clear();
            turnEnds.Clear();
            canvasClears = 0;
        }

        private void Advance(double seconds)
        {
            now += seconds;
            machine.Tick();
        }

        private void StartWith(params PlayerId[] guests)
        {
            machine.AddPlayer(Host);
            foreach (PlayerId guest in guests)
            {
                machine.AddPlayer(guest);
                machine.SetReady(guest, true);
            }
            Assert.AreEqual(StartError.None, machine.TryStart());
        }

        [Test]
        public void Start_RequiresTwoReadyPlayers()
        {
            machine.AddPlayer(Host);
            Assert.AreEqual(StartError.NotEnoughPlayers, machine.TryStart());

            machine.AddPlayer(Ann);
            Assert.AreEqual(StartError.PlayersNotReady, machine.TryStart());

            machine.SetReady(Ann, true);
            Assert.AreEqual(StartError.None, machine.TryStart());
            Assert.AreEqual(MatchPhase.RoundIntro, machine.Phase);
        }

        [Test]
        public void FullTurn_ChooseDrawGuess_AllGuessedEndsEarly()
        {
            StartWith(Ann, Bob);
            Advance(3);
            Assert.AreEqual(MatchPhase.ChoosingWord, machine.Phase);
            Assert.AreEqual(Host, machine.Drawer, "Join order: the host draws first.");
            Assert.AreEqual(1, canvasClears);

            Assert.IsFalse(machine.TryChooseWord(Ann, 0), "Only the drawer chooses.");
            Assert.IsTrue(machine.TryChooseWord(Host, 1));
            Assert.AreEqual(MatchPhase.Drawing, machine.Phase);
            Assert.AreEqual("banana", machine.CurrentWord);
            Assert.AreEqual("______", machine.HintMask);
            CollectionAssert.Contains(revealed, (Host, "banana"));

            Assert.AreEqual(GuessResult.NotAGuess, machine.SubmitGuess(Host, "banana"));
            Assert.AreEqual(GuessResult.Wrong, machine.SubmitGuess(Ann, "apple"));
            Assert.AreEqual(GuessResult.Close, machine.SubmitGuess(Ann, "bananna"));
            Assert.AreEqual(GuessResult.Correct, machine.SubmitGuess(Ann, "BANANA"));
            Assert.AreEqual(GuessResult.AlreadyGuessed, machine.SubmitGuess(Ann, "banana"));
            CollectionAssert.Contains(revealed, (Ann, "banana"));
            Assert.AreEqual(MatchPhase.Drawing, machine.Phase);

            Assert.AreEqual(GuessResult.Correct, machine.SubmitGuess(Bob, "banana"));
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual(TurnEndReason.AllGuessed, turnEnds[0]);
            Assert.AreEqual("banana", machine.LastWord);

            Advance(5);
            Assert.AreEqual(MatchPhase.ChoosingWord, machine.Phase);
            Assert.AreEqual(Ann, machine.Drawer);
        }

        [Test]
        public void Timeouts_AutoPickWord_AndEndTurnWithHints()
        {
            StartWith(Ann);
            Advance(3);
            Advance(15);
            Assert.AreEqual(MatchPhase.Drawing, machine.Phase, "Word auto-picked when time ran out.");
            string word = machine.CurrentWord;

            Advance(30);
            Assert.AreEqual(1, CountRevealed(machine.HintMask), "First hint at 1/3 of 80 s.");
            Advance(30);
            Assert.AreEqual(2, CountRevealed(machine.HintMask), "Second hint at 2/3 of 80 s.");
            Advance(25);
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual(TurnEndReason.TimeUp, turnEnds[0]);
            Assert.AreEqual(word, machine.LastWord);
        }

        [Test]
        public void EveryoneDrawsEachRound_ThenGameOver_ThenLobby()
        {
            StartWith(Ann);
            var drawers = new List<PlayerId>();
            for (int turn = 0; turn < 4; turn++)
            {
                Advance(5);
                if (machine.Phase == MatchPhase.RoundIntro)
                    Advance(3);
                Assert.AreEqual(MatchPhase.ChoosingWord, machine.Phase);
                drawers.Add(machine.Drawer);
                machine.TryChooseWord(machine.Drawer, 0);
                PlayerId guesser = machine.Drawer == Host ? Ann : Host;
                machine.SubmitGuess(guesser, machine.CurrentWord);
                Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            }

            CollectionAssert.AreEqual(new[] { Host, Ann, Host, Ann }, drawers);
            Assert.AreEqual(1, machine.RoundIndex);
            Advance(5);
            Assert.AreEqual(MatchPhase.GameOver, machine.Phase);
            Advance(10);
            Assert.AreEqual(MatchPhase.Lobby, machine.Phase);
            Assert.AreEqual(LobbyReturnReason.GameFinished, machine.LastLobbyReturnReason);
            Assert.IsFalse(machine.IsReady(Ann), "Ready flags reset after a match.");
        }

        [Test]
        public void DrawerLeaving_EndsTheTurn()
        {
            StartWith(Ann, Bob);
            Advance(3);
            machine.TryChooseWord(Host, 0);
            machine.SubmitGuess(Ann, "nope");

            // Host can't leave its own game, so make Ann the drawer of the next turn and remove her.
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Bob, "rocket");
            Advance(5);
            Assert.AreEqual(Ann, machine.Drawer);
            machine.TryChooseWord(Ann, 2);
            machine.RemovePlayer(Ann);

            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual(TurnEndReason.DrawerLeft, turnEnds[turnEnds.Count - 1]);
        }

        [Test]
        public void LastGuesserLeaving_EndsTheTurnAsAllGuessed()
        {
            StartWith(Ann, Bob);
            Advance(3);
            machine.TryChooseWord(Host, 0);
            machine.SubmitGuess(Ann, "rocket");
            machine.RemovePlayer(Bob);
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual(TurnEndReason.AllGuessed, turnEnds[0]);
        }

        [Test]
        public void TooFewPlayers_ReturnsToLobby()
        {
            StartWith(Ann);
            Advance(3);
            machine.RemovePlayer(Ann);
            Assert.AreEqual(MatchPhase.Lobby, machine.Phase);
            Assert.AreEqual(LobbyReturnReason.NotEnoughPlayers, machine.LastLobbyReturnReason);
        }

        [Test]
        public void LateJoiner_GuessesNow_AndDrawsThisRound()
        {
            StartWith(Ann);
            Advance(3);
            machine.TryChooseWord(Host, 0);
            machine.AddPlayer(Cat);

            Assert.AreEqual(GuessResult.Wrong, machine.SubmitGuess(Cat, "pizza"), "A late joiner is a guesser right away.");
            machine.SubmitGuess(Ann, "rocket");
            Assert.AreEqual(MatchPhase.Drawing, machine.Phase, "Cat has not guessed yet.");
            machine.SubmitGuess(Cat, "rocket");
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);

            Advance(5);
            Assert.AreEqual(Ann, machine.Drawer);
            machine.TryChooseWord(Ann, 0);
            machine.SubmitGuess(Host, "rocket");
            machine.SubmitGuess(Cat, "rocket");
            Advance(5);
            Assert.AreEqual(Cat, machine.Drawer, "Late joiner queued at the end of the current round.");
        }

        [Test]
        public void Settings_OnlyChangeInLobby()
        {
            StartWith(Ann);
            MatchSettings changed = machine.Settings;
            changed.Rounds = 5;
            Assert.IsFalse(machine.TrySetSettings(changed));
            machine.ReturnToLobby(LobbyReturnReason.HostRequested);
            Assert.IsTrue(machine.TrySetSettings(changed));
            Assert.AreEqual(5, machine.Settings.Rounds);
        }

        private static int CountRevealed(string mask)
        {
            int count = 0;
            foreach (char c in mask)
            {
                if (c != HintRevealer.HiddenChar && c != ' ')
                    count++;
            }
            return count;
        }
    }

    public class ChatProcessorTests
    {
        private sealed class OneWord : IWordSource
        {
            public bool HasEnoughWords(int count, bool customOnly) => true;
            public IReadOnlyList<string> Pick(int count, bool customOnly) => new[] { "rocket" };
            public void ResetMatch() { }
        }

        private static readonly PlayerId Host = new(1);
        private static readonly PlayerId Ann = new(2);
        private static readonly PlayerId Bob = new(3);

        private double now;
        private MatchStateMachine machine;
        private ChatProcessor processor;

        [SetUp]
        public void SetUp()
        {
            now = 0;
            var settings = new MatchSettings
            {
                Rounds = 1, DrawSeconds = 80, ChooseSeconds = 15, WordChoices = 1, Hints = 0, MaxPlayers = 8,
                RoundIntroSeconds = 1, ResultsSeconds = 5, GameOverSeconds = 10, ChatFilterEnabled = true, LanguageCode = "en"
            };
            machine = new MatchStateMachine(Host, settings, new OneWord(), () => now, 1);
            processor = new ChatProcessor(machine, new ChatFilter(new[] { "darn" }), new ChatRateLimiter(3, 5), 100);
            machine.AddPlayer(Host);
            machine.AddPlayer(Ann);
            machine.AddPlayer(Bob);
            machine.SetReady(Ann, true);
            machine.SetReady(Bob, true);
        }

        private void StartDrawing()
        {
            machine.TryStart();
            now += 1;
            machine.Tick();
            machine.TryChooseWord(Host, 0);
        }

        [Test]
        public void LobbyChat_GoesToEveryone_Filtered()
        {
            ChatOutcome outcome = processor.Process(Ann, "darn <b>hi</b>", now);
            Assert.AreEqual(ChatOutcomeKind.Message, outcome.Kind);
            Assert.AreEqual(ChatAudience.Everyone, outcome.Audience);
            Assert.AreEqual("**** bhi/b", outcome.Text);
        }

        [Test]
        public void CorrectGuess_IsNeverBroadcastAsText()
        {
            StartDrawing();
            ChatOutcome outcome = processor.Process(Ann, "Rocket", now);
            Assert.AreEqual(ChatOutcomeKind.CorrectGuess, outcome.Kind);
            Assert.AreEqual(string.Empty, outcome.Text);
            Assert.IsTrue(machine.HasGuessed(Ann));
        }

        [Test]
        public void CloseGuess_IsBroadcast_AndFlagged()
        {
            StartDrawing();
            ChatOutcome outcome = processor.Process(Ann, "rockte", now);
            Assert.AreEqual(ChatOutcomeKind.Message, outcome.Kind);
            Assert.AreEqual(ChatAudience.Everyone, outcome.Audience);
            Assert.IsTrue(outcome.IsCloseGuess);
        }

        [Test]
        public void DrawerAndSolvedPlayers_TalkPrivately_AndCannotLeak()
        {
            StartDrawing();
            Assert.AreEqual(ChatOutcomeKind.BlockedLeak, processor.Process(Host, "it's a rocket", now).Kind);

            ChatOutcome drawerChat = processor.Process(Host, "good luck", now);
            Assert.AreEqual(ChatAudience.SolvedAndDrawer, drawerChat.Audience);

            processor.Process(Ann, "rocket", now);
            Assert.AreEqual(ChatOutcomeKind.BlockedLeak, processor.Process(Ann, "r0cket haha", now).Kind, "Near-misses count as leaks too.");
            Assert.AreEqual(ChatAudience.SolvedAndDrawer, processor.Process(Ann, "nice drawing", now).Audience);
        }

        [Test]
        public void RateLimit_AppliesPerPlayer()
        {
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(ChatOutcomeKind.Message, processor.Process(Bob, $"msg {i}", now).Kind);
            Assert.AreEqual(ChatOutcomeKind.RateLimited, processor.Process(Bob, "one more", now).Kind);
            Assert.AreEqual(ChatOutcomeKind.Message, processor.Process(Ann, "hi", now).Kind);
        }
    }
}
