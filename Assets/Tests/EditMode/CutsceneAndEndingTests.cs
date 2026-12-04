using System;
using System.Linq;
using NUnit.Framework;
using NovaLux.Domain;
using UnityEngine;

namespace NovaLux.Tests
{
    public class CutsceneAndEndingTests
    {
        const HeroineId Child = HeroineId.Childhood;
        const HeroineId Senior = HeroineId.Neighbor;
        const HeroineId Junior = HeroineId.Junior;
        const HeroineId Gyaru = HeroineId.Fourth;
        const int T20 = 1, T40 = 2, T60 = 4, T80 = 8, T100 = 16;

        static Game NewGame()
        {
            var b = GameTests.FixedBalance();
            return new Game(Game.NewGame(b), b);
        }

        static HeroineState H(Game g, HeroineId id) => g.State.heroines[(int)id];

        static void MakeLover(Game g, HeroineId id, int affection, int corruption = 0)
        {
            var h = H(g, id);
            h.lover = true;
            h.affection = affection;
            h.corruption = corruption;
            h.affectionSeenMask = 31;
            h.promiseBaseDay = g.State.day;
        }

        [Test]
        public void PendingAffectionCutsceneBlocksEverythingElse()
        {
            var g = NewGame();
            H(g, Child).affection = 19;
            var events = g.Talk(Child);
            Assert.That(events.Any(e => e.Kind == DomainEventKind.AffectionCutscenePending && e.Value == 20), Is.True);
            Assert.That(g.CanAct, Is.False);
            Assert.That(g.CanTalk(Senior), Is.False);
            Assert.That(g.CanSkipTo(Slot.Dawn), Is.False);
            Assert.That(g.CanSleep, Is.False);
            Assert.Throws<InvalidOperationException>(() => g.Sleep());
            Assert.Throws<InvalidOperationException>(() => g.StartCutscene(Child, 40));
            g.StartCutscene(Child, 20);
            Assert.That(g.CanAct, Is.True);
            Assert.That(H(g, Child).lover, Is.False);
            Assert.That(g.State.slotsUsed, Is.EqualTo(1));
        }

        [Test]
        public void CrossingTwoTiersPlaysLowerFirstAndFortyMakesLover()
        {
            var g = NewGame();
            H(g, Child).affection = 38;
            g.Talk(Child);
            Assert.That(H(g, Child).pendingAffectionBand, Is.EqualTo(20));
            g.StartCutscene(Child, 20);
            Assert.That(H(g, Child).pendingAffectionBand, Is.EqualTo(40));
            var events = g.StartCutscene(Child, 40);
            Assert.That(events.Any(e => e.Kind == DomainEventKind.BecameLover), Is.True);
            Assert.That(H(g, Child).lover, Is.True);
            Assert.That(H(g, Child).promiseBaseDay, Is.EqualTo(1));
            Assert.That(g.CanPromise(Child), Is.True);
        }

        [Test]
        public void HigherTierWaitsUntilLowerTierIsSeen()
        {
            var g = NewGame();
            H(g, Child).corruption = 25;
            H(g, Child).affection = 25;
            H(g, Child).affectionSeenMask = T20;
            g.Sleep(); // 타락도 27: 40은 자격 없음, 60은 자격 있음
            H(g, Child).affection = 59;
            g.Talk(Child);
            Assert.That(H(g, Child).pendingAffectionBand, Is.Zero);
        }

        [Test]
        public void BlockedCutsceneAppearsOnFirstActionAfterEligibleMorning()
        {
            var g = NewGame();
            H(g, Child).affection = 19;
            H(g, Child).corruption = 25;
            H(g, Child).corruptionSeenMask = T20; // 타락도 컷신이 취침을 막지 않게 둔다
            g.Sleep();
            g.Talk(Child);
            H(g, Child).corruption = 0; // 낮에 자격이 생겨도 당일에는 나오지 않는다
            g.Talk(Child);
            Assert.That(H(g, Child).pendingAffectionBand, Is.Zero);
            g.Sleep();
            Assert.That(H(g, Child).pendingAffectionBand, Is.Zero);
            g.Talk(Child);
            Assert.That(H(g, Child).pendingAffectionBand, Is.EqualTo(20));
        }

