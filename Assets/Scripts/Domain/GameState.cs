using System;

namespace NovaLux.Domain
{
    public enum Slot { Morning, Noon, Evening, Dawn }

    public enum Weekday { Monday, Tuesday, Wednesday, Thursday, Friday, Saturday, Sunday }

    // 세이브 대상. JsonUtility가 다루는 평범한 필드만 둔다(ADR-0007).
    [Serializable]
    public class GameState
    {
        public int version = 1;
        public int day = 1;
        public int slotsUsed;
        public int money;
        public int[] inventory;          // 아이템별 수량. 인덱스 = (int)ItemId
        public HeroineState[] heroines; // 인덱스 = (int)HeroineId
        public bool sizeMaxReached;     // M7: 크기 5단계 도달
    }
}
