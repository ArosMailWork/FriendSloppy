// HandItems feature: pure rules of the two inventory slots (selection, where a new item goes). Covered by the EditMode tests.
namespace FriendSloppy.Features.HandItems
{
    public static class SlotRules
    {
        /// <summary>Slots per player. One is always selected: its item is the one in the hand.</summary>
        public const int Count = 2;

        public static int Other(int slot) => 1 - slot;

        /// <summary>Selection after one scroll step (direction &gt; 0 = next), wrapping around.</summary>
        public static int Step(int selected, int direction) =>
            ((selected + (direction > 0 ? 1 : -1)) % Count + Count) % Count;

        /// <summary>The empty slot a new item would go to (the selected one first), -1 when both are full.</summary>
        public static int EmptySlot(int selected, bool selectedFull, bool otherFull)
        {
            if (!selectedFull) return selected;
            return otherFull ? -1 : Other(selected);
        }

        /// <summary>Where a picked-up item goes: an empty slot, else the selected one (its old item drops).
        /// -1 = refused: both full and the selected slot is reserved.</summary>
        public static int PickUpSlot(int selected, bool selectedFull, bool otherFull, bool selectedReserved)
        {
            int empty = EmptySlot(selected, selectedFull, otherFull);
            if (empty >= 0) return empty;
            return selectedReserved ? -1 : selected;
        }
    }
}
