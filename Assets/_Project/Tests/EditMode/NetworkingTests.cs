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

    public class JoinCodeTests
    {
        [TestCase("192.168.1.20", (ushort)7777)]
        [TestCase("10.0.0.1", (ushort)1)]
        [TestCase("255.255.255.255", (ushort)65535)]
        [TestCase("127.0.0.1", (ushort)7777)]
        public void RoundTrip(string ip, ushort port)
        {
            string code = JoinCodeCodec.Encode(ip, port);
            StringAssert.IsMatch("^[0-9A-HJKMNP-TV-Z]{5}-[0-9A-HJKMNP-TV-Z]{5}$", code);
            Assert.IsTrue(JoinCodeCodec.TryDecode(code, out string decodedIp, out ushort decodedPort));
            Assert.AreEqual(ip, decodedIp);
            Assert.AreEqual(port, decodedPort);
        }

        [Test]
        public void Decoding_IsForgiving_AboutCaseDashesAndLookAlikes()
        {
            string code = JoinCodeCodec.Encode("192.168.1.20", 7777);
            string sloppy = code.ToLowerInvariant().Replace("-", " ").Replace('0', 'o').Replace('1', 'l');
            Assert.IsTrue(JoinCodeCodec.TryDecode(sloppy, out string ip, out ushort port));
            Assert.AreEqual("192.168.1.20", ip);
            Assert.AreEqual(7777, port);
        }

        [Test]
        public void Typos_AreMostlyCaught()
        {
            string code = JoinCodeCodec.Encode("192.168.1.20", 7777).Replace("-", string.Empty);
            int rejected = 0, total = 0;
            const string alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
            for (int i = 0; i < code.Length; i++)
            {
                foreach (char replacement in alphabet)
                {
                    if (replacement == code[i])
                        continue;
                    total++;
                    string typo = code.Substring(0, i) + replacement + code.Substring(i + 1);
                    if (!JoinCodeCodec.TryDecode(typo, out _, out _))
                        rejected++;
                }
            }
            Assert.That(rejected / (float)total, Is.GreaterThan(0.7f), "The 2-bit check should catch about three in four single-character typos.");
        }

        [TestCase("")]
        [TestCase("ABCDE")]
        [TestCase("ABCDE-FGHJK-MN")]
        [TestCase("ABCDE-FGHJU")]
        public void InvalidCodes_AreRejected(string code)
        {
            Assert.IsFalse(JoinCodeCodec.TryDecode(code, out _, out _));
        }

        [TestCase("K7Q2M-9XA3B", true)]
        [TestCase("192.168.1.20:7777", false)]
        [TestCase("192.168.1.20", false)]
        public void LooksLikeCode(string text, bool expected)
        {
            Assert.AreEqual(expected, JoinCodeCodec.LooksLikeCode(text));
        }

        [TestCase("192.168.1.20", true)]
        [TestCase(" 10.0.0.1 ", true)]
        [TestCase("1", false)]
        [TestCase("127.1", false)]
        [TestCase("0.0.0.0", false)]
        [TestCase("255.255.255.255", false)]
        [TestCase("", false)]
        [TestCase("::1", false)]
        public void IsIpv4_RequiresDottedQuadAndRejectsBroadcastOrZero(string text, bool expected)
        {
            Assert.AreEqual(expected, JoinCodeCodec.IsIpv4(text));
        }
    }

    public class LanBeaconMessageTests
    {
        [Test]
        public void RoundTrip()
        {
            var message = new LanBeaconMessage(3, 0xABCDEF12345UL, 7777, 4, 8, true, "Ada's game");
            Assert.IsTrue(LanBeaconMessage.TryParse(message.ToBytes(), out LanBeaconMessage parsed));
            Assert.AreEqual(3, parsed.ProtocolVersion);
            Assert.AreEqual(0xABCDEF12345UL, parsed.SessionId);
            Assert.AreEqual(7777, parsed.GamePort);
            Assert.AreEqual(4, parsed.Players);
            Assert.AreEqual(8, parsed.MaxPlayers);
            Assert.IsTrue(parsed.InProgress);
            Assert.AreEqual("Ada's game", parsed.Title);
        }

        [Test]
        public void ForeignPackets_AreIgnored()
        {
            Assert.IsFalse(LanBeaconMessage.TryParse(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23 }, out _));
            Assert.IsFalse(LanBeaconMessage.TryParse(new byte[500], out _));
            Assert.IsFalse(LanBeaconMessage.TryParse(null, out _));
        }

        [Test]
        public void SanitizesRichText_AndDoesNotSplitUtf8MultiByteCharacters()
        {
            var tagged = new LanBeaconMessage(3, 1UL, 7777, 1, 8, false, "<color=red>Host</color>\nLobby");
            Assert.IsTrue(LanBeaconMessage.TryParse(tagged.ToBytes(), out LanBeaconMessage parsedTag));
            Assert.IsFalse(parsedTag.Title.Contains("<"));
            Assert.IsFalse(parsedTag.Title.Contains(">"));

            string longGerman = new string('ü', 40); // 80 UTF-8 bytes > 64-byte title cap.
            var utf8 = new LanBeaconMessage(3, 2UL, 7777, 1, 8, false, longGerman);
            Assert.IsTrue(LanBeaconMessage.TryParse(utf8.ToBytes(), out LanBeaconMessage parsedUtf8));
            Assert.IsFalse(parsedUtf8.Title.Contains("\uFFFD"), "Truncation must not split a multi-byte UTF-8 sequence.");
            Assert.AreEqual(32, parsedUtf8.Title.Length, "64 bytes fits exactly 32 two-byte characters.");

            string oddBoundary = "a" + new string('ü', 40); // Byte 63 is the lead byte of a 2-byte char.
            var oddUtf8 = new LanBeaconMessage(3, 3UL, 7777, 1, 8, false, oddBoundary);
            Assert.IsTrue(LanBeaconMessage.TryParse(oddUtf8.ToBytes(), out LanBeaconMessage parsedOdd));
            Assert.IsFalse(parsedOdd.Title.Contains("\uFFFD"), "Odd-byte boundary must back off the split UTF-8 character.");
            Assert.AreEqual(32, parsedOdd.Title.Length, "1 ASCII byte + 31 two-byte chars = 63 bytes.");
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
