using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>One inventory slot, and pickups only for players who have guessed the word.</summary>
    public class SingleSlotTests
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
            // Pickups give 2 tomatoes, carry limits 4 tomatoes, 2 poop, 2 bombs, 2 needles, 1 serum.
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

        [Test]
        public void PickupsAreForPlayersWhoHaveGuessed()
        {
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUp(Ann, PickupKind.Tomato), "Ann is still guessing.");
            Assert.AreEqual(SabotageDenial.IsDrawer, referee.TryPickUp(Host, PickupKind.Tomato));

            machine.SubmitGuess(Ann, "rocket");
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Tomato));
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUp(Bob, PickupKind.Tomato), "Bob has not guessed yet.");
        }

        [Test]
        public void TheBatNeedsAGuessToo()
        {
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUpBat(Ann));
            machine.SubmitGuess(Ann, "rocket");
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUpBat(Ann));
        }

        [Test]
        public void OneKindAtATime_ButTheSameKindStacks()
        {
            machine.SubmitGuess(Ann, "rocket");
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue, "Empty hands at first.");

            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Tomato));
            Assert.AreEqual(PickupKind.Tomato, referee.AmmoOf(Ann).HeldKind);
            Assert.AreEqual(2, referee.AmmoOf(Ann).TotalTomatoes);

            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Poop), "A different kind does not fit.");
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Needle));
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUpBat(Ann));

            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Tomato), "More tomatoes stack up to the limit.");
            Assert.AreEqual(4, referee.AmmoOf(Ann).TotalTomatoes);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Tomato), "Limit reached.");
        }

        [Test]
        public void HoldingTheBatBlocksEverythingElse()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryPickUpBat(Ann);
            Assert.AreEqual(PickupKind.Bat, referee.AmmoOf(Ann).HeldKind);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Tomato));
        }

        [Test]
        public void PuttingItAwayFreesTheSlot()
        {
            machine.SubmitGuess(Ann, "rocket");
            Assert.IsFalse(referee.TryDropHeld(Ann), "Nothing to put away.");

            referee.TryPickUp(Ann, PickupKind.Poop);
            Assert.IsTrue(referee.TryDropHeld(Ann));
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Needle));
        }

        [Test]
        public void PuttingTheBatAwayLetsGoOfIt()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryPickUpBat(Ann);
            Assert.IsTrue(referee.TryDropHeld(Ann));
            Assert.IsFalse(referee.AmmoOf(Ann).HasBat);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Tomato));
        }

        [Test]
        public void ANeedleInHandBlocksTheSerum()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryPickUp(Ann, PickupKind.Needle);
            Assert.AreEqual(PickupKind.Needle, referee.AmmoOf(Ann).HeldKind);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Serum));
        }
    }
}
