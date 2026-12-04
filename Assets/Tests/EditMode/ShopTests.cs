using System;
using System.Linq;
using NUnit.Framework;
using NovaLux.Domain;
using UnityEngine;

namespace NovaLux.Tests
{
    // 상점과 아이템 (기획서 4.1, 14장)
    public class ShopTests
    {
        static Game AtDawn(int money)
        {
            var b = GameTests.FixedBalance();
            b.magicMirrorPrice = 200;
            b.purifierPrice = 100;
            var g = GameTests.NewGame(b);
            g.State.money = money;
            g.SkipTo(Slot.Dawn);
            return g;
        }

        static void AssertRejected(Game g, Action command)
        {
            string before = JsonUtility.ToJson(g.State);
            Assert.Throws<InvalidOperationException>(() => command());
            Assert.That(JsonUtility.ToJson(g.State), Is.EqualTo(before));
        }

        [Test]
        public void BuyingWithoutEnoughMoneyChangesNothing()
        {
            var g = AtDawn(money: 99);
            Assert.That(g.CanBuy(ItemId.Purifier), Is.False);
            AssertRejected(g, () => g.Buy(ItemId.Purifier));
        }

        [Test]
        public void BuyingPaysThePriceFillsInventoryAndTakesTheDawnSlot()
        {
            var g = AtDawn(money: 100);
            var events = g.Buy(ItemId.Purifier);
            Assert.That(g.State.money, Is.Zero);
            Assert.That(g.Count(ItemId.Purifier), Is.EqualTo(1));
            Assert.That(g.SlotsLeft, Is.Zero);
            Assert.That(events.Select(e => (e.Kind, e.Value)),
                Is.EqualTo(new[] { (DomainEventKind.ItemBought, (int)ItemId.Purifier) }));
            g.State.money = 1000;
            AssertRejected(g, () => g.Buy(ItemId.Purifier)); // 같은 새벽의 두 번째 구매
        }

        [Test]
        public void ShopIsClosedDuringTheDayAndForUnknownItems()
        {
            var g = GameTests.NewGame();
            g.State.money = 1000;
            AssertRejected(g, () => g.Buy(ItemId.Purifier));
            g.SkipTo(Slot.Dawn);
            AssertRejected(g, () => g.Buy((ItemId)99));
        }

        [Test]
        public void MagicMirrorIsPermanentAndRevealsCorruptionOnlyOnceOwned()
        {
            var g = AtDawn(money: 1000);
            Assert.That(g.CorruptionVisible, Is.False);
            g.Buy(ItemId.MagicMirror);
            Assert.That(g.State.money, Is.EqualTo(800));
            Assert.That(g.CorruptionVisible, Is.True);
            g.Sleep();
            Assert.That(g.CorruptionVisible, Is.True);
            g.SkipTo(Slot.Dawn);
            Assert.That(g.CanBuy(ItemId.MagicMirror), Is.False);
            AssertRejected(g, () => g.Buy(ItemId.MagicMirror));
        }

        static Game WithPurifiers(int count)
        {
            var b = GameTests.FixedBalance();
            b.purifierAmount = 20;
            var g = GameTests.NewGame(b);
            g.State.inventory[(int)ItemId.Purifier] = count;
            return g;
        }

        static HeroineState H(Game g, HeroineId id) => g.State.heroines[(int)id];

