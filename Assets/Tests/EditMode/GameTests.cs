using System;
using System.Linq;
using NUnit.Framework;
using NovaLux.Domain;

namespace NovaLux.Tests
{
    public class GameTests
    {
        const HeroineId Child = HeroineId.Childhood;
        const HeroineId Senior = HeroineId.Neighbor;
        const HeroineId Gyaru = HeroineId.Fourth;

        // 기본값이 밸런싱으로 바뀌어도 기대치가 유지되도록 수치를 못 박는다.
        internal static Balance FixedBalance() => new Balance
        {
            talkAffection = 3, giftAffection = 5, promiseAffection = 7,
            neglectRise = 2, overdueRise = 3, promiseOverdueDays = 3, lewdnessDecay = 5, lastDay = 30,
            weeklyAllowance = 100
        };

        internal static Game NewGame(Balance b = null)
        {
            b = b ?? FixedBalance();
            return new Game(Game.NewGame(b), b);
        }

        static HeroineState H(Game g, HeroineId id) => g.State.heroines[(int)id];

        static Game Lover(HeroineId id, int affection = 60, int corruption = 0)
        {
            var g = NewGame();
            var h = H(g, id);
            h.lover = true;
            h.affection = affection;
            h.corruption = corruption;
            h.affectionSeenMask = 31; // 호감도 컷신은 이미 본 상태
            h.promiseBaseDay = g.State.day;
            return g;
        }

        [Test]
        public void NewGameStartsWithDesignValues()
        {
            var g = NewGame();
            Assert.That(g.State.day, Is.EqualTo(1));
            Assert.That(g.State.slotsUsed, Is.Zero);
            Assert.That(g.CurrentSlot, Is.EqualTo(Slot.Morning));
            Assert.That(g.SlotsLeft, Is.EqualTo(4));
            Assert.That(g.State.heroines.Select(h => h.affection), Is.EqualTo(new[] { 10, 10, 10, 0 }));
            Assert.That(g.State.heroines.Select(h => h.corruption), Is.EqualTo(new[] { 0, 0, 0, 40 }));
            Assert.That(g.State.heroines.All(h => h.lewdness == 0 && !h.lover), Is.True);
            Assert.That(g.State.heroines.All(h => h.corruptionReachedMask == 0), Is.True);
        }

        [Test]
        public void DaySlotsTakeActionsAndDawnTakesRestOnly()
        {
            var g = NewGame();
            Assert.That(g.CanRest, Is.False);
            Assert.Throws<InvalidOperationException>(() => g.Rest());
            g.Talk(Child);
            g.Talk(Child);
            g.Talk(Child);
            Assert.That(H(g, Child).affection, Is.EqualTo(19));
            Assert.That(g.CurrentSlot, Is.EqualTo(Slot.Dawn));
            Assert.That(g.CanTalk(Child), Is.False);
            Assert.Throws<InvalidOperationException>(() => g.Talk(Child));
            Assert.That(H(g, Child).affection, Is.EqualTo(19));
            g.Rest();
            Assert.That(g.CanAct, Is.False);
            Assert.That(g.SlotsLeft, Is.Zero);
            Assert.That(g.CanSleep, Is.True);
        }

        [Test]
        public void GiftAndPromiseAreOncePerHeroinePerDay()
        {
            var g = Lover(Child, affection: 61);
            H(g, Senior).lover = true;
            g.Gift(Child);
            Assert.That(g.CanGift(Child), Is.False);
            Assert.Throws<InvalidOperationException>(() => g.Gift(Child));
            Assert.That(g.CanGift(Senior), Is.True);
            g.Promise(Child);
            Assert.That(g.CanPromise(Child), Is.False);
            Assert.That(g.CanPromise(Senior), Is.True);
            Assert.That(g.CanTalk(Child), Is.True);
            g.Sleep();
            Assert.That(g.CanGift(Child), Is.True);
            Assert.That(g.CanPromise(Child), Is.True);
        }

