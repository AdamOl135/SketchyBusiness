using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using UnityEngine;

namespace Scrubble.Tests
{
    public class PoopAmmoTests
    {
        private static readonly PlayerId Ann = new(2);
        private SabotageLedger ledger;

        [SetUp]
        public void SetUp()
        {
            ledger = new SabotageLedger(SabotageRules.Default);
            ledger.BeginTurn();
        }

        [Test]
        public void TwoPoopPerTurn_OneMoreFromAPickup_SameThreeSecondCooldown()
        {
            Assert.AreEqual(2, ledger.AmmoOf(Ann).Poop);
            ledger.AddCarriedPoop(Ann);
            ledger.AddCarriedPoop(Ann); // Limit is one.
            Assert.AreEqual(1, ledger.AmmoOf(Ann).CarriedPoop);
            Assert.IsFalse(ledger.CanCarryMorePoop(Ann));

            double now = 0;
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(SabotageDenial.None, ledger.CanThrow(Ann, SabotageKind.Poop, now));
                ledger.Consume(Ann, SabotageKind.Poop, now);
                Assert.AreEqual(SabotageDenial.Cooldown, ledger.CanThrow(Ann, SabotageKind.Poop, now + 2.9));
                now += 3;
            }
            Assert.AreEqual(SabotageDenial.NoAmmo, ledger.CanThrow(Ann, SabotageKind.Poop, now));
            Assert.AreEqual(SabotageDenial.None, ledger.CanThrow(Ann, SabotageKind.Tomato, now), "Tomatoes are separate.");
        }

