using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>The confusion potion: carrying and throwing it, and the reversed controls it causes (the drawer included).</summary>
    public class PotionTests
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
        private static readonly PlayerId Cy = new(4);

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
            // Carry 2 potions; controls stay reversed for 8 s and the player is immune for 5 s afterwards.
            referee = new SabotageReferee(machine, new SabotageRules(0, 0, 3d, 4d, 4, 1f, 2f, 0, 2, 3, 1.5d, 4d, 4d, 2, 2, 1, 2, 2, 8d, 6d, 2, 8d, 5d), 7);
            machine.PhaseChanged += referee.HandlePhaseChanged;
            foreach (PlayerId player in new[] { Host, Ann, Bob, Cy })
            {
                machine.AddPlayer(player);
                machine.SetReady(player, true);
            }
            machine.TryStart();
            now += 1;
            machine.Tick();
            machine.TryChooseWord(Host, 0); // Host draws; Ann, Bob and Cy guess.
            machine.SubmitGuess(Ann, "rocket"); // Ann is a saboteur; Bob and Cy are still guessing.
        }

        private int Throw()
        {
            now += 5;
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.Potion, now, out int id));
            return id;
        }

        [Test]
        public void ItTakesTheSlotAndStacksUpToTheLimit()
        {
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Potion));
            Assert.AreEqual(PickupKind.Potion, referee.AmmoOf(Ann).HeldKind);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.NeckBomb));
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Potion));
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Potion), "At the carry limit.");
            Assert.AreEqual(2, referee.AmmoOf(Ann).Potions);
        }

        [Test]
        public void ThrowingNeedsAPotionAndSpendsOne()
        {
            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryThrow(Ann, SabotageKind.Potion, now + 5, out _));
            referee.TryPickUp(Ann, PickupKind.Potion);
            Throw();
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue);
        }

        [Test]
        public void AGuesserIsConfusedForTheRuleTime()
        {
            referee.TryPickUp(Ann, PickupKind.Potion);
            int id = Throw();
            Assert.IsTrue(referee.ResolveHit(id, Bob, now, out _));
            Assert.IsTrue(referee.IsConfused(Bob, now + 7.9d));
            Assert.AreEqual(now + 8d, referee.ConfusedUntil(Bob), 1e-6);
            Assert.IsFalse(referee.IsConfused(Cy, now), "Only the player it hit.");
        }

        [Test]
        public void ItWorksOnTheDrawerToo()
        {
            referee.TryPickUp(Ann, PickupKind.Potion);
            int id = Throw();
            Assert.IsTrue(referee.ResolveHit(id, Host, now, out _));
            Assert.IsTrue(referee.IsConfused(Host, now));
        }

        [Test]
        public void NotOnTheThrowerOrAPlayerWhoHasAlreadyGuessed()
        {
            machine.SubmitGuess(Bob, "rocket"); // Bob is a saboteur now: Cy keeps the turn open.
            referee.TryPickUp(Ann, PickupKind.Potion);
            referee.TryPickUp(Ann, PickupKind.Potion);
            int first = Throw();
            Assert.IsFalse(referee.ResolveHit(first, Ann, now, out _), "Not yourself.");
            int second = Throw();
            Assert.IsFalse(referee.ResolveHit(second, Bob, now, out _), "A player who has guessed is not a target.");
        }

        [Test]
        public void OnlySaboteursMayThrowIt()
        {
            referee.TryPickUp(Ann, PickupKind.Potion);
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUp(Bob, PickupKind.Potion));
        }

        [Test]
        public void ItHealsThenGivesAShortImmunity()
        {
            referee.TryPickUp(Ann, PickupKind.Potion);
            referee.TryPickUp(Ann, PickupKind.Potion);
            int first = Throw();
            double hit = now;
            referee.ResolveHit(first, Bob, now, out _);

            var changes = new List<PlayerId>();
            referee.ConfusionChanged += changes.Add;
            referee.HealConfusion(hit + 7.9d);
            Assert.IsEmpty(changes);
            referee.HealConfusion(hit + 8.1d);
            CollectionAssert.AreEqual(new[] { Bob }, changes);

            now = hit + 10d; // Normal again at +8, immune until +13.
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.Potion, now, out int second));
            Assert.IsFalse(referee.ResolveHit(second, Bob, now, out _), "Still immune.");
        }

        [Test]
        public void TheTurnEndingClearsIt()
        {
            referee.TryPickUp(Ann, PickupKind.Potion);
            int id = Throw();
            referee.ResolveHit(id, Host, now, out _);
            machine.SubmitGuess(Bob, "rocket");
            machine.SubmitGuess(Cy, "rocket");
            Assert.AreNotEqual(MatchPhase.Drawing, machine.Phase);
            Assert.AreEqual(0d, referee.ConfusedUntil(Host));
        }

        [Test]
        public void ScrambleReversesMoveLookAndMirrorsThePointer()
        {
            InputScramble.Active = true;
            try
            {
                Assert.AreEqual(new UnityEngine.Vector2(-1f, 0.5f), InputScramble.Move(new UnityEngine.Vector2(1f, -0.5f)));
                Assert.AreEqual(new UnityEngine.Vector2(2f, -3f), InputScramble.Look(new UnityEngine.Vector2(-2f, 3f)));
            }
            finally
            {
                InputScramble.Active = false;
            }
            Assert.AreEqual(new UnityEngine.Vector2(1f, 2f), InputScramble.Move(new UnityEngine.Vector2(1f, 2f)));
        }
    }
}