        [Test]
        public void PromiseNeedsLoverOutsidePublicStage()
        {
            var g = NewGame();
            Assert.That(g.CanPromise(Child), Is.False);
            Assert.Throws<InvalidOperationException>(() => g.Promise(Child));
            g = Lover(Child);
            H(g, Child).publicStage = true;
            Assert.That(g.CanPromise(Child), Is.False);
        }

        [Test]
        public void SkipToMovesForwardOnlyAndSleepIsAllowedWithSlotsLeft()
        {
            var g = NewGame();
            g.SkipTo(Slot.Evening);
            Assert.That(g.CurrentSlot, Is.EqualTo(Slot.Evening));
            Assert.That(g.State.day, Is.EqualTo(1));
            Assert.That(H(g, Gyaru).corruption, Is.EqualTo(40));
            Assert.That(g.CanSkipTo(Slot.Evening), Is.False);
            Assert.Throws<InvalidOperationException>(() => g.SkipTo(Slot.Morning));
            Assert.That(g.CanSleep, Is.True);
            g.Sleep();
            Assert.That(g.State.day, Is.EqualTo(2));
            Assert.That(g.CurrentSlot, Is.EqualTo(Slot.Morning));
        }

        [Test]
        public void NeglectRaisesOnlyHeroinesWithoutTalkOrGift()
        {
            var g = NewGame();
            g.Talk(Child);
            g.Gift(Senior);
            g.Sleep();
            Assert.That(g.State.heroines.Select(h => h.corruption), Is.EqualTo(new[] { 0, 0, 2, 42 }));
        }

        [Test]
        public void RiseUsesLewdnessBeforeDecayAndLinksBeforeTiltJudgement()
        {
            var g = NewGame();
            var h = H(g, Child);
            h.lewdness = 50;
            h.linkCarry = 2;
            g.Sleep();
            Assert.That(h.corruption, Is.EqualTo(3)); // 2 × 1.5
            Assert.That(h.affection, Is.EqualTo(9));  // (2 + 3) / 3
            Assert.That(h.lewdness, Is.EqualTo(45));

            g = Lover(Child, affection: 30, corruption: 29);
            H(g, Child).promiseBaseDay = -10;
            H(g, Child).linkCarry = 2;
            Assert.That(H(g, Child).tiltPending, Is.False);
            g.Sleep(); // 타락도 32, 호감도 29
            Assert.That(H(g, Child).tiltPending, Is.True);
        }

        [Test]
        public void PromiseOverdueStartsThreeDaysAfterLastPromise()
        {
            var g = Lover(Child, affection: 90);
            g.Sleep();
            g.Sleep();
            g.Sleep(); // 1~3일 밤
            Assert.That(H(g, Child).corruption, Is.Zero);
            g.Talk(Child);
            g.Sleep(); // 4일 밤 = D+3
            Assert.That(H(g, Child).corruption, Is.EqualTo(3));
            g.Promise(Child); // 7 오른 호감도가 타락도를 2 낮춘다
            g.Sleep();
            Assert.That(H(g, Child).corruption, Is.EqualTo(1));
        }

        [Test]
        public void SizeMaxStopsAllRises()
        {
            var g = NewGame();
            g.State.sizeMaxReached = true;
            g.Sleep();
            Assert.That(g.State.heroines.Select(h => h.corruption), Is.EqualTo(new[] { 0, 0, 0, 40 }));
        }

        // ADR-0008: 5단계 뒤에도 계속되는 것은 공개 단계의 밤 이벤트(M5)뿐이다.
        [Test]
        public void SizeMaxAlsoStopsOverdueOfPublicStage()
        {
            var g = Lover(Child, affection: 10, corruption: 50);
            H(g, Child).publicStage = true;
            H(g, Child).promiseBaseDay = -10;
            g.State.sizeMaxReached = true;
            g.Sleep();
            Assert.That(H(g, Child).corruption, Is.EqualTo(50));
        }

        [Test]
        public void CorruptionTierRecordSkipsGyaruStartValue()
        {
            var g = NewGame();
            g.Sleep();
            Assert.That(H(g, Gyaru).maxCorruptionTier, Is.Zero);
        }
    }
}
