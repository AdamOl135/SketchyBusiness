using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>Empty starting inventory, the new pickups, the needle (one blind eye) and the serum (grab and throw).</summary>
    public class PickupInventoryTests
    {
        private static readonly PlayerId Ann = new(2);
        private SabotageLedger ledger;

        [SetUp]
        public void SetUp()
        {
            // The game's rules: nothing at the start, everything from pickups (a tomato pickup gives two).
            ledger = new SabotageLedger(new SabotageRules(0, 0, 3d, 4d, 4, 1f, 2f, 0, 2, 3, 1.5d, 4d, 4d, 2, 2, 1, 2));
            ledger.BeginTurn();
        }

        [Test]
        public void EveryoneStartsEmpty()
        {
            SabotageAmmo ammo = ledger.AmmoOf(Ann);
            Assert.AreEqual(0, ammo.TotalTomatoes);
            Assert.AreEqual(0, ammo.TotalPoop);
            Assert.AreEqual(0, ammo.TotalBombs);
            Assert.AreEqual(0, ammo.Needles);
            Assert.AreEqual(0, ammo.Serum);
            Assert.AreEqual(SabotageDenial.NoAmmo, ledger.CanThrow(Ann, SabotageKind.Tomato, 0));
        }

        [Test]
        public void Pickups_AddTheirAmounts_UpToTheCarryLimits()
        {
            ledger.TakePickup(Ann, PickupKind.Tomato);
            Assert.AreEqual(2, ledger.AmmoOf(Ann).TotalTomatoes, "A tomato pickup gives two.");
            ledger.TakePickup(Ann, PickupKind.Tomato);
            Assert.AreEqual(4, ledger.AmmoOf(Ann).TotalTomatoes);
            Assert.IsFalse(ledger.CanTakePickup(Ann, PickupKind.Tomato), "Limit is four.");

            for (int i = 0; i < 5; i++)
            {
                ledger.TakePickup(Ann, PickupKind.ShakeBomb);
                ledger.TakePickup(Ann, PickupKind.Needle);
                ledger.TakePickup(Ann, PickupKind.Serum);
                ledger.TakePickup(Ann, PickupKind.Poop);
            }
            SabotageAmmo ammo = ledger.AmmoOf(Ann);
            Assert.AreEqual(2, ammo.TotalBombs);
            Assert.AreEqual(2, ammo.Needles);
            Assert.AreEqual(1, ammo.Serum);
            Assert.AreEqual(2, ammo.TotalPoop);
        }

        [Test]
        public void CarriedItemsSurviveTheTurn_ButNotTheMatch()
        {
            ledger.TakePickup(Ann, PickupKind.Needle);
            ledger.TakePickup(Ann, PickupKind.ShakeBomb);
            ledger.BeginTurn();
            Assert.AreEqual(1, ledger.AmmoOf(Ann).Needles);
            Assert.AreEqual(1, ledger.AmmoOf(Ann).TotalBombs);
            ledger.ResetMatch();
            Assert.AreEqual(0, ledger.AmmoOf(Ann).Needles);
            Assert.AreEqual(0, ledger.AmmoOf(Ann).TotalBombs);
        }

        [Test]
        public void CarriedShakeBombsAreThrowable()
        {
            ledger.TakePickup(Ann, PickupKind.ShakeBomb);
            Assert.AreEqual(SabotageDenial.None, ledger.CanThrow(Ann, SabotageKind.ShakeBomb, 0));
            ledger.Consume(Ann, SabotageKind.ShakeBomb, 0);
            Assert.AreEqual(0, ledger.AmmoOf(Ann).TotalBombs);
        }

        [Test]
        public void TheSerumLastsUntilItIsEnded_AndWearsOffWithTheTurn()
        {
            ledger.TakePickup(Ann, PickupKind.Serum);
            Assert.IsTrue(ledger.CanUseSerum(Ann));
            ledger.UseSerum(Ann);
            Assert.IsTrue(ledger.IsSerumActive(Ann));
            Assert.IsFalse(ledger.CanUseSerum(Ann), "Already working.");
            ledger.BeginTurn();
            Assert.IsFalse(ledger.IsSerumActive(Ann));
            Assert.AreEqual(0, ledger.AmmoOf(Ann).Serum, "It was drunk.");
        }
    }

    public class NeedleAndSerumTests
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
        private SabotageReferee referee;
        private readonly List<(PlayerId carrier, PlayerId target, bool carrying, bool thrown)> carryEvents = new();

        [SetUp]
        public void SetUp()
        {
            now = 0;
            carryEvents.Clear();
            var settings = new MatchSettings
            {
                Rounds = 1, DrawSeconds = 100, ChooseSeconds = 10, WordChoices = 1, Hints = 0, MaxPlayers = 8,
                RoundIntroSeconds = 1, ResultsSeconds = 5, GameOverSeconds = 10, LanguageCode = "en"
            };
            machine = new MatchStateMachine(Host, settings, new OneWord(), () => now, 1);
            referee = new SabotageReferee(machine, new SabotageRules(0, 0, 3d, 4d, 4, 1f, 2f, 0, 2, 3, 1.5d, 4d, 4d, 2, 2, 1, 2), 7);
            referee.CarryChanged += (c, t, carrying, thrown) => carryEvents.Add((c, t, carrying, thrown));
            machine.PhaseChanged += referee.HandlePhaseChanged;

            foreach (PlayerId player in new[] { Host, Ann, Bob, Cat })
            {
                machine.AddPlayer(player);
                machine.SetReady(player, true);
            }
            machine.TryStart();
            now += 1;
            machine.Tick();
            machine.TryChooseWord(Host, 0); // Host draws; Ann, Bob and Cat guess.
            machine.SubmitGuess(Ann, "rocket"); // Ann is a saboteur.
        }

        private void EndTheTurn()
        {
            now += 500;
            machine.Tick();
        }

        // ---------- Needle ----------

        [Test]
        public void NeedleNeedsASaboteurAndANeedle_AndHasACooldown()
        {
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryInject(Bob, now, out _));
            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryInject(Ann, now, out _), "No needle yet.");

            referee.TryPickUp(Ann, PickupKind.Needle);
            referee.TryPickUp(Ann, PickupKind.Needle);
            Assert.AreEqual(SabotageDenial.None, referee.TryInject(Ann, now, out int first));
            Assert.Greater(first, 0);
            Assert.AreEqual(SabotageDenial.Cooldown, referee.TryInject(Ann, now + 1, out _));
            Assert.AreEqual(SabotageDenial.None, referee.TryInject(Ann, now + 3, out _));
            Assert.AreEqual(0, referee.AmmoOf(Ann).Needles);
        }

        [Test]
        public void ANeedleHitBlindsOneEye_UntilTheTurnEnds_AndDoesNotStack()
        {
            referee.TryPickUp(Ann, PickupKind.Needle);
            referee.TryPickUp(Ann, PickupKind.Needle);

            referee.TryInject(Ann, now, out int first);
            Assert.IsTrue(referee.ResolveInject(first, Bob, out byte eye));
            Assert.That(eye, Is.InRange(1, 2));
            Assert.AreEqual(eye, referee.AmmoOf(Bob).BlindEye);

            referee.TryInject(Ann, now + 3, out int second);
            Assert.IsFalse(referee.ResolveInject(second, Bob, out _), "Already blind.");
            Assert.IsFalse(referee.ResolveInject(second, Host, out _), "The drawer cannot be blinded.");

            EndTheTurn();
            Assert.AreEqual(0, referee.AmmoOf(Bob).BlindEye, "Sight returns with the turn.");
        }

        [Test]
        public void AMissedNeedleStillCostsTheNeedle()
        {
            referee.TryPickUp(Ann, PickupKind.Needle);
            referee.TryInject(Ann, now, out int id);
            Assert.IsFalse(referee.ResolveInject(id, default, out _));
            Assert.AreEqual(0, referee.AmmoOf(Ann).Needles);
        }

        // ---------- Serum ----------

        [Test]
        public void TheSerumIsDrunkOnYourself_AndOnlyBySaboteurs()
        {
            referee.TryPickUp(Bob, PickupKind.Serum);
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryUseSerum(Bob));

            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryUseSerum(Ann), "Ann has none yet.");
            referee.TryPickUp(Ann, PickupKind.Serum);
            Assert.AreEqual(SabotageDenial.None, referee.TryUseSerum(Ann));
            Assert.IsTrue(referee.AmmoOf(Ann).SerumActive);
            Assert.AreEqual(0, referee.AmmoOf(Ann).Serum);
        }

        [Test]
        public void GrabNeedsTheSerumActive_AGuesser_AndFreeHands()
        {
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryGrab(Ann, Bob), "No serum drunk yet.");

            referee.TryPickUp(Ann, PickupKind.Serum);
            referee.TryUseSerum(Ann);
            Assert.AreNotEqual(SabotageDenial.None, referee.TryGrab(Ann, Host), "The drawer is not a target.");
            Assert.AreNotEqual(SabotageDenial.None, referee.TryGrab(Ann, Ann));
            Assert.AreEqual(SabotageDenial.None, referee.TryGrab(Ann, Bob));
            Assert.IsTrue(referee.AmmoOf(Ann).Carrying);
            Assert.AreEqual(Bob, referee.CarriedBy(Ann));
            Assert.AreNotEqual(SabotageDenial.None, referee.TryGrab(Ann, Cat), "Hands are full.");
        }

        [Test]
        public void ThrowingTheCarriedPlayer_UsesUpTheSerum_PuttingDownDoesNot()
        {
            referee.TryPickUp(Ann, PickupKind.Serum);
            referee.TryUseSerum(Ann);
            referee.TryGrab(Ann, Bob);

            Assert.IsTrue(referee.Release(Ann, thrown: false, out PlayerId down));
            Assert.AreEqual(Bob, down);
            Assert.IsTrue(referee.AmmoOf(Ann).SerumActive, "Still strong after a gentle put-down.");

            referee.TryGrab(Ann, Cat);
            Assert.IsTrue(referee.Release(Ann, thrown: true, out PlayerId thrownPlayer));
            Assert.AreEqual(Cat, thrownPlayer);
            Assert.IsFalse(referee.AmmoOf(Ann).SerumActive, "One throw and the arms shrink again.");
            Assert.IsTrue(carryEvents.Exists(e => e.thrown && e.target == Cat));
        }

        [Test]
        public void TheEndOfTheTurn_PutsTheCarriedPlayerDown_AndEndsTheSerum()
        {
            referee.TryPickUp(Ann, PickupKind.Serum);
            referee.TryUseSerum(Ann);
            referee.TryGrab(Ann, Bob);

            EndTheTurn();

            Assert.IsFalse(referee.IsCarrying(Ann));
            Assert.IsFalse(referee.IsCarried(Bob));
            Assert.IsTrue(carryEvents.Exists(e => !e.carrying && e.target == Bob));
        }

        [Test]
        public void ALeavingPlayer_ReleasesAnyoneTheyHold()
        {
            referee.TryPickUp(Ann, PickupKind.Serum);
            referee.TryUseSerum(Ann);
            referee.TryGrab(Ann, Bob);

            referee.RemovePlayer(Ann);

            Assert.IsFalse(referee.IsCarried(Bob));
        }
    }
}
