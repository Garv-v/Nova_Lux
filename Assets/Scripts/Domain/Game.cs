using System;
using System.Collections.Generic;

namespace NovaLux.Domain
{
    // 하루·칸 진행. 전제가 깨진 명령은 상태를 바꾸지 않고 InvalidOperationException을 던진다.
    public partial class Game
    {
        const int SlotCount = 4;
        const int DawnSlot = (int)Slot.Dawn;

        readonly Balance balance;
        public GameState State { get; }

        public Game(GameState state, Balance balance)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            if (balance == null) throw new ArgumentNullException(nameof(balance));
            if (state.version != 1 || state.heroines == null || state.heroines.Length != 4
                || Array.IndexOf(state.heroines, null) >= 0)
                throw new ArgumentException("읽을 수 없는 GameState", nameof(state));
            State = state;
            this.balance = balance;
        }

        public static GameState NewGame(Balance balance)
        {
            var state = new GameState { heroines = new HeroineState[4] };
            for (int i = 0; i < state.heroines.Length; i++)
            {
                var h = new HeroineState { affection = balance.startAffection[i], corruption = balance.startCorruption[i] };
                JudgeEligibility(h);
                state.heroines[i] = h;
            }
            return state;
        }

        // ---- 조회 ----

        public Weekday Today => (Weekday)((State.day - 1) % 7); // 1일차 = 월요일
        public Slot CurrentSlot => (Slot)Math.Min(State.slotsUsed, DawnSlot); // SlotsLeft가 0이면 의미 없다.
        public int SlotsLeft => SlotCount - State.slotsUsed;
        public bool CanAct => !AffectionCutsceneWaiting && State.slotsUsed < SlotCount;
        public bool CanSleep
        {
            get
            {
                if (AffectionCutsceneWaiting) return false;
                foreach (var h in State.heroines)
                    if (h.releasedCorruptionBand != 0 || h.tiltPending) return false;
                return true;
            }
        }

        bool CanActInDaytime => CanAct && State.slotsUsed < DawnSlot;
        public bool CanTalk(HeroineId id) => CanActInDaytime;
        public bool CanGift(HeroineId id) => CanActInDaytime && H(id).lastGiftDay != State.day;
        public bool CanPromise(HeroineId id) => CanActInDaytime && H(id).lover && !H(id).publicStage
            && H(id).lastPromiseDay != State.day;
        public bool CanRest => CanAct && State.slotsUsed == DawnSlot;
        public bool CanSkipTo(Slot slot) => CanAct && (int)slot > State.slotsUsed && (int)slot <= DawnSlot;

        bool AffectionCutsceneWaiting => Array.Exists(State.heroines, h => h.pendingAffectionBand != 0);

        // ---- 칸을 쓰는 행동 ----

        public IReadOnlyList<DomainEvent> Talk(HeroineId id)
        {
            Require(CanTalk(id));
            H(id).lastCareDay = State.day;
            return Meet(id, balance.talkAffection);
        }

        public IReadOnlyList<DomainEvent> Gift(HeroineId id)
        {
            Require(CanGift(id));
            H(id).lastCareDay = H(id).lastGiftDay = State.day;
            return Meet(id, balance.giftAffection);
        }

        public IReadOnlyList<DomainEvent> Promise(HeroineId id)
        {
            Require(CanPromise(id));
            H(id).lastPromiseDay = H(id).promiseBaseDay = State.day;
            return Meet(id, balance.promiseAffection);
        }

        // 가정: 새벽 행동(방어, H, 비밀상점)이 생기기 전의 임시 행동.
        public IReadOnlyList<DomainEvent> Rest()
        {
            Require(CanRest);
            State.slotsUsed++;
            return Array.Empty<DomainEvent>();
        }

        // 침대에서 오늘의 뒤 시간대로 넘긴다. 건너뛴 칸은 사라지고 수치는 변하지 않는다.
        public IReadOnlyList<DomainEvent> SkipTo(Slot slot)
        {
            Require(CanSkipTo(slot));
            State.slotsUsed = (int)slot;
            return Array.Empty<DomainEvent>();
        }

        IReadOnlyList<DomainEvent> Meet(HeroineId id, int affection)
        {
            var events = new List<DomainEvent>();
            var h = H(id);
            State.slotsUsed++;
            int before = h.affection;
            Relations.AddAffection(h, affection, balance);
            events.Add(new DomainEvent(DomainEventKind.AffectionGained, id, h.affection - before));

            for (int band = h.maxAffectionTier + 20; band <= h.affection; band += 20)
            {
                h.maxAffectionTier = band;
                if (IsFlashbackBand(id, band)) ReachCorruptionTier(id, band, events);
            }
            QueueAffectionCutscene(id, events);
            return events;
        }

