using NovaLux.Domain;

namespace NovaLux
{
    internal static class NeighborTimetable
    {
        internal static bool IsPresent(Slot slot) =>
            slot is Slot.Morning or Slot.Noon or Slot.Evening;
    }
}