        [Test]
        public void GyaruUnlocksEligibilityTheDayAfterCorruptionDropsToTwenty()
        {
            var g = NewGame();
            H(g, Gyaru).affection = 45;
            H(g, Gyaru).corruption = 10;
            g.Talk(Gyaru);
            Assert.That(H(g, Gyaru).pendingAffectionBand, Is.Zero);
            g.Sleep();
            g.Talk(Gyaru);
            Assert.That(H(g, Gyaru).pendingAffectionBand, Is.EqualTo(20));
        }

        [Test]
        public void GyaruFlashbacksFollowAffectionAndPlayOnePerDay()
        {
            var g = NewGame();
            H(g, Gyaru).affection = 38;
            g.Talk(Gyaru);
            Assert.That(H(g, Gyaru).pendingAffectionBand, Is.Zero);
            Assert.That(H(g, Gyaru).corruptionReachedMask, Is.EqualTo(T20 | T40));
            Assert.That(H(g, Gyaru).releasedCorruptionBand, Is.Zero);
            g.Sleep();
            Assert.That(H(g, Gyaru).releasedCorruptionBand, Is.EqualTo(20));
            Assert.That(g.CanSleep, Is.False);
            g.StartCorruptionCutscene(Gyaru, 20);
            Assert.That(H(g, Gyaru).releasedCorruptionBand, Is.Zero);
            Assert.That(g.State.slotsUsed, Is.Zero);
            g.Sleep();
            Assert.That(H(g, Gyaru).releasedCorruptionBand, Is.EqualTo(40));
        }

        [Test]
        public void GyaruCorruptionNeverQueuesTwentyOrForty()
        {
            var g = NewGame();
            g.Sleep();
            Assert.That(H(g, Gyaru).corruptionReachedMask, Is.Zero);
            H(g, Gyaru).corruption = 59;
            g.Sleep();
            Assert.That(H(g, Gyaru).corruptionReachedMask, Is.EqualTo(T60));
            Assert.That(H(g, Gyaru).releasedCorruptionBand, Is.EqualTo(60));
        }

        [Test]
        public void CorruptionCutsceneBlocksSleepButNotSkipAndStaysAfterDrop()
        {
            var g = NewGame();
            H(g, Child).corruption = 43;
            g.Sleep();
            Assert.That(H(g, Child).releasedCorruptionBand, Is.EqualTo(20));
            Assert.That(g.CanSleep, Is.False);
            Assert.That(g.CanSkipTo(Slot.Dawn), Is.True);
            Assert.Throws<InvalidOperationException>(() => g.StartCorruptionCutscene(Child, 40));
            H(g, Child).corruption = 0;
            g.StartCorruptionCutscene(Child, 20);
            g.Sleep();
            Assert.That(H(g, Child).releasedCorruptionBand, Is.EqualTo(40));
        }

        [Test]
        public void EightyAndHundredQueueOnlyInPublicStage()
        {
            var g = NewGame();
            H(g, Child).corruption = 100;
            MakeLover(g, Senior, 60, 100);
            H(g, Senior).publicStage = true;
            g.Sleep();
            Assert.That(H(g, Child).corruptionReachedMask, Is.EqualTo(T20 | T40 | T60));
            Assert.That(H(g, Senior).corruptionReachedMask, Is.EqualTo(T20 | T40 | T60 | T80 | T100));
        }

        [Test]
        public void TiltIsConfirmedWhenWitnessStarts()
        {
            var g = NewGame();
            MakeLover(g, Child, 10, 50);
            g.Sleep();
            Assert.That(H(g, Child).tiltPending, Is.True);
            Assert.That(H(g, Child).publicStage, Is.False);
            Assert.That(g.CanSleep, Is.False);
            g.StartWitness(Child);
            Assert.That(H(g, Child).publicStage, Is.True);
            Assert.That(H(g, Child).tiltPending, Is.False);
            Assert.That(g.CanPromise(Child), Is.False);
            Assert.Throws<InvalidOperationException>(() => g.StartWitness(Child));
        }

