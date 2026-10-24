using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.UI;
using Scrubble.World;
using UnityEngine;

namespace Scrubble.Tests
{
    public class EmoteRulesTests
    {
        private static readonly PlayerId Ann = new(2);
        private static readonly PlayerId Bob = new(3);

        [Test]
        public void OnlyTheEightKnownEmotesAreValid()
        {
            Assert.AreEqual(8, Emotes.Count);
            Assert.IsTrue(Emotes.IsValid(0));
            Assert.IsTrue(Emotes.IsValid(7));
            Assert.IsFalse(Emotes.IsValid(8));
            Assert.IsFalse(Emotes.IsValid(255));
        }

        [Test]
        public void ACooldownBlocksTheSamePlayerOnly_UntilItEnds()
        {
            var limiter = new EmoteLimiter(2d);
            Assert.IsTrue(limiter.TryUse(Ann, 10d));
            Assert.IsFalse(limiter.TryUse(Ann, 11.9d), "Still cooling down.");
            Assert.IsTrue(limiter.TryUse(Bob, 11d), "Someone else is not held back.");
            Assert.IsTrue(limiter.TryUse(Ann, 12d), "Ready again exactly after the cooldown.");
        }

        [Test]
        public void ForgettingAPlayerEndsTheirCooldown()
        {
            var limiter = new EmoteLimiter(5d);
            limiter.TryUse(Ann, 0d);
            limiter.Forget(Ann);
            Assert.IsTrue(limiter.TryUse(Ann, 1d));
        }
    }

    public class EmotePoseTests
    {
        private const float Duration = 2.2f;

        [Test]
        public void EveryEmoteStartsAndEndsAtTheRestPose()
        {
            for (int i = 0; i < Emotes.Count; i++)
            {
                foreach (float t in new[] { 0f, Duration })
                {
                    EmotePose pose = EmotePose.Evaluate((EmoteKind)i, t, Duration);
                    Assert.AreEqual(Vector3.zero, pose.BodyOffset, $"{(EmoteKind)i} offset at {t}");
                    Assert.AreEqual(Vector3.zero, pose.BodyEuler, $"{(EmoteKind)i} rotation at {t}");
                    Assert.AreEqual(Vector3.one, pose.BodyScale, $"{(EmoteKind)i} scale at {t}");
                    Assert.AreEqual(Vector3.zero, pose.LeftArmEuler, $"{(EmoteKind)i} left arm at {t}");
                    Assert.AreEqual(Vector3.zero, pose.RightArmEuler, $"{(EmoteKind)i} right arm at {t}");
                }
            }
        }

        [Test]
        public void EveryEmoteMovesSomethingInTheMiddle_WithFiniteValues()
        {
            for (int i = 0; i < Emotes.Count; i++)
            {
                EmotePose pose = EmotePose.Evaluate((EmoteKind)i, Duration * 0.5f, Duration);
                float movement = pose.BodyOffset.magnitude + pose.BodyEuler.magnitude + (pose.BodyScale - Vector3.one).magnitude +
                                 pose.LeftArmEuler.magnitude + pose.RightArmEuler.magnitude;
                Assert.Greater(movement, 0.01f, $"{(EmoteKind)i} should do something.");
                Assert.IsFalse(float.IsNaN(movement) || float.IsInfinity(movement), $"{(EmoteKind)i} gave a bad number.");
            }
        }

        [Test]
        public void TheDanceSpinsTwiceAndLandsFacingTheSameWay()
        {
            float nearEnd = EmotePose.Evaluate(EmoteKind.Dance, Duration - 0.001f, Duration).BodyEuler.y;
            Assert.AreEqual(720f, nearEnd, 1f, "Two full turns.");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, nearEnd), 1f, "Same facing as at the start.");
        }

        [Test]
        public void TheEnvelopeEasesInAndOut()
        {
            Assert.AreEqual(0f, EmotePose.Envelope(0f, Duration));
            Assert.AreEqual(1f, EmotePose.Envelope(Duration * 0.5f, Duration), 1e-4f);
            Assert.AreEqual(0f, EmotePose.Envelope(Duration, Duration));
            Assert.Less(EmotePose.Envelope(0.05f, Duration), 1f);
            Assert.Less(EmotePose.Envelope(Duration - 0.05f, Duration), 1f);
        }
    }

    public class EmoteWheelMathTests
    {
        [TestCase(0f, 1f, 0)]
        [TestCase(1f, 1f, 1)]
        [TestCase(1f, 0f, 2)]
        [TestCase(1f, -1f, 3)]
        [TestCase(0f, -1f, 4)]
        [TestCase(-1f, -1f, 5)]
        [TestCase(-1f, 0f, 6)]
        [TestCase(-1f, 1f, 7)]
        public void SlotsRunClockwiseFromTheTop(float x, float y, int expected)
        {
            Assert.AreEqual(expected, EmoteWheel.SlotAt(new Vector2(x, y)));
        }

        [Test]
        public void ASlightlyOffAimStillPicksTheNearestSlot()
        {
            Assert.AreEqual(0, EmoteWheel.SlotAt(new Vector2(0.2f, 1f)));
            Assert.AreEqual(0, EmoteWheel.SlotAt(new Vector2(-0.2f, 1f)));
            Assert.AreEqual(2, EmoteWheel.SlotAt(new Vector2(1f, 0.25f)));
        }
    }
}
