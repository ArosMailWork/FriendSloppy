// Local persistence of the own look: one versioned JSON value in PlayerPrefs. Slots are saved by name, items by id.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics
{
    public static class CosmeticSave
    {
        public const string PrefsKey = "cosmetics.look";
        private const int Version = 1;

        [Serializable]
        private class Data
        {
            public int version;
            public string color; // "RRGGBB"
            public List<Entry> items = new List<Entry>();
        }

        [Serializable]
        private class Entry
        {
            public string slot;
            public string id;
        }

        public static string ToJson(CosmeticLook look)
        {
            var data = new Data { version = Version, color = ColorUtility.ToHtmlStringRGB(look.color) };
            for (int i = 0; i < CosmeticLook.SlotCount; i++)
            {
                var slot = (CosmeticSlot)i;
                if (look.Get(slot) != "") data.items.Add(new Entry { slot = slot.ToString(), id = look.Get(slot) });
            }

            return JsonUtility.ToJson(data);
        }

        /// <summary>False for missing, broken or newer-version data. Ids are not validated here (see CosmeticCatalog.Sanitize).</summary>
        public static bool TryFromJson(string json, out CosmeticLook look)
        {
            look = default;
            if (string.IsNullOrEmpty(json)) return false;

            Data data;
            try { data = JsonUtility.FromJson<Data>(json); }
            catch (ArgumentException) { return false; }

            if (data == null || data.version != Version) return false;

            if (ColorUtility.TryParseHtmlString("#" + data.color, out Color color)) look.color = color;
            if (data.items != null)
                foreach (Entry e in data.items)
                    if (e != null && Enum.TryParse(e.slot, out CosmeticSlot slot) && Enum.IsDefined(typeof(CosmeticSlot), slot))
                        look = look.With(slot, e.id);
            return true;
        }

        public static bool TryLoad(out CosmeticLook look) => TryFromJson(PlayerPrefs.GetString(PrefsKey, ""), out look);

        public static void Save(CosmeticLook look)
        {
            PlayerPrefs.SetString(PrefsKey, ToJson(look));
            PlayerPrefs.Save();
        }
    }
}
