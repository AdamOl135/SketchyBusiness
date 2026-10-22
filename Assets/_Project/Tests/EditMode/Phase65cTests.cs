using NUnit.Framework;
using Scrubble.Game;

namespace Scrubble.Tests
{
    /// <summary>The map setting: choice clamping, cycling through the catalog and resolving Random.</summary>
    public sealed class Phase65cTests
    {
        [Test]
        public void Clamp_WithOneMap_AlwaysPicksTheFirst()
        {
            Assert.AreEqual(0, MapChoice.Clamp(MapChoice.Random, 1));
            Assert.AreEqual(0, MapChoice.Clamp(5, 1));
            Assert.AreEqual(0, MapChoice.Clamp(-7, 1));
        }

        [Test]
        public void Clamp_WithSeveralMaps_KeepsValidChoicesAndRandom()
        {
            Assert.AreEqual(2, MapChoice.Clamp(2, 3));
            Assert.AreEqual(MapChoice.Random, MapChoice.Clamp(MapChoice.Random, 3));
            Assert.AreEqual(0, MapChoice.Clamp(3, 3), "Out of range falls back to the first map.");
            Assert.AreEqual(0, MapChoice.Clamp(-5, 3));
        }

        [Test]
        public void Next_CyclesEachMapThenRandom_OnlyWithSeveralMaps()
        {
            Assert.AreEqual(0, MapChoice.Next(0, 1), "One map: nothing to cycle.");
            Assert.AreEqual(1, MapChoice.Next(0, 3));
            Assert.AreEqual(2, MapChoice.Next(1, 3));
            Assert.AreEqual(MapChoice.Random, MapChoice.Next(2, 3));
            Assert.AreEqual(0, MapChoice.Next(MapChoice.Random, 3));
        }

        [Test]
        public void Resolve_Random_StaysInRangeAndUsesEveryMap()
        {
            var random = new System.Random(11);
            var seen = new bool[4];
            for (int i = 0; i < 200; i++)
            {
                int map = MapChoice.Resolve(MapChoice.Random, 4, random);
                Assert.That(map, Is.InRange(0, 3));
                seen[map] = true;
            }
            CollectionAssert.AreEqual(new[] { true, true, true, true }, seen);
            Assert.AreEqual(2, MapChoice.Resolve(2, 4, random), "A specific choice is kept.");
            Assert.AreEqual(0, MapChoice.Resolve(MapChoice.Random, 1, random), "A single map is always map 0.");
        }

        [Test]
        public void Settings_OldSavesWithoutAMap_LoadAsTheFirstMap()
        {
            MatchSettings settings = default;
            Assert.AreEqual(0, settings.Map);
        }
    }
}
