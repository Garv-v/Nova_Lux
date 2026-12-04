using System;

namespace NovaLux.Domain
{
    // 관계 기준 임시 ID. Neighbor = 선배, Fourth = 전여친 갸루.
    public enum HeroineId { Childhood, Neighbor, Junior, Fourth }
    public enum GapStage { Stable, Shaken, Tilting }

    // Unity 의존 없이 JsonUtility가 저장할 수 있는 데이터만 둔다.
    [Serializable]
    public class HeroineState
    {
        public int affection, corruption, lewdness;
        public int linkCarry, reverseLinkCarry;
        public bool lover;
        public int maxCorruptionTier;
    }
}
