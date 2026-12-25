// The list of maps the group can travel to. Add a map = add one entry to the asset (and its scene to Build Settings).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace FriendSloppy.Features.Expedition
{
    [CreateAssetMenu(fileName = "MapCatalog", menuName = "FriendSloppy/Map Catalog")]
    public class MapCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public string id;          // stable key for other modules
            public string displayName; // shown on the board
            [TextArea] public string description; // one or two lines on the board
            public string scene;       // scene path or name, must be in Build Settings
            public int baseQuota;      // mana quota at quota level 0
        }

        public List<Entry> maps = new List<Entry>
        {
            new Entry
            {
                id = "Mansion", displayName = "Biệt thự", description = "An old mansion full of mana. Bring it home.",
                scene = "Assets/FriendSloppy/Samples/Mansion/Generated/Mansion.unity", baseQuota = 100
            }
        };
    }
}
