namespace NovaLux.Domain
{
    // Heroine과 Harem은 목록에 여러 개면 플레이어가 하나만 고른다. 나머지는 전부 본다.
    // SuperBad(가제)는 여주 4명 전원이 NTR일 때 이것 하나만 나온다.
    public enum EndingKind { Heroine, Harem, Normal, Ntr, Bad, SuperBad }

    public readonly struct Ending
    {
        public readonly EndingKind Kind;
        public readonly HeroineId Heroine; // Heroine, Ntr에서만 의미가 있다.

        public Ending(EndingKind kind, HeroineId heroine = default)
        {
            Kind = kind;
            Heroine = heroine;
        }
    }
}
