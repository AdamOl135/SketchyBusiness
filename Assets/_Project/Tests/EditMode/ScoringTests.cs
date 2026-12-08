using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;

namespace Scrubble.Tests
{
    public class ScoreRulesTests
    {
        private readonly ScoreRules rules = ScoreRules.Default;

        [TestCase(1.0, false, 300)]
        [TestCase(0.5, false, 200)]
        [TestCase(0.0, false, 100)]
        [TestCase(1.0, true, 350)]
        [TestCase(2.0, false, 300)]
        [TestCase(-1.0, false, 100)]
        public void GuesserPoints_ScaleWithTimeLeft(double timeLeft, bool first, int expected)
        {
            Assert.AreEqual(expected, rules.GuesserPoints(timeLeft, first));
        }

        [Test]
        public void DrawerGetsHalf_OfGuessers()
        {
            Assert.AreEqual(275, rules.DrawerPoints(550));
            Assert.AreEqual(0, rules.DrawerPoints(0));
        }
    }

    public class ScoreBoardTests
    {
        [Test]
        public void Rank_TiesShareRank_AndNextRankSkips()
        {
            PlayerId a = new(1), b = new(2), c = new(3), d = new(4);
            List<Standing> standings = ScoreBoard.Rank(new List<(PlayerId, int)> { (a, 300), (b, 500), (c, 300), (d, 100) });

            Assert.AreEqual(b, standings[0].Player);
            Assert.AreEqual(1, standings[0].Rank);
            Assert.AreEqual(a, standings[1].Player, "Equal scores keep the given order.");
            Assert.AreEqual(2, standings[1].Rank);
            Assert.AreEqual(c, standings[2].Player);
            Assert.AreEqual(2, standings[2].Rank);
            Assert.AreEqual(4, standings[3].Rank);
        }

        [Test]
        public void Award_TracksTurnAndTotal_AndIgnoresUnknownPlayers()
        {
            var board = new ScoreBoard();
            PlayerId a = new(1), stranger = new(9);
            board.Add(a);
            board.Award(a, 120);
            board.Award(stranger, 500);
            Assert.AreEqual(120, board.TotalOf(a));
            Assert.AreEqual(120, board.TurnPointsOf(a));
            Assert.AreEqual(0, board.TotalOf(stranger));

            board.BeginTurn();
            Assert.AreEqual(0, board.TurnPointsOf(a));
            Assert.AreEqual(120, board.TotalOf(a));

            board.ResetMatch();
            Assert.AreEqual(0, board.TotalOf(a));
        }
    }

    /// <summary>Scoring and saboteur state as driven by the real state machine.</summary>
    public class MatchScoringTests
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
        private static readonly PlayerId Cat = new(4);

        private double now;
        private MatchStateMachine machine;

        [SetUp]
        public void SetUp()
        {
            now = 0;
            var settings = new MatchSettings
            {
                Rounds = 1, DrawSeconds = 100, ChooseSeconds = 10, WordChoices = 1, Hints = 0, MaxPlayers = 8,
                RoundIntroSeconds = 1, ResultsSeconds = 5, GameOverSeconds = 10, LanguageCode = "en"
            };
            machine = new MatchStateMachine(Host, settings, new OneWord(), () => now, 1, ScoreRules.Default);
            machine.AddPlayer(Host);
            machine.AddPlayer(Ann);
            machine.AddPlayer(Bob);
            machine.SetReady(Ann, true);
            machine.SetReady(Bob, true);
            machine.TryStart();
            Advance(1);
            machine.TryChooseWord(Host, 0);
        }

        private void Advance(double seconds)
        {
            now += seconds;
            machine.Tick();
        }

        [Test]
        public void FasterGuessScoresMore_FirstGetsBonus_DrawerGetsHalf()
        {
            Advance(25); // 75% time left
            machine.SubmitGuess(Ann, "rocket");
            Advance(25); // 50% left
            machine.SubmitGuess(Bob, "rocket");

            Assert.AreEqual(250 + 50, machine.ScoreOf(Ann));
            Assert.AreEqual(200, machine.ScoreOf(Bob));
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual((300 + 200) / 2, machine.ScoreOf(Host));
            Assert.AreEqual(250, machine.TurnPointsOf(Host));
        }

        [Test]
        public void SaboteurState_StartsOnGuess_EndsWithTurn()
        {
            Assert.IsFalse(machine.IsSaboteur(Ann));
            Assert.IsFalse(machine.IsSaboteur(Host), "The drawer is never a saboteur.");

            machine.SubmitGuess(Ann, "rocket");
            Assert.IsTrue(machine.IsSaboteur(Ann));
            Assert.IsTrue(machine.CanSabotage(Ann, Bob), "Bob is still guessing.");
            Assert.IsFalse(machine.CanSabotage(Ann, Host), "Not the drawer.");
            Assert.IsFalse(machine.CanSabotage(Bob, Ann), "Bob is not a saboteur.");

            machine.SubmitGuess(Bob, "rocket");
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.IsFalse(machine.IsSaboteur(Ann), "Saboteur status ends with the turn.");
        }

        [Test]
        public void NobodyGuesses_DrawerGetsNothing()
        {
            Advance(100);
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual(0, machine.ScoreOf(Host));
        }

        [Test]
        public void LateJoinerStartsAtZero_LeaverIsDropped()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.AddPlayer(Cat);
            Assert.AreEqual(0, machine.ScoreOf(Cat));

            machine.RemovePlayer(Ann);
            Assert.AreEqual(0, machine.ScoreOf(Ann));
            foreach (Standing standing in machine.GetStandings())
                Assert.AreNotEqual(Ann, standing.Player);
        }

        [Test]
        public void GuesserLeavingAfterGuessing_PreservesDrawerShare()
        {
            Advance(25); // 75% time left -> Ann gets 300 (250 + 50 first bonus)
            machine.SubmitGuess(Ann, "rocket");
            int annPoints = machine.ScoreOf(Ann);
            machine.RemovePlayer(Ann);

            Advance(25); // 50% time left -> Bob gets 200
            machine.SubmitGuess(Bob, "rocket");
            int bobPoints = machine.ScoreOf(Bob);

            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.AreEqual((annPoints + bobPoints) / 2, machine.ScoreOf(Host),
                "Drawer must keep their half of a departed guesser's turn points.");
        }

        [Test]
        public void ScoresReset_WhenANewMatchStarts()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.ReturnToLobby(LobbyReturnReason.HostRequested);
            machine.SetReady(Ann, true);
            machine.SetReady(Bob, true);
            machine.TryStart();
            Assert.AreEqual(0, machine.ScoreOf(Ann));
        }
    }
}