        [Test]
        public void PurifierLowersOnlyTheTargetsCorruption()
        {
            var g = WithPurifiers(2);
            var gyaru = H(g, HeroineId.Fourth);
            gyaru.affection = 30;
            gyaru.lewdness = 50;
            gyaru.linkCarry = 2;
            gyaru.reverseLinkCarry = 2;
            gyaru.tiltPending = true;
            H(g, HeroineId.Childhood).corruption = 50;

            var events = g.UsePurifier(HeroineId.Fourth);

            Assert.That(gyaru.corruption, Is.EqualTo(20)); // 음란도 배율이 붙지 않는다
            Assert.That((gyaru.affection, gyaru.lewdness, gyaru.linkCarry, gyaru.reverseLinkCarry),
                Is.EqualTo((30, 50, 2, 2)));
            Assert.That(gyaru.tiltPending, Is.True);
            Assert.That(H(g, HeroineId.Childhood).corruption, Is.EqualTo(50));
            Assert.That(g.Count(ItemId.Purifier), Is.EqualTo(1));
            // 감소량은 비공개 타락도를 드러낼 수 있어 이벤트에 싣지 않는다.
            Assert.That(events.Select(e => (e.Kind, e.Heroine, e.Value)),
                Is.EqualTo(new[] { (DomainEventKind.PurifierUsed, HeroineId.Fourth, 0) }));
        }

        [Test]
        public void PurifierStopsAtZeroAndIsUsableOnACleanHeroine()
        {
            var g = WithPurifiers(2);
            H(g, HeroineId.Childhood).corruption = 15;
            g.UsePurifier(HeroineId.Childhood);
            Assert.That(H(g, HeroineId.Childhood).corruption, Is.Zero);
            g.UsePurifier(HeroineId.Neighbor);
            Assert.That(H(g, HeroineId.Neighbor).corruption, Is.Zero);
            Assert.That(g.Count(ItemId.Purifier), Is.Zero);
            AssertRejected(g, () => g.UsePurifier(HeroineId.Junior)); // 수량 0
        }

        // 선물처럼 쓴다: 낮 1칸, 여주별 하루 1번을 선물과 나눠 쓰고, 그날은 방치가 아니다.
        [Test]
        public void PurifierIsUsedLikeAGift()
        {
            var g = WithPurifiers(5);
            g.UsePurifier(HeroineId.Childhood);
            Assert.That(g.State.slotsUsed, Is.EqualTo(1));
            Assert.That(g.CanGift(HeroineId.Childhood), Is.False);
            AssertRejected(g, () => g.UsePurifier(HeroineId.Childhood));
            g.Gift(HeroineId.Neighbor);
            Assert.That(g.CanUsePurifier(HeroineId.Neighbor), Is.False);
            AssertRejected(g, () => g.UsePurifier(HeroineId.Neighbor));
            g.SkipTo(Slot.Dawn);
            AssertRejected(g, () => g.UsePurifier(HeroineId.Junior)); // 새벽
            g.Sleep();
            Assert.That(H(g, HeroineId.Childhood).corruption, Is.Zero);
            Assert.That(H(g, HeroineId.Junior).corruption, Is.EqualTo(2));
            Assert.That(g.CanUsePurifier(HeroineId.Childhood), Is.True);
        }

        [Test]
        public void PurifyingTheGyaruOpensTheTwentyEventFromTheNextMorning()
        {
            var g = WithPurifiers(1);
            var gyaru = H(g, HeroineId.Fourth);
            gyaru.affection = gyaru.maxAffectionTier = 20; // 20에 닿았지만 타락도 40에 막힌 상태

            g.UsePurifier(HeroineId.Fourth);
            Assert.That(gyaru.eligibleMask & 1, Is.Zero); // 20 구간 자격은 아침에만 판정한다
            g.Sleep();
            Assert.That(gyaru.corruption, Is.EqualTo(20));

            var events = g.Talk(HeroineId.Fourth);
            Assert.That(events.Any(e => e.Kind == DomainEventKind.AffectionCutscenePending && e.Value == 20), Is.True);
        }

        [Test]
        public void InventorySurvivesJsonAndBrokenInventoryIsRejected()
        {
            var g = AtDawn(money: 200);
            g.Buy(ItemId.MagicMirror);
            var restored = new Game(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(g.State)), GameTests.FixedBalance());
            Assert.That(restored.CorruptionVisible, Is.True);

            var state = Game.NewGame(GameTests.FixedBalance());
            state.inventory = new int[1];
            Assert.Throws<ArgumentException>(() => new Game(state, GameTests.FixedBalance()));
        }
    }
}
