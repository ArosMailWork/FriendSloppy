// The table of ping types. Add a type = add one id constant and one entry to All (reuse a PingShapes icon or write a new one).
// The id is what travels over the network, so never reuse or renumber an id.
using UnityEngine;

namespace FriendSloppy.Features.Ping
{
    public sealed class PingType
    {
        public byte Id;
        public string Label;              // shown in the wheel and above the marker
        public Color Color;
        public PingShapes.Shape Icon;     // drawn in code, see PingShapes
        public float Lifetime;            // seconds
        public bool InWheel;              // offered when the ping button is held (wheel order = table order, first on top, clockwise)
        public bool ShowsTargetName;      // the marker title is the name of the object/player aimed at instead of Label
    }

    public static class PingTypes
    {
        public const byte GoHere = 0;
        public const byte Danger = 1;
        public const byte Item = 2;
        public const byte Interact = 3;
        public const byte Player = 4;
        public const byte Help = 5;

        public static readonly PingType[] All =
        {
            new PingType { Id = GoHere, Label = "Go here", Color = new Color(0.25f, 0.65f, 1f), Icon = PingShapes.Chevron, Lifetime = 8f, InWheel = true },
            new PingType { Id = Danger, Label = "Danger", Color = new Color(1f, 0.25f, 0.2f), Icon = PingShapes.Exclamation, Lifetime = 8f, InWheel = true },
            new PingType { Id = Item, Label = "Pick this up", Color = new Color(1f, 0.75f, 0.15f), Icon = PingShapes.Box, Lifetime = 15f, InWheel = true, ShowsTargetName = true },
            new PingType { Id = Interact, Label = "Use this", Color = new Color(0.65f, 0.45f, 1f), Icon = PingShapes.Ring, Lifetime = 10f, ShowsTargetName = true },
            new PingType { Id = Player, Label = "Player", Color = new Color(0.3f, 0.85f, 0.45f), Icon = PingShapes.Person, Lifetime = 6f, ShowsTargetName = true },
            new PingType { Id = Help, Label = "Need help", Color = new Color(1f, 0.45f, 0.75f), Icon = PingShapes.Plus, Lifetime = 10f, InWheel = true },
        };

        /// <summary>Null for an unknown id (the server rejects those).</summary>
        public static PingType Get(byte id)
        {
            foreach (PingType type in All)
            {
                if (type.Id == id) return type;
            }

            return null;
        }
    }
}