        // ---- 컷신과 목격 (칸을 쓰지 않는다) ----

        public IReadOnlyList<DomainEvent> StartCutscene(HeroineId id, int band)
        {
            var h = H(id);
            Require(band != 0 && h.pendingAffectionBand == band);
            var events = new List<DomainEvent> { new DomainEvent(DomainEventKind.AffectionCutsceneStarted, id, band) };
            h.pendingAffectionBand = 0;
            h.affectionSeenMask |= Bit(band);
            if (band == 40)
            {
                h.lover = true;
                h.promiseBaseDay = State.day;
                events.Add(new DomainEvent(DomainEventKind.BecameLover, id));
            }
            QueueAffectionCutscene(id, events);
            return events;
        }

        public IReadOnlyList<DomainEvent> StartCorruptionCutscene(HeroineId id, int band)
        {
            var h = H(id);
            Require(!AffectionCutsceneWaiting && band != 0 && h.releasedCorruptionBand == band);
            h.releasedCorruptionBand = 0;
            h.corruptionSeenMask |= Bit(band);
            return new[] { new DomainEvent(DomainEventKind.CorruptionCutsceneStarted, id, band) };
        }

        public IReadOnlyList<DomainEvent> StartWitness(HeroineId id)
        {
            Require(!AffectionCutsceneWaiting && H(id).tiltPending);
            var events = new List<DomainEvent> { new DomainEvent(DomainEventKind.WitnessStarted, id) };
            ConfirmNtr(id, events);
            return events;
        }

        // 낮은 구간을 본 뒤에야 높은 구간이 나온다.
        void QueueAffectionCutscene(HeroineId id, List<DomainEvent> events)
        {
            var h = H(id);
            if (h.publicStage) return;
            for (int band = 20; band <= h.maxAffectionTier; band += 20)
            {
                if ((h.affectionSeenMask & Bit(band)) != 0) continue;
                if ((h.eligibleMask & Bit(band)) == 0) return;
                h.pendingAffectionBand = band;
                events.Add(new DomainEvent(DomainEventKind.AffectionCutscenePending, id, band));
                return;
            }
        }

        // ---- 하루 끝과 아침 (ADR-0008) ----

        public IReadOnlyList<DomainEvent> Sleep()
        {
            Require(CanSleep);
            var events = new List<DomainEvent>();
            EndDay(events);
            if (State.day == balance.lastDay)
            {
                for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
                    if (H(id).tiltPending) ConfirmNtr(id, events); // 마지막 밤은 시청 없이 확정
                events.Add(new DomainEvent(DomainEventKind.EndingsReady));
            }
            StartMorning(events);
            return events;
        }

        void EndDay(List<DomainEvent> events)
        {
            // 1. 새벽 방어 결과 확정 — M5
            // 2. 점프(새벽 공격, 밤 이벤트) — M5
            // 3. 방치 상승, 약속 연체 / 4. 연동(AddCorruption 안에서 함께 처리된다)
            foreach (var h in State.heroines)
            {
                bool rises = h.lover ? State.day - h.promiseBaseDay >= balance.promiseOverdueDays
                                     : h.lastCareDay != State.day;
                if (rises) RaiseCorruption(h, h.lover ? balance.overdueRise : balance.neglectRise);
            }
            // 5. 음란도 자연 감소. 가정: H가 생기기 전(M8)까지는 매일 감소한다.
            foreach (var h in State.heroines) Relations.AddLewdness(h, -balance.lewdnessDecay);
            // 6. 차이 판정과 타락도 구간 도달
            for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
            {
                var h = H(id);
                if (h.lover && !h.publicStage && !h.tiltPending && Relations.Stage(h) == GapStage.Tilting)
                {
                    h.tiltPending = true; // 대기 중 취소 규칙은 미확정이라 두지 않는다.
                    events.Add(new DomainEvent(DomainEventKind.TiltRecorded, id));
                }
                for (int band = 20; band <= h.corruption; band += 20)
                {
                    if (IsFlashbackBand(id, band)) continue;
                    if (band >= 80 && !h.publicStage) continue; // 공개 단계 전용
                    h.maxCorruptionTier = Math.Max(h.maxCorruptionTier, band);
                    ReachCorruptionTier(id, band, events);
                }
            }
            events.Add(new DomainEvent(DomainEventKind.DayEnded, value: State.day));
        }

