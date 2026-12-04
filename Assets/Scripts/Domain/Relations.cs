using System;

namespace NovaLux.Domain
{
    // 전달된 상태만 변경한다. 시간·Unity 오브젝트·전역 상태에 의존하지 않는다.
    public static class Relations
    {
        public static int Clamp(long value) => (int)Math.Max(0L, Math.Min(100L, value));

        static void Validate(HeroineState h, Balance b)
        {
            if (h == null) throw new ArgumentNullException(nameof(h));
            if (b == null) throw new ArgumentNullException(nameof(b));
            if (b.linkRatio <= 0) throw new ArgumentOutOfRangeException(nameof(b.linkRatio));
        }

        public static int AddCorruption(HeroineState h, int raw, Balance b)
        {
            Validate(h, b);
            int amount = b.Multiply(raw, h.lewdness);
            int before = Clamp(h.corruption);
            h.corruption = Clamp((long)before + amount);
            int gained = h.corruption - before;
            // 가정: 상한을 초과해 실제로 오르지 않은 양은 연동에 세지 않는다.
            long total = (long)h.linkCarry + gained;
            h.affection = Clamp((long)h.affection - total / b.linkRatio);
            h.linkCarry = (int)(total % b.linkRatio);
            // 도달 기록·컷신 예약은 하루 끝 처리(C2)가 담당한다.
            return gained;
        }

        // 대화·선물·약속에 사용한다. 아이템이나 직접 감소는 역방향 연동을 만들지 않는다.
        public static void AddAffection(HeroineState h, int amount) => AddAffection(h, amount, new Balance());

        public static void AddAffection(HeroineState h, int amount, Balance b)
        {
            Validate(h, b);
            int before = Clamp(h.affection);
            h.affection = Clamp((long)before + amount);
            long total = (long)h.reverseLinkCarry + Math.Max(0, h.affection - before);
            h.corruption = Clamp((long)h.corruption - total / b.linkRatio);
            h.reverseLinkCarry = (int)(total % b.linkRatio);
        }

        public static void ReduceCorruption(HeroineState h, int amount)
        {
            if (h == null) throw new ArgumentNullException(nameof(h));
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            h.corruption = Clamp((long)h.corruption - amount);
        }

        public static void AddLewdness(HeroineState h, int amount)
        {
            if (h == null) throw new ArgumentNullException(nameof(h));
            h.lewdness = Clamp((long)h.lewdness + amount);
        }

        public static int Gap(HeroineState h) => h.affection - h.corruption;

        public static GapStage Stage(HeroineState h)
        {
            int gap = Gap(h);
            return gap >= 20 ? GapStage.Stable : gap >= 0 ? GapStage.Shaken : GapStage.Tilting;
        }

        // 5.1의 타락도 자격만 검사한다. 아침 스냅샷·호감도 도달·시청 여부는 C2가 담당한다.
        public static bool IsEligible(HeroineState h, int affectionTier)
        {
            if (h == null) throw new ArgumentNullException(nameof(h));
            switch (affectionTier)
            {
                case 20: return h.corruption <= 20;
                case 40: return h.corruption < 20;
                case 60: return h.corruption < 30;
                case 80: return h.corruption < 40;
                case 100: return h.corruption < 50;
                default: throw new ArgumentOutOfRangeException(nameof(affectionTier));
            }
        }
    }
}
