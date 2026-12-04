using System;

namespace NovaLux.Domain
{
    [Serializable]
    public class Balance
    {
        public int linkRatio = 3;
        public double lewdnessMultiplierAtMax = 2d; // 가정: 1 + lewdness / 100 선형 배율.

        // 새 게임 시작값. 인덱스 = (int)HeroineId (기획서 4.1)
        public int[] startAffection = { 10, 10, 10, 0 };
        public int[] startCorruption = { 0, 0, 0, 40 };

        public int talkAffection = 3;      // 가정
        public int giftAffection = 5;      // 가정
        public int promiseAffection = 7;   // 가정
        public int neglectRise = 2;        // 가정: 기획서의 +2~3 중 고정값
        public int overdueRise = 2;        // 가정
        public int lewdnessDecay = 5;      // 가정
        public int promiseOverdueDays = 3;
        public int lastDay = 30;
        public int weeklyAllowance = 100; // 가정: 용돈 금액은 미확정
        public int magicMirrorPrice = 200; // 가정: 가격은 미확정
        public int purifierPrice = 100;    // 가정: 가격은 미확정
        public int purifierAmount = 20;    // 가정: 정화 감소량은 미확정

        // 가정: 정확히 .5인 값은 양의 방향으로 반올림한다.
        public int Multiply(int raw, int lewdness)
        {
            if (raw < 0) throw new ArgumentOutOfRangeException(nameof(raw));
            if (double.IsNaN(lewdnessMultiplierAtMax) || double.IsInfinity(lewdnessMultiplierAtMax)
                || lewdnessMultiplierAtMax < 1d)
                throw new ArgumentOutOfRangeException(nameof(lewdnessMultiplierAtMax));
            double multiplier = 1d + (lewdnessMultiplierAtMax - 1d) * Relations.Clamp(lewdness) / 100d;
            return (int)Math.Min(int.MaxValue, Math.Round(raw * multiplier, MidpointRounding.AwayFromZero));
        }
    }
}
