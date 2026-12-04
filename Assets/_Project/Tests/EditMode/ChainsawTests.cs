using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.EditorTools;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.UI;
using Scrubble.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scrubble.Tests
{
    /// <summary>The chainsaw: one holder at a time with three chops of fuel, a chop shrinks a guesser for a while, and it is gone with the turn.</summary>
    public class ChainsawTests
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
            // Three chops of fuel, 1.2 s between chops, 8 s small and 5 s immune after growing back.
            referee = new SabotageReferee(machine, new SabotageRules(0, 0, 3d, 4d, 4, 1f, 2f, poopPerTurn: 0, chainsawCharges: 3, chainsawCooldownSeconds: 1.2d, shrinkSeconds: 8d,
                shrinkImmunitySeconds: 5d), 7);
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

        private int Chop(PlayerId chopper = default)
        {
            now += 2;
            Assert.AreEqual(SabotageDenial.None, referee.TryChop(chopper.IsValid ? chopper : Ann, now, out int id));
            return id;
        }

        [Test]
        public void ItTakesTheSlotAndOnlyOneCanBeCarried()
        {
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Chainsaw));
            Assert.AreEqual(PickupKind.Chainsaw, referee.AmmoOf(Ann).HeldKind);
            Assert.AreEqual(3, referee.AmmoOf(Ann).Chainsaw);
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Chainsaw), "One chainsaw at a time.");
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Ann, PickupKind.Tomato), "A single slot.");
        }

        [Test]
        public void ChoppingNeedsAChainsawAndOnlySaboteursChop()
        {
            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryChop(Ann, now + 5, out _));
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryChop(Bob, now + 5, out _));
            Assert.AreEqual(SabotageDenial.NoAmmo, referee.TryThrow(Ann, SabotageKind.Chainsaw, now + 5, out _), "It is not thrown.");
        }

        [Test]
        public void ChopsComeOneCooldownApart()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            now += 2;
            Assert.AreEqual(SabotageDenial.None, referee.TryChop(Ann, now, out _));
            Assert.AreEqual(SabotageDenial.Cooldown, referee.TryChop(Ann, now + 1.0d, out _));
            Assert.AreEqual(SabotageDenial.None, referee.TryChop(Ann, now + 1.3d, out _));
        }

        [Test]
        public void AChopShrinksAGuesserForTheRuleTimeAndUsesOneCharge()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            int id = Chop();
            Assert.IsTrue(referee.ResolveChop(id, Bob, now, out bool outOfFuel, out double until));
            Assert.IsFalse(outOfFuel);
            Assert.AreEqual(now + 8d, until, 1e-6);
            Assert.AreEqual(now + 5d, referee.LegsCutUntil(Bob), 1e-6);
            Assert.IsTrue(referee.IsLegsCut(Bob, now + 4.9d));
            Assert.IsFalse(referee.IsLegsCut(Bob, now + 5.1d));
            Assert.IsFalse(referee.IsLegsCut(Cy, now), "Only the player it hit.");
            Assert.IsTrue(referee.IsShrunk(Bob, now + 7.9d));
            Assert.IsFalse(referee.IsShrunk(Bob, now + 8.1d));
            Assert.IsFalse(referee.IsShrunk(Cy, now), "Only the player it hit.");
            Assert.AreEqual(2, referee.AmmoOf(Ann).Chainsaw);
        }

        [Test]
        public void LegsRegrowAfterFiveSecondsWhileShrinkContinues()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.IsTrue(referee.ResolveChop(Chop(), Bob, now, out _, out _));

            var changed = new List<PlayerId>();
            referee.ShrinkChanged += changed.Add;
            now += 5d;
            referee.HealShrink(now);

            Assert.IsFalse(referee.IsLegsCut(Bob, now));
            Assert.AreEqual(0d, referee.LegsCutUntil(Bob));
            Assert.IsTrue(referee.IsShrunk(Bob, now), "Still shrunk for the remaining 3 s.");
            CollectionAssert.Contains(changed, Bob);

            changed.Clear();
            now += 3d;
            referee.HealShrink(now);
            Assert.IsFalse(referee.IsShrunk(Bob, now));
            CollectionAssert.Contains(changed, Bob);
        }

        [Test]
        public void AMissCostsNoFuel()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            int id = Chop();
            Assert.IsFalse(referee.ResolveChop(id, default, now, out _, out _));
            Assert.AreEqual(3, referee.AmmoOf(Ann).Chainsaw);
        }

        [Test]
        public void TheDrawerAndOtherSaboteursAreSafe()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.IsFalse(referee.ResolveChop(Chop(), Host, now, out _, out _), "The drawer is never a target.");
            machine.SubmitGuess(Bob, "rocket"); // Bob is a saboteur now.
            Assert.IsFalse(referee.ResolveChop(Chop(), Bob, now, out _, out _), "Saboteurs only hit players still guessing.");
            Assert.AreEqual(3, referee.AmmoOf(Ann).Chainsaw);
        }

        [Test]
        public void ASmallPlayerIsNotShrunkAgainAndIsImmuneForAWhileAfterGrowingBack()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.IsTrue(referee.ResolveChop(Chop(), Bob, now, out _, out _));

            Assert.IsFalse(referee.ResolveChop(Chop(), Bob, now, out _, out _), "Still small.");
            now += 8d;
            referee.HealShrink(now);
            Assert.IsFalse(referee.IsShrunk(Bob, now));
            Assert.IsFalse(referee.ResolveChop(Chop(), Bob, now, out _, out _), "Immune for 5 s after growing back.");

            now += 6d;
            Assert.IsTrue(referee.ResolveChop(Chop(), Bob, now, out _, out _), "Immunity is over.");
            Assert.AreEqual(1, referee.AmmoOf(Ann).Chainsaw);
        }

        [Test]
        public void TheThirdHitUsesUpTheFuelAndTheChainsawIsGone()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.IsTrue(referee.ResolveChop(Chop(), Bob, now, out bool first, out _));
            Assert.IsTrue(referee.ResolveChop(Chop(), Cy, now, out bool second, out _));
            Assert.IsFalse(first || second);

            now += 15d;
            referee.HealShrink(now);
            Assert.IsTrue(referee.ResolveChop(Chop(), Bob, now, out bool third, out _));
            Assert.IsTrue(third, "That hit used the last charge.");
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Chainsaw), "A new one can be picked up again.");
        }

        [Test]
        public void ShrinkingAndTheChainsawEndWithTheTurn()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.IsTrue(referee.ResolveChop(Chop(), Bob, now, out _, out _));
            Assert.IsTrue(referee.IsShrunk(Bob, now));

            var changed = new List<PlayerId>();
            referee.ShrinkChanged += changed.Add;
            machine.SubmitGuess(Bob, "rocket");
            machine.SubmitGuess(Cy, "rocket"); // Everyone has guessed: the turn ends.

            Assert.AreNotEqual(MatchPhase.Drawing, machine.Phase);
            Assert.IsFalse(referee.IsShrunk(Bob, now));
            Assert.IsFalse(referee.IsLegsCut(Bob, now));
            CollectionAssert.Contains(changed, Bob);
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue, "The chainsaw is used up with the turn.");
        }

        [Test]
        public void PuttingItAwayDiscardsIt()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            Assert.IsTrue(referee.TryDropHeld(Ann));
            Assert.IsFalse(referee.AmmoOf(Ann).HeldKind.HasValue);
        }

        [Test]
        public void ALeavingPlayerLetsGoOfItsEffects()
        {
            referee.TryPickUp(Ann, PickupKind.Chainsaw);
            referee.ResolveChop(Chop(), Bob, now, out _, out _);
            var changed = new List<PlayerId>();
            referee.ShrinkChanged += changed.Add;
            referee.RemovePlayer(Bob);
            Assert.IsFalse(referee.IsShrunk(Bob, now));
            Assert.IsFalse(referee.IsLegsCut(Bob, now));
            CollectionAssert.Contains(changed, Bob);
        }

        // ---------- Config, messages, selection ----------

        [Test]
        public void TheChainsawHasItsOwnPickupSlotBeforeTheCoinsAndTheBat()
        {
            var config = ScriptableObject.CreateInstance<SabotageConfig>();
            try
            {
                Assert.AreEqual(config.FirstChainsawSlot + config.ChainsawPickups, config.FirstCoinSlot);
                Assert.Less(config.FirstPotionSlot, config.FirstChainsawSlot);
                Assert.Greater(config.BatSlot, config.FirstCoinSlot);
                Assert.Greater(config.SlotWeight(config.FirstChainsawSlot), 0f);
                Assert.AreEqual(1, config.ChainsawPickups);
                Assert.Less(config.ShrinkScale, 1f);
                Assert.AreEqual(5f, config.LegsCutSeconds, 1e-4f);
                Assert.Greater(config.LegsCutBodyDrop, 0f);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void TheChainsawPropMapsToTheChainsawPickup()
        {
            Assert.AreEqual(PickupKind.Chainsaw, PickupVariants.KindOf(PickupVariants.Chainsaw));
            var net = NetSabotageAmmo.From(new SabotageAmmo(0, 0, 0, 0d, chainsaw: 2));
            Assert.AreEqual(2, net.Chainsaw);
            Assert.AreEqual(2, net.ToAmmo().Chainsaw);
            Assert.AreEqual(PickupKind.Chainsaw, net.ToAmmo().HeldKind);
        }

        [Test]
        public void TheItemBarAndAimKnowTheChainsaw()
        {
            Assert.AreEqual(SabotageItem.Chainsaw, ItemSelection.ItemOf(PickupKind.Chainsaw));
            Assert.AreEqual(SabotageKind.Chainsaw, ItemSelection.KindOf(SabotageItem.Chainsaw));
            Assert.AreEqual(2, ItemSelection.CountOf(new SabotageAmmo(0, 0, 0, 0d, chainsaw: 2), SabotageItem.Chainsaw));
            Assert.AreEqual(ItemSelection.ItemCount, System.Enum.GetValues(typeof(SabotageItem)).Length);
        }

        [Test]
        public void TheChainsawTextsExistInEnglishAndGerman()
        {
            foreach (string code in new[] { "en", "de" })
            {
                Dictionary<string, string> table = ScrubbleLocalizationSetup.ReadTable(code);
                foreach (string key in new[] { "ItemChainsaw", "PickUpPromptChainsaw", "PickUpPromptGamepadChainsaw", "ChainsawHint", "ChainsawHintGamepad", "BlockedNoChainsaw", "LegsCutBanner" })
                    Assert.IsTrue(table.ContainsKey(key) && table[key].Length > 0, $"{code}: {key}");
            }
        }

        [Test]
        public void TheGameSceneHasTheChainsawVisualsAndPropWired()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Game.unity", OpenSceneMode.Additive);
            try
            {
                int visuals = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        if (behaviour is not (ChainsawVisuals or ShrinkVisuals or PickupVisuals or LegsCutHud))
                            continue;
                        visuals++;
                        var serialized = new SerializedObject(behaviour);
                        for (SerializedProperty property = serialized.GetIterator(); property.NextVisible(true);)
                        {
                            if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                                Assert.IsNotNull(property.objectReferenceValue, $"{behaviour.GetType().Name}.{property.propertyPath}");
                        }
                        if (behaviour is PickupVisuals)
                            Assert.GreaterOrEqual(serialized.FindProperty("variantTemplates").arraySize, PickupVariants.Chainsaw + 1);
                    }
                }
                Assert.AreEqual(4, visuals, "ChainsawVisuals, ShrinkVisuals, PickupVisuals and LegsCutHud");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
