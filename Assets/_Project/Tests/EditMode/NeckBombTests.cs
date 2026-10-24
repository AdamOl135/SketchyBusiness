using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>The neck bomb: carrying it, throwing it, and the broken neck it leaves (one blast, several victims).</summary>
    public class NeckBombTests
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
            // Two neck bombs carried at most, a neck stays broken for 8 s and is immune for 6 s afterwards.
            referee = new SabotageReferee(machine, new SabotageRules(0, 0, 3d, 4d, 4, 1f, 2f, 0, 2, 3, 1.5d, 4d, 4d, 2, 2, 1, 2, 2, 8d, 6d), 7);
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
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.NeckBomb, now, out int id));
            return id;
        }

        [Test]
        public void ItTakesTheSlotAndStacksUpToTheLimit()
        {
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.NeckBomb));
            Assert.AreEqual(PickupKind.NeckBomb, referee.AmmoOf(Ann).HeldKind);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Tomato), "One kind at a time.");
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.NeckBomb));
            Assert.AreEqual(2, referee.AmmoOf(Ann).NeckBombs);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.NeckBomb), "At the carry limit.");
        }

        [Test]
        public void ThrowingSpendsOneAndNeedsOne()
        {
            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryThrow(Ann, SabotageKind.NeckBomb, now + 5, out _));

            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            Throw();
            Assert.AreEqual(1, referee.AmmoOf(Ann).NeckBombs);
        }

        [Test]
        public void TheBlastBreaksEveryGuesserInRangeButNeverTheDrawer()
        {
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            int id = Throw();

            Assert.IsTrue(referee.ResolveBlast(id, Bob, now, out double until));
            Assert.AreEqual(now + 8d, until, 1e-6);
            Assert.IsTrue(referee.ResolveBlast(id, Cy, now, out _));
            Assert.IsFalse(referee.ResolveBlast(id, Host, now, out _), "The drawer is never a target.");
            Assert.IsFalse(referee.ResolveBlast(id, Ann, now, out _), "A saboteur has already guessed: not a target.");

            Assert.IsTrue(referee.IsNeckBroken(Bob, now + 1));
            Assert.IsTrue(referee.IsNeckBroken(Cy, now + 1));
            Assert.IsFalse(referee.IsNeckBroken(Host, now + 1));
            Assert.AreEqual(1, referee.Log.AttackersOf(Bob).Count);
            Assert.AreEqual(1, referee.Log.AttackersOf(Cy).Count, "One blast, one log entry per victim.");
        }

        [Test]
        public void ANeckHealsAfterTheRuleTimeAndThenIsImmuneForAWhile()
        {
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            int first = Throw();
            double broken = now;
            Assert.IsTrue(referee.ResolveBlast(first, Bob, now, out _));

            var changes = new List<PlayerId>();
            referee.NeckChanged += changes.Add;
            referee.HealNecks(now + 7.9d);
            Assert.IsEmpty(changes, "Not healed yet.");
            referee.HealNecks(broken + 8.1d);
            CollectionAssert.AreEqual(new[] { Bob }, changes);
            Assert.IsFalse(referee.IsNeckBroken(Bob, broken + 8.1d));

            // Healed at +8, immune until +14: a second blast at +10 does nothing, at +15 it works again.
            now = broken + 10d;
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.NeckBomb, now, out int second));
            Assert.IsFalse(referee.ResolveBlast(second, Bob, now, out _), "Immune right after healing.");
        }

        [Test]
        public void ANeckCanNotBeBrokenTwiceWhileItIsBroken()
        {
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            int first = Throw();
            Assert.IsTrue(referee.ResolveBlast(first, Bob, now, out _));
            int second = Throw();
            Assert.IsFalse(referee.ResolveBlast(second, Bob, now, out _));
        }

        [Test]
        public void TheTurnEndingMendsEveryNeck()
        {
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            int id = Throw();
            referee.ResolveBlast(id, Bob, now, out _);
            referee.ResolveBlast(id, Cy, now, out _);

            var changes = new List<PlayerId>();
            referee.NeckChanged += changes.Add;
            machine.SubmitGuess(Bob, "rocket");
            machine.SubmitGuess(Cy, "rocket"); // Everyone has guessed: the turn ends.

            Assert.AreNotEqual(MatchPhase.Drawing, machine.Phase);
            CollectionAssert.AreEquivalent(new[] { Bob, Cy }, changes);
            Assert.AreEqual(0d, referee.NeckBrokenUntil(Bob));
        }

        [Test]
        public void TheBlastIsReportedAsAHitForTheMissions()
        {
            referee.TryPickUp(Ann, PickupKind.NeckBomb);
            int id = Throw();
            var hits = new List<(PlayerId attacker, PlayerId victim, SabotageKind kind)>();
            referee.HitApplied += (attacker, victim, kind) => hits.Add((attacker, victim, kind));
            referee.ResolveBlast(id, Bob, now, out _);
            Assert.AreEqual((Ann, Bob, SabotageKind.NeckBomb), hits[0]);
        }
    }
}
