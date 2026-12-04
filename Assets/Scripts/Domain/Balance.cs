using System;

namespace NovaLux.Domain
{
    [Serializable]
    public class Balance
    {
        public int linkRatio = 3;
        public double lewdnessMultiplierAtMax = 2d; // 가정: 1 + lewdness / 100 선형 배율.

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
