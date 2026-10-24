using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>Missions: the board, the config's picks, bonus points and the referee's hit and coin events.</summary>
    public class MissionTests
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
        private SabotageReferee referee;

        [SetUp]
        public void SetUp()
        {
            now = 0;
            var settings = new MatchSettings
            {
                Rounds = 1, DrawSeconds = 100, ChooseSeconds = 10, WordChoices = 1, Hints = 0, MaxPlayers = 8,
                RoundIntroSeconds = 1, ResultsSeconds = 5, GameOverSeconds = 10, LanguageCode = "en"
            };
            machine = new MatchStateMachine(Host, settings, new OneWord(), () => now, 1);
            referee = new SabotageReferee(machine, new SabotageRules(0, 0, 3d, 4d, 4, 1f, 2f, 0, 2, 3, 1.5d, 4d, 4d, 2, 2, 1, 2), 7);
            machine.PhaseChanged += referee.HandlePhaseChanged;
            foreach (PlayerId player in new[] { Host, Ann, Bob })
            {
                machine.AddPlayer(player);
                machine.SetReady(player, true);
            }
            machine.TryStart();
            now += 1;
            machine.Tick();
            machine.TryChooseWord(Host, 0); // Host draws; Ann and Bob guess.
        }

        // ---------- Board ----------

        [Test]
        public void AMissionIsAssignedOnceAndFinishedExactlyOnce()
        {
            var board = new MissionBoard();
            Assert.IsTrue(board.Assign(Ann, new MissionEntry(MissionKind.CollectCoins, 2, 50)));
            Assert.IsFalse(board.Assign(Ann, new MissionEntry(MissionKind.PoopHits, 1, 10)), "One mission per player per turn.");

            Assert.IsFalse(board.Record(Ann, MissionKind.PoopHits, out _), "Other events do not count.");
            Assert.IsFalse(board.Record(Ann, MissionKind.CollectCoins, out _));
            Assert.IsTrue(board.Record(Ann, MissionKind.CollectCoins, out Mission finished));
            Assert.AreEqual(50, finished.Reward);
            Assert.IsTrue(finished.Done);
            Assert.IsFalse(board.Record(Ann, MissionKind.CollectCoins, out _), "Paid out once.");
        }

        [Test]
        public void PlayersWithoutAMissionEarnNothing()
        {
            var board = new MissionBoard();
            Assert.IsFalse(board.Record(Bob, MissionKind.CollectCoins, out _));
        }

        [Test]
        public void ClearAndRemoveDropMissionsAndTellTheListeners()
        {
            var board = new MissionBoard();
            var changed = new List<PlayerId>();
            board.Changed += changed.Add;
            board.Assign(Ann, new MissionEntry(MissionKind.TomatoHits, 3, 50));
            board.Assign(Bob, new MissionEntry(MissionKind.BatHits, 2, 60));
            changed.Clear();

            board.Remove(Ann);
            board.Clear();
            Assert.AreEqual(0, board.Count);
            CollectionAssert.AreEquivalent(new[] { Ann, Bob }, changed);
        }

        [Test]
        public void OnlyTomatoPoopAndBatHitsAreMissionEvents()
        {
            Assert.IsTrue(MissionBoard.TryKindFor(SabotageKind.Poop, out MissionKind poop));
            Assert.AreEqual(MissionKind.PoopHits, poop);
            Assert.IsTrue(MissionBoard.TryKindFor(SabotageKind.Tomato, out MissionKind tomato));
            Assert.AreEqual(MissionKind.TomatoHits, tomato);
            Assert.IsTrue(MissionBoard.TryKindFor(SabotageKind.Bat, out MissionKind bat));
            Assert.AreEqual(MissionKind.BatHits, bat);
            Assert.IsFalse(MissionBoard.TryKindFor(SabotageKind.Needle, out _));
        }

        // ---------- Config ----------

        [Test]
        public void MapsWithoutWaterNeverGetTheOverboardMission()
        {
            var config = ScriptableObject.CreateInstance<MissionConfig>();
            var random = new System.Random(3);
            for (int i = 0; i < 200; i++)
            {
                Assert.IsTrue(config.TryPick(random, overboardPossible: false, out MissionEntry entry));
                Assert.AreNotEqual(MissionKind.Overboard, entry.Kind);
            }

            bool sawOverboard = false;
            for (int i = 0; i < 200; i++)
            {
                config.TryPick(random, overboardPossible: true, out MissionEntry entry);
                sawOverboard |= entry.Kind == MissionKind.Overboard;
            }
            Assert.IsTrue(sawOverboard);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void TheNextMissionIsADifferentKind()
        {
            var config = ScriptableObject.CreateInstance<MissionConfig>();
            var random = new System.Random(5);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsTrue(config.TryPick(random, true, out MissionEntry next, MissionKind.PoopHits));
                Assert.AreNotEqual(MissionKind.PoopHits, next.Kind);
            }
            Object.DestroyImmediate(config);
        }

        [Test]
        public void MissionRewardsStayWellBelowAGuess()
        {
            foreach (MissionEntry entry in MissionConfig.DefaultMissions())
            {
                Assert.Greater(entry.Target, 0);
                Assert.That(entry.Reward, Is.InRange(1, 100), entry.Kind.ToString());
            }
        }

        // ---------- Bonus points ----------

        [Test]
        public void BonusPointsCountForThePlayerButNotForTheDrawersShare()
        {
            machine.SubmitGuess(Ann, "rocket");
            int annGuess = machine.TurnPointsOf(Ann);
            Assert.Greater(annGuess, 0);

            Assert.IsTrue(machine.AwardBonus(Ann, 50));
            Assert.AreEqual(annGuess + 50, machine.TurnPointsOf(Ann));
            Assert.AreEqual(annGuess + 50, machine.ScoreOf(Ann));

            machine.SubmitGuess(Bob, "rocket"); // Everyone has guessed: the turn ends and the drawer is paid.
            int drawerWithBonus = machine.ScoreOf(Host);

            // The same turn without the bonus pays the drawer the same.
            SetUp();
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Bob, "rocket");
            Assert.AreEqual(machine.ScoreOf(Host), drawerWithBonus);
        }

        [Test]
        public void BonusPointsOnlyWhileADrawingTurnIsOn()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Bob, "rocket");
            Assert.AreNotEqual(MatchPhase.Drawing, machine.Phase);
            Assert.IsFalse(machine.AwardBonus(Ann, 50));
            Assert.IsFalse(machine.AwardBonus(new PlayerId(99), 50), "Not in the match.");
        }

        // ---------- Referee events ----------

        [Test]
        public void ANonGuesserCannotCollectACoinAndAGuesserCan()
        {
            int coins = 0;
            referee.CoinCollected += _ => coins++;

            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUp(Ann, PickupKind.Coin));
            Assert.AreEqual(0, coins);

            machine.SubmitGuess(Ann, "rocket");
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Coin));
            Assert.AreEqual(1, coins);
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue, "Coins are not items: the slot stays free.");
        }

        [Test]
        public void CoinsFitEvenWhenTheHandsAreFull()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryPickUp(Ann, PickupKind.Tomato);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Coin));
        }

        [Test]
        public void ARefereeHitIsReportedWithWhoThrewWhatAtWhom()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryPickUp(Ann, PickupKind.Tomato);

            var hits = new List<(PlayerId attacker, PlayerId victim, SabotageKind kind)>();
            referee.HitApplied += (attacker, victim, kind) => hits.Add((attacker, victim, kind));

            now += 5;
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.Tomato, now, out int throwId));
            Assert.IsTrue(referee.ResolveHit(throwId, Bob, now, out _));

            Assert.AreEqual(1, hits.Count);
            Assert.AreEqual((Ann, Bob, SabotageKind.Tomato), hits[0]);
        }
    }
}
