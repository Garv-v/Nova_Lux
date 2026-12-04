using System.Linq;
using NUnit.Framework;
using NovaLux.Domain;
using UnityEngine;

namespace NovaLux.Tests
{
    // 달력과 용돈 (기획서 14장)
    public class CalendarTests
    {
        static void NextDay(Game g)
        {
            ScenarioTests.WatchAllPending(g);
            g.Sleep();
        }

        [Test]
        public void FirstDayIsMondayAndWeekRepeatsEverySevenDays()
        {
            var g = GameTests.NewGame();
            var seen = new System.Collections.Generic.List<Weekday> { g.Today };
            while (g.State.day < 15)
            {
                NextDay(g);
                seen.Add(g.Today);
            }
            var week = new[]
            {
                Weekday.Monday, Weekday.Tuesday, Weekday.Wednesday, Weekday.Thursday,
                Weekday.Friday, Weekday.Saturday, Weekday.Sunday
            };
            Assert.That(seen, Is.EqualTo(week.Concat(week).Append(Weekday.Monday)));
        }

        [Test]
        public void NewGameHasNoMoney()
        {
            Assert.That(GameTests.NewGame().State.money, Is.Zero);
        }

        [Test]
        public void AllowanceArrivesOnlyOnSundayMornings()
        {
            var g = GameTests.NewGame();
            while (g.State.day <= 30)
            {
                int before = g.State.money;
                ScenarioTests.WatchAllPending(g);
                var paid = g.Sleep().Where(e => e.Kind == DomainEventKind.AllowancePaid).Select(e => e.Value).ToArray();
                bool sunday = new[] { 7, 14, 21, 28 }.Contains(g.State.day);
                Assert.That(g.State.money - before, Is.EqualTo(sunday ? 100 : 0), g.State.day + "일");
                Assert.That(paid, Is.EqualTo(sunday ? new[] { 100 } : new int[0]), g.State.day + "일");
            }
            Assert.That(g.State.money, Is.EqualTo(400)); // 30일 동안 정확히 4번
        }

        // ADR-0008: 자동저장은 지급된 소지금을 본다.
        [Test]
        public void AllowanceIsPaidBeforeAutosave()
        {
            var g = GameTests.NewGame();
            while (g.State.day < 6) NextDay(g);
            ScenarioTests.WatchAllPending(g);
            var kinds = g.Sleep().Select(e => e.Kind).ToList();
            Assert.That(kinds.IndexOf(DomainEventKind.AllowancePaid),
                Is.GreaterThan(kinds.IndexOf(DomainEventKind.DayStarted))
                    .And.LessThan(kinds.IndexOf(DomainEventKind.AutosaveRequested)));
        }

        [Test]
        public void JsonRoundTripPreservesMoneyAndDay()
        {
            var g = GameTests.NewGame();
            while (g.State.day < 8) NextDay(g);
            var restored = new Game(JsonUtility.FromJson<GameState>(JsonUtility.ToJson(g.State)), GameTests.FixedBalance());
            Assert.That(restored.State.money, Is.EqualTo(100));
            Assert.That(restored.State.day, Is.EqualTo(8));
            Assert.That(restored.Today, Is.EqualTo(Weekday.Monday));
        }
    }
}