        void StartMorning(List<DomainEvent> events)
        {
            // 1. 날짜 +1
            State.day++;
            State.slotsUsed = 0;
            events.Add(new DomainEvent(DomainEventKind.DayStarted, value: State.day));
            // 2. 일요일 용돈
            if (Today == Weekday.Sunday)
            {
                State.money += balance.weeklyAllowance;
                events.Add(new DomainEvent(DomainEventKind.AllowancePaid, value: balance.weeklyAllowance));
            }
            // 3. 표적 — M5
            // 4. 아저씨 SNS 게시 — M5. 타락도 컷신은 여주별로 가장 낮은 대기 구간 한 편을 푼다.
            for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
            {
                var h = H(id);
                int waiting = h.corruptionReachedMask & ~h.corruptionSeenMask;
                if (waiting == 0) continue;
                int band = 20;
                while ((waiting & Bit(band)) == 0) band += 20;
                h.releasedCorruptionBand = band;
                events.Add(new DomainEvent(DomainEventKind.CorruptionCutsceneReleased, id, band));
            }
            // 5. 여주 SNS 징후 — M5
            // 6. 호감도 컷신 자격
            foreach (var h in State.heroines) JudgeEligibility(h);
            // 7. 자동저장 — 실제 저장은 M4
            events.Add(new DomainEvent(DomainEventKind.AutosaveRequested, value: State.day));
        }

        // ---- 엔딩 (기획서 9장) ----

        public IReadOnlyList<Ending> JudgeEndings()
        {
            Require(State.day > balance.lastDay);
            if (Array.TrueForAll(State.heroines, h => h.publicStage))
                return new[] { new Ending(EndingKind.SuperBad) };
            var endings = new List<Ending>();
            int lovers = 0, kept = 0;
            for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
            {
                var h = H(id);
                if (!h.lover) continue;
                lovers++;
                if (h.publicStage) endings.Add(new Ending(EndingKind.Ntr, id));
                else kept++;
            }
            if (lovers == 0) endings.Add(new Ending(EndingKind.Bad));
            else if (kept > 0)
            {
                int ntr = endings.Count;
                for (var id = HeroineId.Childhood; id <= HeroineId.Fourth; id++)
                {
                    var h = H(id);
                    if (h.lover && !h.publicStage && h.affection >= 100)
                        endings.Add(new Ending(EndingKind.Heroine, id));
                }
                if (kept == State.heroines.Length) endings.Add(new Ending(EndingKind.Harem));
                if (endings.Count == ntr) endings.Add(new Ending(EndingKind.Normal));
            }
            return endings;
        }

        // ---- 공통 ----

        HeroineState H(HeroineId id) => State.heroines[(int)id];

        static int Bit(int band) => 1 << (band / 20 - 1);

        // 갸루의 타락도 20·40 컷신은 타락도가 아니라 호감도에 처음 닿을 때 대기하는 과거 회상이다.
        static bool IsFlashbackBand(HeroineId id, int band) => id == HeroineId.Fourth && band <= 40;

        static void Require(bool condition)
        {
            if (!condition) throw new InvalidOperationException("지금은 할 수 없는 명령");
        }

        static void JudgeEligibility(HeroineState h)
        {
            h.eligibleMask = 0;
            for (int band = 20; band <= 100; band += 20)
                if (Relations.IsEligible(h, band)) h.eligibleMask |= Bit(band);
        }

        // 크기 5단계에 닿으면 타락도가 더는 오르지 않는다.
        // 예외는 공개 단계의 밤 이벤트(M5)뿐이며 그 처리는 이 함수를 거치지 않는다(ADR-0008).
        void RaiseCorruption(HeroineState h, int raw)
        {
            if (State.sizeMaxReached) return;
            Relations.AddCorruption(h, raw, balance);
        }

        void ReachCorruptionTier(HeroineId id, int band, List<DomainEvent> events)
        {
            var h = H(id);
            if ((h.corruptionReachedMask & Bit(band)) != 0) return;
            h.corruptionReachedMask |= Bit(band);
            events.Add(new DomainEvent(DomainEventKind.CorruptionTierReached, id, band));
        }

        void ConfirmNtr(HeroineId id, List<DomainEvent> events)
        {
            H(id).tiltPending = false;
            H(id).publicStage = true;
            events.Add(new DomainEvent(DomainEventKind.NtrConfirmed, id));
        }
    }
}
