using System;
using NUnit.Framework;
using NovaLux.Domain;
using UnityEngine;

namespace NovaLux.Tests
{
    public class RelationsTests
    {
        [Test]
        public void CorruptionCarriesRemainderAndReductionDoesNotRestoreAffection()
        {
            var h = new HeroineState { affection = 50 };
            var b = new Balance();
            Assert.That(Relations.AddCorruption(h, 2, b), Is.EqualTo(2));
            Relations.AddCorruption(h, 2, b);
            Assert.That(h.affection, Is.EqualTo(49));
            Assert.That(h.linkCarry, Is.EqualTo(1));
            Relations.ReduceCorruption(h, 4);
            Assert.That(h.corruption, Is.Zero);
            Assert.That(h.affection, Is.EqualTo(49));
            Assert.That(h.linkCarry, Is.EqualTo(1));
            Assert.That(h.reverseLinkCarry, Is.Zero);
        }

        [Test]
        public void AffectionCarriesOnlyGainsAndLinksDoNotRecurse()
        {
            var h = new HeroineState { affection = 30, corruption = 30 };
            var b = new Balance();
            Relations.AddAffection(h, 2, b);
            Assert.That(h.corruption, Is.EqualTo(30));
            Relations.AddAffection(h, 1, b);
            Assert.That(h.corruption, Is.EqualTo(29));
            Assert.That(h.reverseLinkCarry, Is.Zero);
            Assert.That(h.linkCarry, Is.Zero);
            Relations.AddCorruption(h, 3, b);
            Assert.That(h.affection, Is.EqualTo(32));
            Assert.That(h.reverseLinkCarry, Is.Zero);
            Relations.AddAffection(h, 1, b);
            Assert.That(h.reverseLinkCarry, Is.EqualTo(1));
            Relations.AddAffection(h, -3, b);
            Assert.That(h.reverseLinkCarry, Is.EqualTo(1));
            Assert.That(h.corruption, Is.EqualTo(32));
        }

        [Test]
        public void BoundsAndActualGainAreRespected()
        {
            var h = new HeroineState { affection = 99, corruption = 99, lewdness = 100 };
            var b = new Balance();
            Assert.That(Relations.AddCorruption(h, int.MaxValue, b), Is.EqualTo(1));
            Assert.That(h.corruption, Is.EqualTo(100));
            Assert.That(h.linkCarry, Is.EqualTo(1));
            Relations.AddAffection(h, int.MaxValue, b);
            Assert.That(h.affection, Is.EqualTo(100));
            Assert.That(h.reverseLinkCarry, Is.EqualTo(1));
            Relations.ReduceCorruption(h, int.MaxValue);
            Relations.AddAffection(h, int.MinValue, b);
            Assert.That(h.affection, Is.Zero);
            Assert.That(h.corruption, Is.Zero);
            Relations.AddAffection(h, 6, b);
            Assert.That(h.corruption, Is.Zero);
            Relations.AddLewdness(h, int.MaxValue);
            Assert.That(h.lewdness, Is.EqualTo(100));
            Relations.AddLewdness(h, int.MinValue);
            Assert.That(h.lewdness, Is.Zero);
        }

        [TestCase(1, 50, 2)]
        [TestCase(3, 50, 5)]
        [TestCase(2, 25, 3)]
        [TestCase(4, 0, 4)]
        [TestCase(4, 100, 8)]
        public void MultiplyRoundsBeforeLinking(int raw, int lewdness, int expected)
        {
            var h = new HeroineState { affection = 60, lewdness = lewdness };
            Relations.AddCorruption(h, raw, new Balance());
            Assert.That(h.corruption, Is.EqualTo(expected));
            Assert.That(h.affection, Is.EqualTo(60 - expected / 3));
            Assert.That(h.linkCarry, Is.EqualTo(expected % 3));
        }

