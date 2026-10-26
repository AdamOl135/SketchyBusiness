using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>Items trickle in after the first guess: one per interval, a cap, and they vanish when nobody takes them.</summary>
    public class PickupTrickleTests
    {
        private static PickupTrickle Make(int slots = 6, double interval = 2d, double lifetime = 25d, int cap = 12, int burst = 1)
        {
            var weights = new List<float>();
            for (int i = 0; i < slots; i++)
                weights.Add(1f);
            return new PickupTrickle(weights, interval, lifetime, cap, new System.Random(3), burst);
        }

        [Test]
        public void NothingAppearsUntilStarted()
        {
            PickupTrickle trickle = Make();
            var vanished = new List<int>();
            for (double t = 0; t < 30; t += 1)
                Assert.AreEqual(-1, trickle.Step(t, vanished));
            Assert.AreEqual(0, trickle.OnMapCount);
        }

        [Test]
        public void TheFirstItemComesAtOnceThenOneEveryInterval()
        {
            PickupTrickle trickle = Make();
            var vanished = new List<int>();
            trickle.Start(10d);
            Assert.GreaterOrEqual(trickle.Step(10d, vanished), 0, "At the start.");
            Assert.AreEqual(-1, trickle.Step(11d, vanished), "Not yet.");
            Assert.GreaterOrEqual(trickle.Step(12d, vanished), 0);
            Assert.AreEqual(2, trickle.OnMapCount);
        }

        [Test]
        public void TheFirstGuessDropsTheWholeBurstOnConsecutiveSteps()
        {
            PickupTrickle trickle = Make(slots: 25, burst: 6);
            var vanished = new List<int>();
            trickle.Start(10d);

            // One item per step, all at the same moment: no waiting for the interval inside the burst.
            for (int i = 0; i < 6; i++)
                Assert.GreaterOrEqual(trickle.Step(10d, vanished), 0, $"Burst item {i + 1}.");
            Assert.AreEqual(6, trickle.OnMapCount);
        }

        [Test]
        public void AfterTheBurstItemsComeOnePerInterval()
        {
            PickupTrickle trickle = Make(slots: 25, burst: 6);
            var vanished = new List<int>();
            trickle.Start(10d);
            for (int i = 0; i < 6; i++)
                trickle.Step(10d, vanished);

            Assert.AreEqual(-1, trickle.Step(10.5d, vanished), "The interval starts after the burst.");
            Assert.AreEqual(-1, trickle.Step(11.9d, vanished));
            Assert.GreaterOrEqual(trickle.Step(12d, vanished), 0);
            Assert.AreEqual(7, trickle.OnMapCount);
        }

        [Test]
        public void TheBurstRunsAgainInTheNextTurn()
        {
            PickupTrickle trickle = Make(slots: 25, burst: 4);
            var vanished = new List<int>();
            trickle.Start(0d);
            for (int i = 0; i < 4; i++)
                trickle.Step(0d, vanished);
            trickle.Stop();
            Assert.AreEqual(0, trickle.OnMapCount);

            trickle.Start(100d);
            for (int i = 0; i < 4; i++)
                Assert.GreaterOrEqual(trickle.Step(100d, vanished), 0);
            Assert.AreEqual(4, trickle.OnMapCount);
        }

        [Test]
        public void TheBurstNeverPutsMoreOnTheMapThanTheCap()
        {
            PickupTrickle trickle = Make(slots: 25, cap: 3, burst: 6);
            var vanished = new List<int>();
            trickle.Start(0d);
            for (int i = 0; i < 6; i++)
                trickle.Step(0d, vanished);
            Assert.LessOrEqual(trickle.OnMapCount, 3);
        }

        [Test]
        public void ItemsNobodyTakesVanishAfterTheLifetime()
        {
            PickupTrickle trickle = Make(slots: 3, interval: 100d, lifetime: 25d);
            var vanished = new List<int>();
            trickle.Start(0d);
            int slot = trickle.Step(0d, vanished);
            Assert.AreEqual(25d, trickle.ExpiresAt(slot), 1e-6);

            trickle.Step(24.9d, vanished);
            Assert.IsEmpty(vanished);
            trickle.Step(25d, vanished);
            CollectionAssert.AreEqual(new[] { slot }, vanished);
            Assert.IsFalse(trickle.IsOnMap(slot));
        }

        [Test]
        public void AtTheCapTheOldestMakesRoom()
        {
            PickupTrickle trickle = Make(slots: 6, interval: 1d, lifetime: 1000d, cap: 3);
            var vanished = new List<int>();
            trickle.Start(0d);
            int first = trickle.Step(0d, vanished);
            trickle.Step(1d, vanished);
            trickle.Step(2d, vanished);
            Assert.AreEqual(3, trickle.OnMapCount);

            int next = trickle.Step(3d, vanished);
            Assert.GreaterOrEqual(next, 0);
            CollectionAssert.AreEqual(new[] { first }, vanished, "The oldest went.");
            Assert.AreEqual(3, trickle.OnMapCount, "Never over the cap.");
        }

        [Test]
        public void ATakenItemFreesItsSlotWithoutRefillingAtOnce()
        {
            PickupTrickle trickle = Make(slots: 2, interval: 5d);
            var vanished = new List<int>();
            trickle.Start(0d);
            int slot = trickle.Step(0d, vanished);
            trickle.Free(slot);
            Assert.AreEqual(-1, trickle.Step(1d, vanished), "The next one is on the clock, not instant.");
            Assert.GreaterOrEqual(trickle.Step(5d, vanished), 0);
        }

        [Test]
        public void ADroppedBatStaysAndABlockedSlotIsSkipped()
        {
            PickupTrickle trickle = Make(slots: 2, interval: 1d, lifetime: 5d);
            var vanished = new List<int>();
            trickle.Start(0d);
            trickle.PlaceLasting(0);
            trickle.SetBlocked(1, true);
            Assert.AreEqual(-1, trickle.Step(1d, vanished), "Slot 0 is taken, slot 1 is blocked.");
            trickle.Step(1000d, vanished);
            Assert.IsTrue(trickle.IsOnMap(0), "A put-down item never times out.");
            Assert.AreEqual(0d, trickle.ExpiresAt(0));
        }

        [Test]
        public void WeightsDecideHowOftenASlotComesUp()
        {
            var weights = new List<float> { 9f, 1f };
            var trickle = new PickupTrickle(weights, 1d, 0.5d, 12, new System.Random(1));
            var vanished = new List<int>();
            trickle.Start(0d);
            int heavy = 0, light = 0;
            for (int i = 0; i < 400; i++)
            {
                int slot = trickle.Step(i, vanished); // Items vanish after half a second: both slots are free each time.
                if (slot == 0)
                    heavy++;
                else if (slot == 1)
                    light++;
            }
            Assert.Greater(heavy, light * 4);
            Assert.Greater(light, 10);
        }

        [Test]
        public void StoppingClearsTheMap()
        {
            PickupTrickle trickle = Make();
            var vanished = new List<int>();
            trickle.Start(0d);
            trickle.Step(0d, vanished);
            trickle.Stop();
            Assert.AreEqual(0, trickle.OnMapCount);
            Assert.IsFalse(trickle.Active);
            Assert.AreEqual(-1, trickle.Step(5d, vanished));
        }
    }
}
