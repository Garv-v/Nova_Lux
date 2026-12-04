using System;
using System.Linq;
using NUnit.Framework;
using NovaLux.Domain;

namespace NovaLux.Tests
{
    // 30일 행동 스크립트. 일차별 수치 표를 테스트 출력에 남긴다.
    public class ScenarioTests
    {
        const HeroineId Child = HeroineId.Childhood;
        const HeroineId Senior = HeroineId.Neighbor;

        internal static void WatchAllPending(Game g)
        {
            for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
            {
                var h = g.State.heroines[(int)id];
                while (h.pendingAffectionBand != 0) g.StartCutscene(id, h.pendingAffectionBand);
            }
            for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
            {
                var h = g.State.heroines[(int)id];
                if (h.releasedCorruptionBand != 0) g.StartCorruptionCutscene(id, h.releasedCorruptionBand);
                if (h.tiltPending) g.StartWitness(id);
            }
        }

        // plan(day)가 돌려준 여주를 낮 3칸 동안 만난다. 연인이면 하루 한 번은 약속이다.
        static Game Run(Func<int, HeroineId?> plan)
        {
            var b = GameTests.FixedBalance();
            var g = new Game(Game.NewGame(b), b);
            while (g.State.day <= b.lastDay)
            {
                WatchAllPending(g);
                var target = plan(g.State.day);
                for (int i = 0; i < 3 && target.HasValue; i++)
                {
                    if (g.CanPromise(target.Value)) g.Promise(target.Value);
                    else g.Talk(target.Value);
                    WatchAllPending(g);
                }
                TestContext.WriteLine(g.State.day + "일 | " + string.Join(" | ", g.State.heroines.Select(h =>
                    h.affection + "/" + h.corruption + (h.publicStage ? " NTR" : h.lover ? " 연인" : ""))));
                g.Sleep();
            }
            return g;
        }

        static string Endings(Game g) => string.Join(",", g.JudgeEndings().Select(e =>
            e.Kind == EndingKind.Ntr || e.Kind == EndingKind.Heroine ? e.Kind + ":" + e.Heroine : e.Kind.ToString()));

        // 30일 내내 만나지 않은 여주의 수치는 Balance에서 바로 계산된다.
        static void AssertNeglected(Game g, HeroineId id)
        {
            var b = GameTests.FixedBalance();
            int rise = b.lastDay * b.neglectRise;
            var h = g.State.heroines[(int)id];
            Assert.That(h.corruption, Is.EqualTo(Math.Min(100, b.startCorruption[(int)id] + rise)));
            Assert.That(h.affection, Is.EqualTo(Math.Max(0, b.startAffection[(int)id] - rise / b.linkRatio)));
        }

        [Test]
        public void DevotionToOneHeroineReachesHerEnding()
        {
            var g = Run(day => Child);
            Assert.That(Endings(g), Is.EqualTo("Heroine:Childhood"));
            Assert.That(g.State.heroines[(int)Child].affection, Is.EqualTo(100));
            AssertNeglected(g, Senior);
            AssertNeglected(g, HeroineId.Fourth);
        }

        [Test]
        public void AbandonedLoverEndsInNtrBesideTheKeptOne()
        {
            var g = Run(day => day >= 5 && day <= 8 ? Senior : Child);
            Assert.That(Endings(g), Is.EqualTo("Ntr:Neighbor,Heroine:Childhood"));
        }

        [Test]
        public void DoingNothingEndsBad()
        {
            var g = Run(day => null);
            Assert.That(Endings(g), Is.EqualTo("Bad"));
            for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++) AssertNeglected(g, id);
        }
    }
}