        [TestCase(20, 20, true)]
        [TestCase(20, 21, false)]
        [TestCase(40, 19, true)]
        [TestCase(40, 20, false)]
        [TestCase(60, 29, true)]
        [TestCase(60, 30, false)]
        [TestCase(80, 39, true)]
        [TestCase(80, 40, false)]
        [TestCase(100, 49, true)]
        [TestCase(100, 50, false)]
        public void EligibilityMatchesTable(int tier, int corruption, bool expected)
        {
            Assert.That(Relations.IsEligible(new HeroineState { corruption = corruption }, tier), Is.EqualTo(expected));
        }

        [TestCase(70, 50, GapStage.Stable)]
        [TestCase(69, 50, GapStage.Shaken)]
        [TestCase(50, 50, GapStage.Shaken)]
        [TestCase(49, 50, GapStage.Tilting)]
        public void StageMatchesGapBoundaries(int affection, int corruption, GapStage expected)
        {
            var h = new HeroineState { affection = affection, corruption = corruption };
            Assert.That(Relations.Gap(h), Is.EqualTo(affection - corruption));
            Assert.That(Relations.Stage(h), Is.EqualTo(expected));
            Assert.That(h.lover, Is.False); // 수치 판정만으로 연인 상태를 확정하지 않는다.
        }

        [Test]
        public void InjectedRatioAppliesInBothDirections()
        {
            var h = new HeroineState { affection = 50, corruption = 50 };
            var b = new Balance { linkRatio = 2 };
            Relations.AddCorruption(h, 2, b);
            Assert.That(h.affection, Is.EqualTo(49));
            Relations.AddAffection(h, 2, b);
            Assert.That(h.corruption, Is.EqualTo(51));
        }

        [Test]
        public void JsonRoundTripPreservesBothCarriesAndHistory()
        {
            var h = new HeroineState { affection = 63, corruption = 42, lewdness = 25,
                linkCarry = 2, reverseLinkCarry = 1, lover = true, maxCorruptionTier = 60 };
            string json = JsonUtility.ToJson(h);
            var restored = JsonUtility.FromJson<HeroineState>(json);
            Assert.That(JsonUtility.ToJson(restored), Is.EqualTo(json));
            Relations.AddCorruption(h, 2, new Balance());
            Relations.AddCorruption(restored, 2, new Balance());
            Assert.That(JsonUtility.ToJson(restored), Is.EqualTo(JsonUtility.ToJson(h)));
        }

        [Test]
        public void InvalidConfigurationFailsBeforeMutation()
        {
            var h = new HeroineState { affection = 50 };
            Assert.Throws<ArgumentOutOfRangeException>(() => Relations.AddCorruption(h, -1, new Balance()));
            Assert.Throws<ArgumentOutOfRangeException>(() => Relations.AddAffection(h, 3, new Balance { linkRatio = 0 }));
            Assert.Throws<ArgumentOutOfRangeException>(() => Relations.AddCorruption(h, 3, new Balance { lewdnessMultiplierAtMax = double.NaN }));
            Assert.That(h.affection, Is.EqualTo(50));
            Assert.That(h.corruption, Is.Zero);
        }

        [Test]
        public void RepeatedMixedChangesPreserveBoundsAndIndependentRemainders()
        {
            var h = new HeroineState();
            var random = new System.Random(701);
            var b = new Balance();
            for (int i = 0; i < 5000; i++)
            {
                Relations.AddCorruption(h, random.Next(8), b);
                Relations.AddAffection(h, random.Next(-5, 12), b);
                Relations.ReduceCorruption(h, random.Next(5));
                Relations.AddLewdness(h, random.Next(-10, 10));
                Assert.That(h.affection, Is.InRange(0, 100));
                Assert.That(h.corruption, Is.InRange(0, 100));
                Assert.That(h.lewdness, Is.InRange(0, 100));
                Assert.That(h.linkCarry, Is.InRange(0, 2));
                Assert.That(h.reverseLinkCarry, Is.InRange(0, 2));
            }
        }
    }
}