        [Test]
        public void LastNightTiltIsConfirmedWithoutWatching()
        {
            var g = NewGame();
            g.State.day = 30;
            MakeLover(g, Child, 10, 50);
            Assert.Throws<InvalidOperationException>(() => g.JudgeEndings());
            var events = g.Sleep();
            Assert.That(events.Any(e => e.Kind == DomainEventKind.NtrConfirmed), Is.True);
            Assert.That(events.Any(e => e.Kind == DomainEventKind.EndingsReady), Is.True);
            Assert.That(Describe(g), Is.EqualTo("Ntr:Childhood"));
        }

        [Test]
        public void LoversAllNtrButNotAllFourShowOnlyTheirOwnEndings()
        {
            var g = Day31();
            MakeLover(g, Child, 80);
            MakeLover(g, Senior, 80);
            H(g, Child).publicStage = true;
            H(g, Senior).publicStage = true;
            Assert.That(Describe(g), Is.EqualTo("Ntr:Childhood,Ntr:Neighbor"));
        }

        static string Describe(Game g) => string.Join(",", g.JudgeEndings().Select(e =>
            e.Kind == EndingKind.Ntr || e.Kind == EndingKind.Heroine ? e.Kind + ":" + e.Heroine : e.Kind.ToString()));

        static Game Day31()
        {
            var g = NewGame();
            g.State.day = 31;
            return g;
        }

        [Test]
        public void EndingsFollowLoversAffectionAndNtr()
        {
            var g = Day31();
            Assert.That(Describe(g), Is.EqualTo("Bad"));

            MakeLover(g, Child, 80);
            Assert.That(Describe(g), Is.EqualTo("Normal"));

            H(g, Child).affection = 100;
            MakeLover(g, Senior, 100);
            Assert.That(Describe(g), Is.EqualTo("Heroine:Childhood,Heroine:Neighbor"));

            MakeLover(g, Junior, 50);
            MakeLover(g, Gyaru, 50);
            Assert.That(Describe(g), Is.EqualTo("Heroine:Childhood,Heroine:Neighbor,Harem"));

            H(g, Child).publicStage = true;
            Assert.That(Describe(g), Is.EqualTo("Ntr:Childhood,Heroine:Neighbor"));

            H(g, Senior).affection = 80;
            Assert.That(Describe(g), Is.EqualTo("Ntr:Childhood,Normal"));

            H(g, Senior).publicStage = true;
            H(g, Junior).publicStage = true;
            H(g, Gyaru).publicStage = true;
            Assert.That(Describe(g), Is.EqualTo("SuperBad"));
        }

        [Test]
        public void JsonRoundTripPreservesPendingStateAndFutureBehaviour()
        {
            var g = NewGame();
            H(g, Gyaru).affection = 38;
            H(g, Child).corruption = 43;
            MakeLover(g, Senior, 10, 50);
            g.Talk(Gyaru);
            g.Sleep();
            H(g, Junior).affection = 19;
            g.Talk(Junior); // 호감도 컷신 대기 중에 저장
            string json = JsonUtility.ToJson(g.State);
            var restored = new Game(JsonUtility.FromJson<GameState>(json), GameTests.FixedBalance());
            Assert.That(JsonUtility.ToJson(restored.State), Is.EqualTo(json));
            foreach (var game in new[] { g, restored })
            {
                game.StartCutscene(Junior, 20);
                game.StartCorruptionCutscene(Child, 20);
                game.StartCorruptionCutscene(Gyaru, 20);
                game.StartCorruptionCutscene(Senior, 20);
                game.StartWitness(Senior);
                game.Sleep();
            }
            Assert.That(JsonUtility.ToJson(restored.State), Is.EqualTo(JsonUtility.ToJson(g.State)));
        }

        [Test]
        public void InvalidStateIsRejected()
        {
            var b = GameTests.FixedBalance();
            Assert.Throws<ArgumentException>(() => new Game(new GameState(), b));
            var s = Game.NewGame(b);
            s.version = 2;
            Assert.Throws<ArgumentException>(() => new Game(s, b));
        }
    }
}
