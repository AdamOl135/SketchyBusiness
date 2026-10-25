using NUnit.Framework;
using Scrubble.World;

namespace Scrubble.Tests
{
    /// <summary>The music's loudness: the track's own level, the player's Music slider and the fade-in.</summary>
    public class MusicTests
    {
        [Test]
        public void TheLevelIsTheTrackLevelTimesTheMusicSlider()
        {
            Assert.AreEqual(0.6f * 0.8f, MusicPlayer.Level(0.6f, 0.8f, 10f, 2f), 1e-5f);
        }

        [Test]
        public void SlidingMusicToZeroSilencesIt()
        {
            Assert.AreEqual(0f, MusicPlayer.Level(0.6f, 0f, 10f, 2f), 1e-5f);
        }

        [Test]
        public void ItFadesInOverTheFadeTimeAndThenStaysPut()
        {
            Assert.AreEqual(0f, MusicPlayer.Level(1f, 1f, 0f, 2f), 1e-5f);
            Assert.AreEqual(0.5f, MusicPlayer.Level(1f, 1f, 1f, 2f), 1e-5f);
            Assert.AreEqual(1f, MusicPlayer.Level(1f, 1f, 2f, 2f), 1e-5f);
            Assert.AreEqual(1f, MusicPlayer.Level(1f, 1f, 99f, 2f), 1e-5f);
        }

        [Test]
        public void NoFadeTimeMeansFullVolumeAtOnce()
        {
            Assert.AreEqual(0.4f, MusicPlayer.Level(0.4f, 1f, 0f, 0f), 1e-5f);
        }

        [Test]
        public void OutOfRangeValuesAreClamped()
        {
            Assert.AreEqual(1f, MusicPlayer.Level(5f, 5f, 10f, 2f), 1e-5f);
            Assert.AreEqual(0f, MusicPlayer.Level(-1f, 1f, 10f, 2f), 1e-5f);
        }
    }
}
