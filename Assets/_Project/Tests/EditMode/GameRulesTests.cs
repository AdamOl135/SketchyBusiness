using System;
using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using UnityEngine;

namespace Scrubble.Tests
{
    public class TextNormalizerTests
    {
        [TestCase("Ice-Cream", "icecream")]
        [TestCase("  Crème Brûlée! ", "cremebrulee")]
        [TestCase("Piñata", "pinata")]
        [TestCase("JACK-O'-LANTERN", "jackolantern")]
        public void Normalize_IgnoresCaseAccentsAndPunctuation(string input, string expected)
        {
            Assert.AreEqual(expected, TextNormalizer.Normalize(input));
        }

        [TestCase("rocket", "rocket", 0)]
        [TestCase("rocket", "rockte", 1)]
        [TestCase("rocket", "roket", 1)]
        [TestCase("rocket", "rockets", 1)]
        [TestCase("rocket", "pocket", 1)]
        [TestCase("rocket", "sockets", 2)]
        [TestCase("rocket", "banana", 2)]
        public void EditDistance_CountsSwapsAsOneAndCapsAtLimitPlusOne(string a, string b, int expected)
        {
            Assert.AreEqual(expected, TextNormalizer.EditDistance(a, TextNormalizer.Normalize(b), 1));
        }
    }

    public class GuessEvaluatorTests
    {
        [TestCase("ice cream", "Ice-Cream")]
        [TestCase("ICECREAM", "ice cream")]
        [TestCase("piñata", "pinata")]
        public void Correct_IgnoresCaseAccentsAndSpacing(string guess, string word)
        {
            Assert.AreEqual(GuessResult.Correct, GuessEvaluator.Evaluate(guess, word));
        }

        [TestCase("rockte", "rocket")]
        [TestCase("rockets", "rocket")]
        [TestCase("pocket", "rocket")]
        public void OneEditAway_IsClose(string guess, string word)
        {
            Assert.AreEqual(GuessResult.Close, GuessEvaluator.Evaluate(guess, word));
        }

        [Test]
        public void ShortWords_NeverClose()
        {
            Assert.AreEqual(GuessResult.Wrong, GuessEvaluator.Evaluate("ox", "ax"));
        }

        [Test]
        public void FarOff_IsWrong()
        {
            Assert.AreEqual(GuessResult.Wrong, GuessEvaluator.Evaluate("banana", "rocket"));
            Assert.AreEqual(GuessResult.Wrong, GuessEvaluator.Evaluate("   ", "rocket"));
        }

        [TestCase("it rhymes with r o c k e t", true)]
        [TestCase("its a rocket lol", true)]
        [TestCase("rockett!", true)]
        [TestCase("ROCKET", true)]
        [TestCase("fly to the moon", false)]
        public void RevealsWord_CatchesTheWordAndNearMisses(string message, bool expected)
        {
            Assert.AreEqual(expected, GuessEvaluator.RevealsWord(message, "rocket"));
        }
    }

    public class HintRevealerTests
    {
        [Test]
        public void Mask_KeepsSpacesHyphensApostrophes()
        {
            Assert.AreEqual("___ ___-_'_", HintRevealer.CreateMask("hot dog-o's"));
        }

        [Test]
        public void RevealPositions_AreLettersUniqueAndAtMostHalf()
        {
            const string word = "haunted house";
            int[] positions = HintRevealer.PickRevealPositions(word, 10, new System.Random(1));
            Assert.AreEqual(6, positions.Length, "12 letters → at most 6 revealed");
            CollectionAssert.AllItemsAreUnique(positions);
            foreach (int position in positions)
                Assert.IsTrue(char.IsLetter(word[position]));
        }

        [Test]
        public void RevealTimes_AreEvenlySpacedInsideTheDrawPhase()
        {
            double[] times = HintRevealer.RevealTimes(100, 90, 2);
            Assert.AreEqual(130, times[0], 1e-9);
            Assert.AreEqual(160, times[1], 1e-9);
        }

        [Test]
        public void Reveal_ShowsOneLetter()
        {
            Assert.AreEqual("_a_", HintRevealer.Reveal("___", "cat", 1));
            Assert.AreEqual("_ a _", HintRevealer.Spaced("_a_"));
        }
    }

    public class WordRulesTests
    {
        [TestCase("  Hot   Dog ", "Hot Dog")]
        [TestCase("jack-o'-lantern", "jack-o'-lantern")]
        [TestCase("crème brûlée", "crème brûlée")]
        public void Clean_AcceptsAndNormalizesSpacing(string raw, string expected)
        {
            Assert.AreEqual(expected, WordRules.Clean(raw));
        }

        [TestCase("a")]
        [TestCase("")]
        [TestCase("<b>bold</b>")]
        [TestCase("rock@et")]
        [TestCase("this word is far far far too long to play")]
        public void Clean_RejectsInvalid(string raw)
        {
            Assert.IsNull(WordRules.Clean(raw));
        }

        [Test]
        public void ParseWordList_SkipsCommentsBlanksAndDuplicates()
        {
            List<string> words = WordRules.ParseWordList("# comment\ncat\n\nCat\ndog\r\nhot dog\nhotdog\n");
            CollectionAssert.AreEqual(new[] { "cat", "dog", "hot dog" }, words);
        }

