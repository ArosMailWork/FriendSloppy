// Pure view logic of the inventory HUD (no Unity types): safe slot reads, change detection, fallback initials.
using System.Collections.Generic;

namespace FriendSloppy.Features.InventoryHud
{
    public sealed class InventorySlots<T> where T : class
    {
        private readonly T[] _shown;
        private bool _primed;

        public InventorySlots(int count) => _shown = new T[count];

        /// <summary>Content of a slot, null when the list is missing or too short.</summary>
        public static T Read(IList<T> list, int index) => list != null && index < list.Count ? list[index] : null;

        /// <summary>The next Set calls only take over the content: nothing counts as changed until Commit.</summary>
        public void Reset() => _primed = false;

        /// <summary>Stores the content of a slot; true when it differs from what was shown.</summary>
        public bool Set(int slot, T content)
        {
            bool changed = _primed && !ReferenceEquals(_shown[slot], content);
            _shown[slot] = content;
            return changed;
        }

        /// <summary>Call after all slots were set once.</summary>
        public void Commit() => _primed = true;
    }

    public static class ItemInitials
    {
        /// <summary>"Ball" -> "BA", "Beach ball" -> "BB", empty -> "?".</summary>
        public static string Of(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            string[] words = name.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            string letters = words.Length > 1 ? $"{words[0][0]}{words[1][0]}" : words[0].Substring(0, words[0].Length > 1 ? 2 : 1);
            return letters.ToUpperInvariant();
        }
    }
}
