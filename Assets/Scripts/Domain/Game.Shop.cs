using System.Collections.Generic;

namespace NovaLux.Domain
{
    // 달력과 돈 (기획서 14장)
    public partial class Game
    {
        public Weekday Today => (Weekday)((State.day - 1) % 7); // 1일차 = 월요일

        void PayAllowance(List<DomainEvent> events)
        {
            if (Today != Weekday.Sunday) return;
            State.money += balance.weeklyAllowance;
            events.Add(new DomainEvent(DomainEventKind.AllowancePaid, value: balance.weeklyAllowance));
        }
    }
}