        [Test]
        public void ParseCustomWords_SplitsAndCaps()
        {
            List<string> words = WordRules.ParseCustomWords("pizza, rocket;moon\nsun, sun, <x>", 3);
            CollectionAssert.AreEqual(new[] { "pizza", "rocket", "moon" }, words);
        }
    }

    public class WordPickerTests
    {
        [Test]
        public void NoRepeatsUntilPoolExhausted()
        {
            var picker = new WordPicker(new[] { "a1", "b2", "c3", "d4", "e5", "f6" }, new System.Random(3));
            var seen = new HashSet<string>();
            for (int i = 0; i < 2; i++)
            {
                foreach (string word in picker.Pick(3, false))
                    Assert.IsTrue(seen.Add(word), $"{word} repeated");
            }

            Assert.AreEqual(3, picker.Pick(3, false).Count, "Pool resets instead of failing.");
        }

        [Test]
        public void CustomOnly_UsesOnlyCustomWords()
        {
            var picker = new WordPicker(new[] { "cat", "dog", "cow" }, new System.Random(1));
            picker.SetCustomWords(new[] { "zeppelin", "quokka" });

            Assert.IsFalse(picker.HasEnoughWords(3, true));
            Assert.IsTrue(picker.HasEnoughWords(3, false));
            CollectionAssert.IsSubsetOf(picker.Pick(2, true), new[] { "zeppelin", "quokka" });
        }

        [Test]
        public void DeduplicatesPackAndCustomWords_CaseInsensitively()
        {
            var picker = new WordPicker(new[] { "Rocket", "Moon" }, new System.Random(2));
            picker.SetCustomWords(new[] { "rocket", "ROCKET", "Star" });

            IReadOnlyList<string> picked = picker.Pick(5, false);
            Assert.AreEqual(3, picked.Count, "Duplicate words differing only in case must appear once.");
            var unique = new HashSet<string>(picked, StringComparer.OrdinalIgnoreCase);
            Assert.AreEqual(3, unique.Count);
        }
    }

    public class ChatFilterTests
    {
        private readonly ChatFilter filter = new(new[] { "darn", "heck", "ass" });

        [TestCase("well darn it", "well **** it")]
        [TestCase("DARN!", "****!")]
        [TestCase("d4rn", "****")]
        [TestCase("daaaarn", "*******")]
        [TestCase("h3ck you", "**** you")]
        public void MasksBannedWords(string input, string expected)
        {
            Assert.AreEqual(expected, filter.Filter(input));
        }

        [TestCase("first class pass")]
        [TestCase("assassin")]
        [TestCase("as soon as")]
        [TestCase("hello")]
        public void LeavesInnocentWordsAlone(string input)
        {
            Assert.AreEqual(input, filter.Filter(input));
        }
    }

    public class ChatRateLimiterTests
    {
        [Test]
        public void SlidingWindow()
        {
            var limiter = new ChatRateLimiter(2, 5);
            var player = new PlayerId(7);
            Assert.IsTrue(limiter.TryConsume(player, 0));
            Assert.IsTrue(limiter.TryConsume(player, 1));
            Assert.IsFalse(limiter.TryConsume(player, 2));
            Assert.IsTrue(limiter.TryConsume(player, 5.5));
            Assert.IsTrue(limiter.TryConsume(new PlayerId(8), 2), "Per player.");
        }
    }

    public class TurnOrderTests
    {
        [Test]
        public void LateJoinersQueueAtEnd_LeaversAreDropped_DrawnPlayersAreNotRequeued()
        {
            var order = new TurnOrder();
            PlayerId a = new(1), b = new(2), c = new(3), d = new(4);
            order.BeginRound(new[] { a, b, c });

            Assert.IsTrue(order.TryNext(out PlayerId first));
            Assert.AreEqual(a, first);
            order.AddLate(d);
            order.AddLate(a);
            order.Remove(b);

            Assert.IsTrue(order.TryNext(out PlayerId second));
            Assert.AreEqual(c, second);
            Assert.IsTrue(order.TryNext(out PlayerId third));
            Assert.AreEqual(d, third);
            Assert.IsFalse(order.TryNext(out _));
        }
    }

    public class MatchRulesConfigTests
    {
        [Test]
        public void Clamp_And_Step_RespectBounds()
        {
            var rules = ScriptableObject.CreateInstance<MatchRulesConfig>();
            try
            {
                MatchSettings defaults = rules.CreateDefaults();
                Assert.AreEqual(3, defaults.Rounds);
                Assert.AreEqual(80, defaults.DrawSeconds);
                Assert.AreEqual(3, defaults.WordChoices);
                Assert.AreEqual(2, defaults.Hints);

                MatchSettings wild = defaults;
                wild.Rounds = 999;
                wild.DrawSeconds = -5;
                MatchSettings clamped = rules.Clamp(wild);
                Assert.AreEqual(10, clamped.Rounds);
                Assert.AreEqual(30, clamped.DrawSeconds);

                Assert.AreEqual(90, rules.Step(defaults, MatchSettingField.DrawSeconds, 1).DrawSeconds);

                MatchSettings fewerHints = defaults;
                for (int i = 0; i < 5; i++)
                    fewerHints = rules.Step(fewerHints, MatchSettingField.Hints, -1);
                Assert.AreEqual(0, fewerHints.Hints, "Stepping stops at the minimum.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rules);
            }
        }
    }
}
