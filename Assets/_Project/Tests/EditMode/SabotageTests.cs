using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using UnityEngine;

namespace Scrubble.Tests
{
    public class SabotageLedgerTests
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
        public void ThreeTomatoesAndOneShakePerTurn_WithCooldownBetweenThrows()
        {
            double now = 0;
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(SabotageDenial.None, ledger.CanThrow(Ann, SabotageKind.Tomato, now));
                ledger.Consume(Ann, SabotageKind.Tomato, now);
                Assert.AreEqual(SabotageDenial.Cooldown, ledger.CanThrow(Ann, SabotageKind.Tomato, now + 2.9));
                now += 3;
            }
            Assert.AreEqual(SabotageDenial.NoAmmo, ledger.CanThrow(Ann, SabotageKind.Tomato, now));
            Assert.AreEqual(SabotageDenial.None, ledger.CanThrow(Ann, SabotageKind.ShakeBomb, now));
            ledger.Consume(Ann, SabotageKind.ShakeBomb, now);
            Assert.AreEqual(SabotageDenial.NoAmmo, ledger.CanThrow(Ann, SabotageKind.ShakeBomb, now + 10));
        }

        [Test]
        public void CarriedTomatoes_AreUsedAfterTurnAmmo_KeptAcrossTurns_DroppedOnNewMatch()
        {
            ledger.AddCarried(Ann);
            ledger.AddCarried(Ann);
            for (int i = 0; i < 4; i++)
                ledger.Consume(Ann, SabotageKind.Tomato, i * 3);

            SabotageAmmo ammo = ledger.AmmoOf(Ann);
            Assert.AreEqual(0, ammo.Tomatoes);
            Assert.AreEqual(1, ammo.Carried);

            ledger.BeginTurn();
            Assert.AreEqual(3, ledger.AmmoOf(Ann).Tomatoes);
            Assert.AreEqual(1, ledger.AmmoOf(Ann).Carried);

            ledger.ResetMatch();
            Assert.AreEqual(0, ledger.AmmoOf(Ann).Carried);
        }

        [Test]
        public void CarryLimit_IsRespected()
        {
            for (int i = 0; i < 5; i++)
                ledger.AddCarried(Ann);
            Assert.AreEqual(3, ledger.AmmoOf(Ann).Carried);
            Assert.IsFalse(ledger.CanCarryMore(Ann));
        }

        [Test]
        public void ShakeImmunity_LastsForTheShakePlusFourSeconds()
        {
            ledger.RegisterShake(Ann, 10, 1.5);
            Assert.IsTrue(ledger.IsShakeImmune(Ann, 11));
            Assert.IsTrue(ledger.IsShakeImmune(Ann, 15.4));
            Assert.IsFalse(ledger.IsShakeImmune(Ann, 15.5));
        }
    }

    public class SabotageRefereeTests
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
            referee = new SabotageReferee(machine, SabotageRules.Default, 7);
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
        }

        [Test]
        public void OnlySaboteursMayThrow()
        {
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryThrow(Ann, SabotageKind.Tomato, now, out _));
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryThrow(Host, SabotageKind.Tomato, now, out _), "Never the drawer.");

            machine.SubmitGuess(Ann, "rocket");
            Assert.AreEqual(SabotageDenial.None, referee.TryThrow(Ann, SabotageKind.Tomato, now, out int id));
            Assert.Greater(id, 0);
        }

        [Test]
        public void SabotageOff_DeniesEverything()
        {
            machine.SubmitGuess(Ann, "rocket");
            MatchSettings settings = machine.Settings;
            settings.Sabotage = SabotageMode.Off;
            machine.ReturnToLobby(LobbyReturnReason.HostRequested);
            machine.TrySetSettings(settings);

            Assert.AreEqual(SabotageDenial.Disabled, referee.TryThrow(Ann, SabotageKind.Tomato, now, out _));
            Assert.AreEqual(SabotageDenial.Disabled, referee.TryPickUp(Bob));
        }

        [Test]
        public void HitsOnlyApplyToPlayersStillGuessing_AndAreLogged()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Cat, "rocket");

            referee.TryThrow(Ann, SabotageKind.Tomato, now, out int atBob);
            Assert.IsTrue(referee.ResolveHit(atBob, Bob, now, out _), "Bob is still guessing.");

            now += 3;
            referee.TryThrow(Ann, SabotageKind.Tomato, now, out int atCat);
            Assert.IsFalse(referee.ResolveHit(atCat, Cat, now, out _), "Cat already guessed.");

            now += 3;
            referee.TryThrow(Ann, SabotageKind.Tomato, now, out int atDrawer);
            Assert.IsFalse(referee.ResolveHit(atDrawer, Host, now, out _), "Never the drawer.");

            Assert.IsTrue(referee.Log.TryGet(atBob, out SabotageLogEntry entry));
            Assert.AreEqual(Ann, entry.Thrower);
            Assert.AreEqual(Bob, entry.Target);
            Assert.IsTrue(entry.Applied);
            CollectionAssert.AreEqual(new[] { Ann }, referee.Log.AttackersOf(Bob));
        }

        [Test]
        public void ShakeBomb_LastsOneToTwoSeconds_ThenTargetIsBrieflyImmune()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Cat, "rocket");

            referee.TryThrow(Ann, SabotageKind.ShakeBomb, now, out int first);
            Assert.IsTrue(referee.ResolveHit(first, Bob, now, out float seconds));
            Assert.That(seconds, Is.InRange(1f, 2f));

            referee.TryThrow(Cat, SabotageKind.ShakeBomb, now + 0.5, out int second);
            Assert.IsFalse(referee.ResolveHit(second, Bob, now + 0.5, out _), "Still shaking / immune.");
        }

        [Test]
        public void HitAfterTheTurnEnds_DoesNothing()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryThrow(Ann, SabotageKind.Tomato, now, out int id);
            now += 100;
            machine.Tick(); // Time's up.
            Assert.AreEqual(MatchPhase.TurnResults, machine.Phase);
            Assert.IsFalse(referee.ResolveHit(id, Bob, now, out _));
        }

        [Test]
        public void Pickups_NotInTheLobby()
        {
            machine.ReturnToLobby(LobbyReturnReason.HostRequested);
            Assert.IsFalse(referee.PickupsActive);
            Assert.AreEqual(SabotageDenial.Disabled, referee.TryPickUp(Bob));
        }

        [Test]
        public void Pickups_NotForTheDrawer_UpToTheCarryLimit()
        {
            Assert.AreEqual(SabotageDenial.IsDrawer, referee.TryPickUp(Host));
            Assert.AreEqual(SabotageDenial.NotSaboteur, referee.TryPickUp(Bob), "Pickups are for players who have guessed.");
            machine.SubmitGuess(Bob, "rocket");
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Bob));
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Bob));
        }

        [Test]
        public void NewTurn_RefillsAmmo()
        {
            machine.SubmitGuess(Ann, "rocket");
            for (int i = 0; i < 3; i++)
                referee.TryThrow(Ann, SabotageKind.Tomato, now + i * 3, out _);
            Assert.AreEqual(0, referee.Ledger.AmmoOf(Ann).Tomatoes);

            machine.SubmitGuess(Bob, "rocket");
            machine.SubmitGuess(Cat, "rocket"); // Everyone guessed: turn over.
            now += 10;
            machine.Tick(); // Results → next drawer chooses.
            machine.TryChooseWord(machine.Drawer, 0);
            Assert.AreEqual(MatchPhase.Drawing, machine.Phase);
            Assert.AreEqual(3, referee.Ledger.AmmoOf(Ann).Tomatoes);
        }

        [Test]
        public void DroppedBat_PreservesRemainingHits_UntilItBreaks()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Cat, "rocket");
            referee.TryDropHeld(Ann);
            referee.TryDropHeld(Cat);

            Assert.AreEqual(SabotageDenial.None, referee.TryPickUpBat(Ann));
            int startingHits = referee.BatHitsLeft;
            Assert.Greater(startingHits, 1);

            Assert.AreEqual(SabotageDenial.None, referee.TrySwing(Ann, now, out int swingId));
            Assert.IsTrue(referee.ResolveBatHit(swingId, Bob, now, out bool broke));
            Assert.IsFalse(broke);
            Assert.AreEqual(startingHits - 1, referee.BatHitsLeft);

            Assert.IsTrue(referee.TryDropBat(Ann));
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUpBat(Cat));
            Assert.AreEqual(startingHits - 1, referee.BatHitsLeft, "Dropping and re-picking the bat must not refill durability.");

            // Break the bat on the remaining hits, then verify the next respawned bat starts fresh.
            for (int i = 0; i < startingHits - 1; i++)
            {
                now += 10;
                Assert.AreEqual(SabotageDenial.None, referee.TrySwing(Cat, now, out int id));
                Assert.IsTrue(referee.ResolveBatHit(id, Bob, now, out broke));
            }
            Assert.IsTrue(broke);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUpBat(Ann));
            Assert.AreEqual(startingHits, referee.BatHitsLeft, "A fresh bat after breaking starts at full durability.");
        }

        [Test]
        public void EndOfTurn_ClearsActiveSerum()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryDropHeld(Ann);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Serum));
            Assert.AreEqual(SabotageDenial.None, referee.TryUseSerum(Ann));
            Assert.IsTrue(referee.Ledger.IsSerumActive(Ann));

            now += 100;
            machine.Tick(); // Turn ends.
            Assert.IsFalse(referee.Ledger.IsSerumActive(Ann), "Active serum must not leak into the next turn.");
        }

        [Test]
        public void RemovePlayer_FiresAmmoChanged_ForSerumAndChainsaw()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Cat, "rocket");
            referee.TryDropHeld(Ann);
            referee.TryDropHeld(Cat);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Serum));
            Assert.AreEqual(SabotageDenial.None, referee.TryUseSerum(Ann));
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Cat, PickupKind.Chainsaw));

            var notified = new List<PlayerId>();
            referee.AmmoChanged += notified.Add;

            referee.RemovePlayer(Ann);
            referee.RemovePlayer(Cat);

            CollectionAssert.Contains(notified, Ann);
            CollectionAssert.Contains(notified, Cat);
            Assert.IsFalse(referee.Ledger.AnyHasChainsaw());
        }

        [Test]
        public void ReleaseIfCarried_DropsGuesserMidCarry()
        {
            machine.SubmitGuess(Ann, "rocket");
            referee.TryDropHeld(Ann);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Serum));
            Assert.AreEqual(SabotageDenial.None, referee.TryUseSerum(Ann));
            Assert.AreEqual(SabotageDenial.None, referee.TryGrab(Ann, Bob));
            Assert.IsTrue(referee.IsCarrying(Ann));
            Assert.IsTrue(referee.IsCarried(Bob));

            Assert.IsTrue(referee.ReleaseIfCarried(Bob));
            Assert.IsFalse(referee.IsCarrying(Ann));
            Assert.IsFalse(referee.IsCarried(Bob));
        }

        [Test]
        public void SingleChainsaw_RefusesSecondHolder()
        {
            machine.SubmitGuess(Ann, "rocket");
            machine.SubmitGuess(Cat, "rocket");
            referee.TryDropHeld(Ann);
            referee.TryDropHeld(Cat);
            Assert.AreEqual(SabotageDenial.None, referee.TryPickUp(Ann, PickupKind.Chainsaw));
            Assert.AreEqual(SabotageDenial.HandsFull, referee.TryPickUp(Cat, PickupKind.Chainsaw));
        }

        [Test]
        public void BatSwing_RejectsTargetAboveVerticalReach()
        {
            var candidates = new[] { new BatSwing.Candidate(Bob, new Vector3(0f, 3.5f, 1f)) };
            Assert.IsFalse(BatSwing.TryPickTarget(Vector3.zero, Vector3.forward, candidates, 2.5f, 60f, out _));

            var level = new[] { new BatSwing.Candidate(Bob, new Vector3(0f, 0.5f, 1f)) };
            Assert.IsTrue(BatSwing.TryPickTarget(Vector3.zero, Vector3.forward, level, 2.5f, 60f, out PlayerId hit));
            Assert.AreEqual(Bob, hit);
        }
    }

    public class SplatModelTests
    {
        [Test]
        public void SplatsDripAwayInTenSeconds()
        {
            var model = new SplatModel(10f, 0.2f, 15);
            model.Add();
            model.Tick(5f);
            Assert.AreEqual(0.5f, model.Splats[0].Amount, 1e-4f);
            model.Tick(5.01f);
            Assert.IsTrue(model.IsEmpty);
        }

        [Test]
        public void EachWipePress_RemovesAChunkFromEverySplat()
        {
            var model = new SplatModel(10f, 0.2f, 15);
            model.Add();
            model.Add();
            for (int i = 0; i < 4; i++)
                model.Wipe();
            Assert.AreEqual(2, model.Splats.Count);
            Assert.AreEqual(0.4f, model.Coverage, 1e-4f);
            model.Wipe();
            Assert.IsTrue(model.IsEmpty, "Five presses clear fresh splats.");
        }

        [Test]
        public void MoreHitsCoverMore_UpToTheCap()
        {
            var model = new SplatModel(10f, 0.2f, 4);
            for (int i = 0; i < 6; i++)
                model.Add();
            Assert.AreEqual(4, model.Splats.Count);
        }
    }

    public class ThrowArcTests
    {
        [Test]
        public void SolvedArc_LandsOnTheAimPoint()
        {
            var origin = new Vector3(0f, 1f, 0f);
            var target = new Vector3(6f, 0.5f, 8f);
            Vector3 velocity = ThrowArc.Solve(origin, target, 12f, 12f, 0.3f, 1.4f, out float flight);

            Assert.AreEqual(10f / 12f, flight, 1e-4f);
            Vector3 landed = ThrowArc.Position(origin, velocity, 12f, flight);
            Assert.Less(Vector3.Distance(landed, target), 1e-3f);
        }

        [Test]
        public void FlightTime_IsClamped()
        {
            ThrowArc.Solve(Vector3.zero, new Vector3(0f, 0f, 100f), 12f, 12f, 0.3f, 1.4f, out float far);
            ThrowArc.Solve(Vector3.zero, new Vector3(0f, 0f, 0.5f), 12f, 12f, 0.3f, 1.4f, out float near);
            Assert.AreEqual(1.4f, far, 1e-4f);
            Assert.AreEqual(0.3f, near, 1e-4f);
        }
    }

    public class PickupSpawnerTests
    {
        private readonly List<GameObject> created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in created)
                Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Box(Vector3 position, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = position;
            box.transform.localScale = size;
            created.Add(box);
            return box;
        }

        [Test]
        public void Spots_NeverOverlapBenches_StayInsideTheTheater_AndKeepTheirSpacing()
        {
            Box(new Vector3(0f, -0.1f, 0f), new Vector3(20f, 0.2f, 20f)); // Floor.
            GameObject bench = Box(new Vector3(-3f, 0.225f, 0f), new Vector3(6f, 0.45f, 0.7f));

            var surface = new GameObject("Surface").AddComponent<PickupSpawnSurface>();
            created.Add(surface.gameObject); // 4x4 default, centred on the bench.
            surface.transform.position = new Vector3(-3f, 0f, 0f);

            var boundsObject = new GameObject("Bounds");
            created.Add(boundsObject);
            TheaterBounds bounds = boundsObject.AddComponent<TheaterBounds>();

            var spawner = new GameObject("Spawner").AddComponent<PickupSpawner>();
            created.Add(spawner.gameObject);
            spawner.Configure(new[] { surface }, bounds, ~0);
            Physics.SyncTransforms();

            var random = new System.Random(3);
            var placed = new List<Vector3>();
            Bounds benchBounds = bench.GetComponent<Collider>().bounds;
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(spawner.TryPickSpot(random, placed, 1f, out Vector3 spot), $"Spot {i}");
                Assert.IsTrue(bounds.Contains(spot));
                Assert.AreEqual(0f, spot.y, 0.01f, "Rests on the floor.");
                Assert.Greater(Mathf.Abs(spot.z - benchBounds.center.z), benchBounds.extents.z + 0.29f, "Clear of the bench.");
                foreach (Vector3 other in placed)
                    Assert.GreaterOrEqual(Vector3.Distance(other, spot), 1f);
                placed.Add(spot);
            }
        }
    }
}
