using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Gameplay;
using Scrubble.Networking;
using Unity.Collections;
using Unity.Netcode;

namespace Scrubble.Tests
{
    public class ConnectionPayloadTests
    {
        [Test]
        public void RoundTrip_PreservesFields()
        {
            var payload = new ConnectionPayload(3, new PlayerId(42), "Ada");
            Assert.IsTrue(ConnectionPayload.TryParse(payload.ToBytes(), 256, out ConnectionPayload parsed));
            Assert.AreEqual(3, parsed.ProtocolVersion);
            Assert.AreEqual(42UL, parsed.PlayerId.Value);
            Assert.AreEqual("Ada", parsed.DisplayName);
        }

        [Test]
        public void Garbage_And_Oversized_AreRejected()
        {
            Assert.IsFalse(ConnectionPayload.TryParse(new byte[] { 1, 2, 3 }, 256, out _));
            Assert.IsFalse(ConnectionPayload.TryParse(null, 256, out _));
            byte[] valid = new ConnectionPayload(1, new PlayerId(1), "x").ToBytes();
            Assert.IsFalse(ConnectionPayload.TryParse(valid, valid.Length - 1, out _));
        }
    }

    public class DirectAddressTests
    {
        [TestCase("127.0.0.1", "127.0.0.1", 7777)]
        [TestCase("192.168.1.20:9000", "192.168.1.20", 9000)]
        [TestCase(" localhost:1234 ", "127.0.0.1", 1234)]
        public void ValidAddresses_Parse(string text, string expectedIp, int expectedPort)
        {
            Assert.IsTrue(DirectAddress.TryParse(text, 7777, out string ip, out ushort port));
            Assert.AreEqual(expectedIp, ip);
            Assert.AreEqual(expectedPort, port);
        }

        [TestCase("")]
        [TestCase("not an ip")]
        [TestCase("1")]
        [TestCase("10.0.0.1:0")]
        [TestCase("10.0.0.1:99999")]
        [TestCase("::1")]
        public void InvalidAddresses_AreRejected(string text)
        {
            Assert.IsFalse(DirectAddress.TryParse(text, 7777, out _, out _));
        }
    }

    public class TextSanitizerTests
    {
        [Test]
        public void StripsRichTextAndControlCharacters()
        {
            Assert.AreEqual("bsize=999Bob/b", TextSanitizer.SanitizeDisplayName("<b><size=999>Bob</b>\n", 20, "x"));
        }

        [Test]
        public void CollapsesWhitespace_AndClamps()
        {
            Assert.AreEqual("A B", TextSanitizer.SanitizeDisplayName("   A    B   ", 20, "x"));
            Assert.AreEqual("abcde", TextSanitizer.SanitizeDisplayName("abcdefgh", 5, "x"));
        }

        [Test]
        public void EmptyResult_UsesFallback()
        {
            Assert.AreEqual("fallback", TextSanitizer.SanitizeDisplayName(" <> \t", 20, "fallback"));
        }

        [Test]
        public void DoesNotSplitSurrogatePairs()
        {
            string result = TextSanitizer.SanitizeDisplayName("ab\U0001F600", 3, "x");
            Assert.AreEqual("ab", result);
        }
    }

    public class DrawCommandCodecTests
    {
        [Test]
        public void StrokeBatch_RoundTrips()
        {
            var points = new[] { new CanvasPoint(1, 2), new CanvasPoint(65535, 0) };
            var batch = new StrokeBatch(77, new BrushStyle(DrawTool.Eraser, 5, 2), true, true, points);

            using var writer = new FastBufferWriter(64, Allocator.Temp, 1024);
            DrawCommandCodec.WriteBatch(writer, batch);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            StrokeBatch decoded = DrawCommandCodec.ReadBatch(reader);

            Assert.IsNotNull(decoded);
            Assert.AreEqual(77u, decoded.StrokeId);
            Assert.AreEqual(batch.Style, decoded.Style);
            Assert.IsTrue(decoded.IsStrokeStart);
            Assert.IsTrue(decoded.IsStrokeEnd);
            CollectionAssert.AreEqual(points, decoded.Points);
        }

        [Test]
        public void OversizedPointCount_IsRejected()
        {
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe(1u);
            writer.WriteValueSafe((byte)0);
            writer.WriteValueSafe((byte)0);
            writer.WriteValueSafe((byte)0);
            writer.WriteValueSafe((byte)0);
            writer.WriteValueSafe(ushort.MaxValue); // claims 65535 points, sends none

            using var reader = new FastBufferReader(writer, Allocator.Temp);
            Assert.IsNull(DrawCommandCodec.ReadBatch(reader));
        }

        [Test]
        public void TruncatedPayload_IsRejected()
        {
            using var writer = new FastBufferWriter(16, Allocator.Temp);
            writer.WriteValueSafe(1u);
            using var reader = new FastBufferReader(writer, Allocator.Temp);
            Assert.IsNull(DrawCommandCodec.ReadBatch(reader));
        }
    }
}
