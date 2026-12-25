// Magic objects of the mansion as data: stones in ungated rooms, a scanner gate in every doorway of the gated rooms.
// The scene builder calls Build once, after the NetworkManager exists.
using FriendSloppy.Features.MagicStones.Editor;
using Mirror;
using UnityEngine;

namespace FriendSloppy.Samples.Mansion.Editor
{
    public static class MansionMagic
    {
        private const float StoneLift = 0.12f; // above the furniture it lies on (m)

        // Rooms with valuables: every doorway into them gets a gate.
        private static readonly string[] GatedRooms = { "Library", "Trophy" };

        // room, x, z (on the furniture there); never a gated room or one next to the Hall
        private static readonly (string room, float x, float z)[] SwapStones =
        {
            ("Attic", -0.6f, 21f),       // old table
            ("Kitchen", -10.8f, 18.8f), // island
        };

        private static readonly (string room, float x, float z) Hypnosis = ("Crypt", -10.6f, 37.4f); // altar

        public static void Build(NetworkManager network = null)
        {
            foreach ((string room, float x, float z) in SwapStones)
                MagicStonesBuilder.AddSwapStone(Spot(room, x, z), network);
            MagicStonesBuilder.AddHypnosisStone(Spot(Hypnosis.room, Hypnosis.x, Hypnosis.z), network);

            Transform gates = new GameObject("ScannerGates").transform;
            foreach (Door door in MansionLayout.Doors)
            foreach (string gated in GatedRooms)
            {
                if (door.A != gated && door.B != gated) continue;

                Room inside = MansionLayout.Find(gated);
                Room outside = MansionLayout.Find(door.A == gated ? door.B : door.A);
                MansionLayout.SharedEdge(inside, outside, out bool alongX, out float line, out _, out _);
                float y = door.Level * MansionLayout.LevelHeight;
                Vector3 at = alongX ? new Vector3(door.At, y, line) : new Vector3(line, y, door.At);
                Vector3 outward = alongX
                    ? (outside.Z0 >= line ? Vector3.forward : Vector3.back)
                    : (outside.X0 >= line ? Vector3.right : Vector3.left);
                MagicStonesBuilder.AddScannerGate(at, Quaternion.LookRotation(outward), door.Width, MansionLayout.DoorHeight, gates);
            }
        }

        private static Vector3 Spot(string room, float x, float z) =>
            new Vector3(x, MansionGeometry.SurfaceY(room, x, z) + StoneLift, z);
    }
}
