using System;
using System.Collections.Generic;

namespace NovaLux.Domain
{
    // 세이브에 인덱스로 남으므로 새 아이템은 뒤에만 더한다.
    public enum ItemId { MagicMirror, Purifier }

    // 달력과 돈, 상점과 아이템 (기획서 4.1, 14장)
    public partial class Game
    {
        static readonly int ItemCount = Enum.GetValues(typeof(ItemId)).Length;

        public int Count(ItemId item) => State.inventory[(int)item];
        public bool CorruptionVisible => Count(ItemId.MagicMirror) > 0;

        // 비밀상점은 새벽에만 열리고, 구매 한 번이 새벽 칸을 쓴다.
        public bool CanBuy(ItemId item) => CanRest && Enum.IsDefined(typeof(ItemId), item)
            && State.money >= Price(item) && !(item == ItemId.MagicMirror && CorruptionVisible);

        public IReadOnlyList<DomainEvent> Buy(ItemId item)
        {
            Require(CanBuy(item));
            State.money -= Price(item);
            State.inventory[(int)item]++;
            State.slotsUsed++;
            return new[] { new DomainEvent(DomainEventKind.ItemBought, value: (int)item) };
        }

        int Price(ItemId item) => item == ItemId.MagicMirror ? balance.magicMirrorPrice : balance.purifierPrice;

        // 선물처럼 쓴다: 낮 1칸, 여주별 하루 1번을 선물과 나눠 쓴다.
        // 타락도가 0이어도 쓸 수 있다. 막으면 비공개 수치가 드러난다.
        public bool CanUsePurifier(HeroineId id) => CanGift(id) && Count(ItemId.Purifier) > 0;

        public IReadOnlyList<DomainEvent> UsePurifier(HeroineId id)
        {
            Require(CanUsePurifier(id));
            Relations.ReduceCorruption(H(id), balance.purifierAmount); // 호감도와 연동 누적은 그대로다.
            H(id).lastCareDay = H(id).lastGiftDay = State.day;
            State.inventory[(int)ItemId.Purifier]--;
            State.slotsUsed++;
            return new[] { new DomainEvent(DomainEventKind.PurifierUsed, id) };
        }

        public Weekday Today => (Weekday)((State.day - 1) % 7); // 1일차 = 월요일

        void PayAllowance(List<DomainEvent> events)
        {
            if (Today != Weekday.Sunday) return;
            State.money += balance.weeklyAllowance;
            events.Add(new DomainEvent(DomainEventKind.AllowancePaid, value: balance.weeklyAllowance));
        }
    }
}
