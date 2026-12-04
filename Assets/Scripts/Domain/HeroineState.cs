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
        public bool tiltPending;        // 기울어짐 대기(목격 전)
        public bool publicStage;        // NTR 확정(공개 단계)
        public int lastCareDay;         // 마지막 선택지 대화·선물 일차
        public int lastGiftDay;
        public int lastPromiseDay;
        public int promiseBaseDay;      // 약속 연체 기준일: 마지막 약속일 또는 연인이 된 날
        // 구간 기록은 비트마스크다. 20→1, 40→2, 60→4, 80→8, 100→16.
        public int maxAffectionTier;    // 호감도가 닿은 최고 구간(값)
        public int eligibleMask;        // 아침에 판정한 호감도 컷신 자격
        public int affectionSeenMask;
        public int pendingAffectionBand;     // 지금 봐야 하는 호감도 컷신. 0 = 없음
        public int corruptionReachedMask;    // 대기 대상이 된 타락도 컷신
        public int corruptionSeenMask;
        public int releasedCorruptionBand;   // 오늘 풀린 타락도 컷신. 0 = 없음
    }
}