        [Test]
        public void CarriedPoopSurvivesTheTurn_ButNotTheMatch()
        {
            ledger.AddCarriedPoop(Ann);
            ledger.BeginTurn();
            Assert.AreEqual(1, ledger.AmmoOf(Ann).CarriedPoop);
            ledger.ResetMatch();
            Assert.AreEqual(0, ledger.AmmoOf(Ann).CarriedPoop);
        }
    }

    public class BatRulesTests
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
        private static readonly PlayerId Dan = new(5);

        private double now;
        private MatchStateMachine machine;
        private SabotageReferee referee;
        private readonly List<BatLoss> losses = new();

        [SetUp]
        public void SetUp()
        {
            now = 0;
            losses.Clear();
            var settings = new MatchSettings
            {
                Rounds = 1, DrawSeconds = 100, ChooseSeconds = 10, WordChoices = 1, Hints = 0, MaxPlayers = 8,
                RoundIntroSeconds = 1, ResultsSeconds = 5, GameOverSeconds = 10, LanguageCode = "en"
            };
            machine = new MatchStateMachine(Host, settings, new OneWord(), () => now, 1);
            // The game's rules: nothing in hand at the start of a turn, everything from pickups.
            referee = new SabotageReferee(machine, new SabotageRules(0, 0, 3d, 4d, 3, 1f, 2f, 0, 1, 3), 7);
            referee.BatLost += (how, _) => losses.Add(how);
            machine.PhaseChanged += referee.HandlePhaseChanged;

            foreach (PlayerId player in new[] { Host, Ann, Bob, Cat, Dan })
            {
                machine.AddPlayer(player);
                machine.SetReady(player, true);
            }
            machine.TryStart();
            now += 1;
            machine.Tick();
            machine.TryChooseWord(Host, 0); // Host draws; Ann, Bob, Cat and Dan guess (Dan never does, so the turn stays open).
            machine.SubmitGuess(Ann, "rocket"); // Ann is a saboteur.
        }

        [Test]
        public void OnlyOneBatExists_OnlyPlayersWhoGuessedCanTakeIt()
        {
            Assert.AreEqual(SabotageDenial.IsDrawer, referee.TryPickUpBat(Host));
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUpBat(Bob), "Bob has not guessed yet.");

            machine.SubmitGuess(Cat, "rocket");
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUpBat(Cat));
            Assert.AreEqual(Cat, referee.BatHolder);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUpBat(Ann), "Someone already has it.");
            Assert.AreEqual(3, referee.AmmoOf(Cat).BatHitsLeft);
            Assert.AreEqual(0, referee.AmmoOf(Ann).BatHitsLeft);
        }

        [Test]
        public void OnlyASaboteurHoldingTheBatCanSwing_WithACooldown()
        {
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TrySwing(Bob, now, out _), "Bob hasn't guessed yet.");

            machine.SubmitGuess(Cat, "rocket");
            referee.TryPickUpBat(Cat);
            Assert.AreEqual(SabotageDenial.NoBat, referee.TrySwing(Ann, now, out _), "Ann is a saboteur but Cat holds the bat.");
            referee.TryDropBat(Cat);
            referee.TryPickUpBat(Ann);
            Assert.AreEqual(SabotageDenial.None, referee.TrySwing(Ann, now, out int first));
            Assert.Greater(first, 0);
            Assert.AreEqual(SabotageDenial.Cooldown, referee.TrySwing(Ann, now + 1.4, out _));
            Assert.AreEqual(SabotageDenial.None, referee.TrySwing(Ann, now + 1.5, out _));
        }

        [Test]
        public void ThreeHitsBreakTheBat_MissesCostNothing()
        {
            referee.TryPickUpBat(Ann);

            referee.TrySwing(Ann, now, out int miss);
            Assert.IsFalse(referee.ResolveBatHit(miss, default, now, out _));
            Assert.AreEqual(3, referee.BatHitsLeft);

            int hits = 0;
            foreach (PlayerId victim in new[] { Bob, Cat })
            {
                now += 2;
                referee.TrySwing(Ann, now, out int swing);
                Assert.IsTrue(referee.ResolveBatHit(swing, victim, now, out bool broke));
                Assert.IsFalse(broke);
                hits++;
            }
            Assert.AreEqual(1, referee.BatHitsLeft);

            // Bob's tumble (4 s) plus 4 s of immunity are over 8 s after his hit.
            now += 8;
            referee.TrySwing(Ann, now, out int last);
            Assert.IsTrue(referee.ResolveBatHit(last, Bob, now, out bool broken));
            Assert.IsTrue(broken);
            Assert.IsFalse(referee.BatIsHeld);
            CollectionAssert.AreEqual(new[] { BatLoss.Broken }, losses);
        }

        [Test]
        public void ABatVictimCannotBeHitAgainUntilFourSecondsAfterGettingUp()
        {
            referee.TryPickUpBat(Ann);
            referee.TrySwing(Ann, now, out int first);
            Assert.IsTrue(referee.ResolveBatHit(first, Bob, now, out _));

            now += 7.9; // Still tumbling or immune.
            referee.TrySwing(Ann, now, out int second);
            Assert.IsFalse(referee.ResolveBatHit(second, Bob, now, out _));
            Assert.AreEqual(2, referee.BatHitsLeft, "The blocked hit didn't wear the bat.");

            now += 1.6; // 9.5 s after the first hit, and past the swing cooldown.
            referee.TrySwing(Ann, now, out int third);
            Assert.IsTrue(referee.ResolveBatHit(third, Bob, now, out _));
        }

        [Test]
        public void OnlyPlayersStillGuessingCanBeHit_NeverTheDrawer()
        {
            referee.TryPickUpBat(Ann);
            machine.SubmitGuess(Cat, "rocket");

            referee.TrySwing(Ann, now, out int atCat);
            Assert.IsFalse(referee.ResolveBatHit(atCat, Cat, now, out _), "Cat already guessed.");
            now += 2;
            referee.TrySwing(Ann, now, out int atDrawer);
            Assert.IsFalse(referee.ResolveBatHit(atDrawer, Host, now, out _));
        }

        [Test]
        public void DroppingTheBat_LetsAnyoneTakeIt()
        {
            machine.SubmitGuess(Cat, "rocket");
            referee.TryPickUpBat(Ann);
            Assert.IsFalse(referee.TryDropBat(Cat), "Only the holder can drop it.");
            Assert.IsTrue(referee.TryDropBat(Ann));
            CollectionAssert.AreEqual(new[] { BatLoss.Dropped }, losses);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUpBat(Cat));
        }

        [Test]
        public void TheBatGoesBackToTheMapWhenTheTurnEnds_OrWhenTheHolderLeaves()
        {
            referee.TryPickUpBat(Ann);
            machine.SubmitGuess(Bob, "rocket");
            machine.SubmitGuess(Cat, "rocket");
            machine.SubmitGuess(Dan, "rocket"); // Everyone guessed: the turn ends.
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.IsFalse(referee.BatIsHeld);
            CollectionAssert.AreEqual(new[] { BatLoss.Returned }, losses);

            now += 10;
            machine.Tick();
            machine.TryChooseWord(machine.Drawer, 0);
            PlayerId holder = machine.Drawer == Cat ? Bob : Cat;
            machine.SubmitGuess(holder, "rocket");
            referee.TryPickUpBat(holder);
            referee.RemovePlayer(holder);
            Assert.IsFalse(referee.BatIsHeld);
            Assert.AreEqual(BatLoss.Returned, losses[^1]);
        }

        [Test]
        public void PoopPickupsAreSeparateFromTomatoes()
        {
            // One poop pickup fits (the limit is one); with the single slot a tomato can't join it.
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Poop));
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Poop), "At the poop limit.");
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Tomato), "The slot holds poop.");
            Assert.AreEqual(1, referee.AmmoOf(Ann).CarriedPoop);
            Assert.AreEqual(0, referee.AmmoOf(Ann).Carried);
        }

        [Test]
        public void PoopCanBeThrownBySaboteurs()
        {
            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryThrow(Ann, SabotageKind.Poop, now, out _), "Hands start empty.");
            referee.TryPickUp(Ann, PickupKind.Poop);
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.Poop, now, out int id));
            Assert.IsTrue(referee.ResolveHit(id, Bob, now, out _));
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryThrow(Bob, SabotageKind.Poop, now, out _));
            Assert.AreEqual(SabotageKind.Poop, referee.Log.Entries[0].Kind);
        }
    }

    public class BatSwingMathTests
    {
        private static readonly PlayerId Bob = new(3);
        private static readonly PlayerId Cat = new(4);

        [Test]
        public void SwingReachesTheNearestPlayerInFront_WithinReachAndCone()
        {
            var candidates = new List<BatSwing.Candidate>
            {
                new(Bob, new Vector3(0f, 0f, 3f)),   // Too far.
                new(Cat, new Vector3(0.3f, 0f, 1.5f))
            };
            Assert.IsTrue(BatSwing.TryPickTarget(Vector3.zero, Vector3.forward, candidates, 2f, 55f, out PlayerId hit));
            Assert.AreEqual(Cat, hit);
        }

        [Test]
        public void NobodyBehindOrFarToTheSideIsHit()
        {
            var candidates = new List<BatSwing.Candidate>
            {
                new(Bob, new Vector3(0f, 0f, -1f)),   // Behind.
                new(Cat, new Vector3(1.9f, 0f, 0.3f)) // Nearly at right angles.
            };
            Assert.IsFalse(BatSwing.TryPickTarget(Vector3.zero, Vector3.forward, candidates, 2f, 55f, out _));
        }

        [Test]
        public void SomeoneRightNextToTheSwingerIsAlwaysInReach()
        {
            var candidates = new List<BatSwing.Candidate> { new(Bob, new Vector3(-0.2f, 0f, -0.1f)) };
            Assert.IsTrue(BatSwing.TryPickTarget(Vector3.zero, Vector3.forward, candidates, 2f, 55f, out _));
        }

        [Test]
        public void KnockbackGoesToTheSwingersLeft()
        {
            Vector3 left = BatSwing.KnockbackDirection(Vector3.forward);
            Assert.AreEqual(-1f, left.x, 1e-4f);
            Assert.AreEqual(0f, left.y, 1e-4f);
            Vector3 facingRight = BatSwing.KnockbackDirection(Vector3.right);
            Assert.AreEqual(1f, facingRight.z, 1e-4f, "Facing +X, left is +Z.");
        }
    }

    public class StinkCloudTests
    {
        [Test]
        public void ACloudLastsTwelveSeconds_ThenIsPruned()
        {
            var set = new StinkCloudSet(4, 12, 1.5);
            StinkCloud cloud = set.Add(Vector3.zero, 10);
            Assert.AreEqual(22, cloud.EndTime, 1e-6);
            Assert.IsEmpty(set.Prune(21.9));
            CollectionAssert.AreEqual(new[] { cloud.Id }, set.Prune(22.0));
            Assert.IsEmpty(set.Clouds);
        }

        [Test]
        public void AFifthCloudMakesTheOldestFadeOutEarly()
        {
            var set = new StinkCloudSet(4, 12, 1.5);
            var ids = new List<int>();
            for (int i = 0; i < 4; i++)
                ids.Add(set.Add(new Vector3(i, 0f, 0f), i).Id);

            var cut = new List<int>();
            set.Add(new Vector3(9f, 0f, 0f), 5, cut);
            CollectionAssert.AreEqual(new[] { ids[0] }, cut);
            set.TryGet(ids[0], out StinkCloud oldest);
            Assert.IsTrue(oldest.Fading);
            Assert.AreEqual(6.5, oldest.EndTime, 1e-6);

            // Still four at full strength: the next one cuts the next oldest.
            cut.Clear();
            set.Add(Vector3.zero, 5.1, cut);
            CollectionAssert.AreEqual(new[] { ids[1] }, cut);
        }

        [Test]
        public void IntensityFadesInAndOut()
        {
            Assert.AreEqual(0f, StinkCloudMath.Intensity(10, 22, 9, 1.2f, 2.5f));
            Assert.AreEqual(0.5f, StinkCloudMath.Intensity(10, 22, 10.6, 1.2f, 2.5f), 1e-4f);
            Assert.AreEqual(1f, StinkCloudMath.Intensity(10, 22, 15, 1.2f, 2.5f));
            Assert.AreEqual(0.4f, StinkCloudMath.Intensity(10, 22, 21, 1.2f, 2.5f), 1e-4f);
            Assert.AreEqual(0f, StinkCloudMath.Intensity(10, 22, 22, 1.2f, 2.5f));
        }

        [Test]
        public void AirIsThickestAtTheCentre_AndClearOutsideOrAbove()
        {
            Vector3 cloud = new(5f, 0f, 5f);
            float centre = StinkCloudMath.Density(new Vector3(5f, 1f, 5f), cloud, 2.5f, 3f);
            float edge = StinkCloudMath.Density(new Vector3(7f, 1f, 5f), cloud, 2.5f, 3f);
            Assert.Greater(centre, 0.9f);
            Assert.Less(edge, centre);
            Assert.AreEqual(0f, StinkCloudMath.Density(new Vector3(8f, 1f, 5f), cloud, 2.5f, 3f));
            Assert.AreEqual(0f, StinkCloudMath.Density(new Vector3(5f, 4f, 5f), cloud, 2.5f, 3f));
        }
    }

    public class SplatDripTests
    {
        [Test]
        public void PoopDripsSlowerThanTomato_AndKeepsItsKind()
        {
            var model = new SplatModel(10f, 0.2f, 24);
            model.Add(0);
            model.Add(1, 13f);
            model.Tick(5f);
            Assert.AreEqual(0.5f, model.Splats[0].Amount, 1e-4f);
            Assert.AreEqual(1f - 5f / 13f, model.Splats[1].Amount, 1e-4f);
            Assert.AreEqual(1, model.Splats[1].Kind);
            model.Wipe();
            Assert.AreEqual(0.3f, model.Splats[0].Amount, 1e-4f, "A wipe press takes the same chunk off every kind.");
        }
    }
}
