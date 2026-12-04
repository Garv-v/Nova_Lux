namespace NovaLux.Domain
{
    public enum DomainEventKind
    {
        AffectionGained,            // value = 실제 증가량
        AffectionCutscenePending,   // value = 구간
        AffectionCutsceneStarted,   // value = 구간
        BecameLover,
        CorruptionTierReached,      // value = 구간
        CorruptionCutsceneReleased, // value = 구간
        CorruptionCutsceneStarted,  // value = 구간
        TiltRecorded,
        WitnessStarted,
        NtrConfirmed,
        DayEnded,                   // value = 일차
        DayStarted,                 // value = 일차
        AllowancePaid,              // value = 지급액
        ItemBought,                 // value = (int)ItemId
        PurifierUsed,
        AutosaveRequested,          // value = 일차. 실제 저장은 M4
        EndingsReady
    }

    // 명령의 결과 알림. 저장하지 않는다. 여주와 무관한 이벤트의 Heroine은 의미가 없다.
    public readonly struct DomainEvent
    {
        public readonly DomainEventKind Kind;
        public readonly HeroineId Heroine;
        public readonly int Value;

        public DomainEvent(DomainEventKind kind, HeroineId heroine = default, int value = 0)
        {
            Kind = kind;
            Heroine = heroine;
            Value = value;
        }
    }
}
