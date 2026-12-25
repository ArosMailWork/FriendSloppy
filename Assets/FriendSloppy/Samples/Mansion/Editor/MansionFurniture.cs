// Static furniture as plain data. Add a piece: one row. x/z = centre (world metres), size = width, height, depth,
// lift = height of its underside above the room floor. Props and markers rest on top of whatever row is under them.
namespace FriendSloppy.Samples.Mansion.Editor
{
    public sealed class Piece
    {
        public readonly string Room, Name, Color;
        public readonly float X, Z, W, H, D, Lift;
        public readonly PieceKind Kind;

        public Piece(string room, string name, float x, float z, float w, float h, float d, string color,
            float lift = 0f, PieceKind kind = PieceKind.Box)
        {
            Room = room; Name = name; X = x; Z = z; W = w; H = h; D = d; Color = color; Lift = lift; Kind = kind;
        }

        public float Bottom => MansionLayout.Find(Room).BaseY + Lift;
        public float Top => Bottom + H;
    }

    public enum PieceKind
    {
        Box,       // one solid block
        Table,     // top plate on four legs
        Shelf,     // block with rows of coloured book spines on its long faces
        Barrel,    // upright cylinder
        Decor,     // flat decoration without a collider
    }

    public static class MansionFurniture
    {
        private const string Oak = "#6E4527", Dark = "#3B2418", Stone = "#8B857C", Curtain = "#4A0F1C", Night = "#0B0E1A";

        public static readonly Piece[] Pieces =
        {
            // Hall: fireplace (north), sofas, coffee table, closed front door (south), chandelier
            new Piece("Hall", "Fireplace", 0f, 11.55f, 3.2f, 1.3f, 0.7f, Stone),
            new Piece("Hall", "Fire", 0f, 11.15f, 1.4f, 0.7f, 0.1f, "#FF7A1A", 0.1f),
            new Piece("Hall", "Chimney", 0f, 11.7f, 1.8f, 5.4f, 0.4f, Stone, 1.3f),
            new Piece("Hall", "Front door", 0f, 0.15f, 2.2f, 2.7f, 0.1f, Dark),
            new Piece("Hall", "Sofa seat", -1.9f, 7.6f, 0.9f, 0.45f, 2.4f, "#A8433D"),
            new Piece("Hall", "Sofa back", -2.45f, 7.6f, 0.2f, 1f, 2.4f, "#A8433D"),
            new Piece("Hall", "Sofa seat", 1.9f, 7.6f, 0.9f, 0.45f, 2.4f, "#A8433D"),
            new Piece("Hall", "Sofa back", 2.45f, 7.6f, 0.2f, 1f, 2.4f, "#A8433D"),
            new Piece("Hall", "Coffee table", 0f, 7.6f, 1.4f, 0.45f, 0.9f, Oak, 0f, PieceKind.Table),
            new Piece("Hall", "Side table", -6.4f, 2f, 0.7f, 0.75f, 1.4f, Oak, 0f, PieceKind.Table),
            new Piece("Hall", "Chandelier chain", 0f, 6f, 0.08f, 1.6f, 0.08f, "#2A2A2A", 5.1f),
            new Piece("Hall", "Chandelier", 0f, 6f, 1.6f, 0.2f, 1.6f, "#D9A62E", 4.9f),
            new Piece("Hall", "Rug", 0f, 7.6f, 5.6f, 0.02f, 3.6f, "#5C1F28", 0f, PieceKind.Decor),

            // Dining: long table, chairs, sideboard, curtain
            new Piece("Dining", "Long table", -11.5f, 6f, 1.6f, 0.8f, 6f, Oak, 0f, PieceKind.Table),
            new Piece("Dining", "Chair", -12.8f, 4f, 0.55f, 0.5f, 0.55f, Dark),
            new Piece("Dining", "Chair", -12.8f, 6f, 0.55f, 0.5f, 0.55f, Dark),
            new Piece("Dining", "Chair", -12.8f, 8f, 0.55f, 0.5f, 0.55f, Dark),
            new Piece("Dining", "Chair", -10.2f, 4f, 0.55f, 0.5f, 0.55f, Dark),
            new Piece("Dining", "Chair", -10.2f, 8f, 0.55f, 0.5f, 0.55f, Dark),
            new Piece("Dining", "Sideboard", -15.5f, 6f, 0.8f, 0.9f, 3f, Dark),
            new Piece("Dining", "Curtain", -15.86f, 2f, 0.08f, 2.4f, 2f, Curtain, 0.4f),
            new Piece("Dining", "Curtain", -15.86f, 10f, 0.08f, 2.4f, 2f, Curtain, 0.4f),

            // Library: bookshelves, desk, reading table
            new Piece("Library", "Bookshelf", 14.6f, 3f, 0.6f, 2.6f, 4f, Oak, 0f, PieceKind.Shelf),
            new Piece("Library", "Bookshelf", 14.6f, 9f, 0.6f, 2.6f, 4f, Oak, 0f, PieceKind.Shelf),
            new Piece("Library", "Bookshelf", 10.5f, 0.4f, 4f, 2.6f, 0.6f, Oak, 0f, PieceKind.Shelf),
            new Piece("Library", "Desk", 12.4f, 8.5f, 1.8f, 0.8f, 0.9f, Dark, 0f, PieceKind.Table),
            new Piece("Library", "Reading table", 9.8f, 3f, 1f, 0.6f, 1f, Oak, 0f, PieceKind.Table),

            // Corridor: narrow consoles and dark windows
            new Piece("Corridor", "Console", -8.5f, 14.65f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("Corridor", "Console", 8f, 14.65f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("Corridor", "Dark window", -15.86f, 13.5f, 0.08f, 1.4f, 1.4f, Night, 0.9f),
            new Piece("Corridor", "Dark window", 14.86f, 13.5f, 0.08f, 1.4f, 1.4f, Night, 0.9f),

            // Kitchen: counters, stove, island
            new Piece("Kitchen", "Counter", -15.45f, 19f, 0.9f, 0.9f, 6f, "#E8E2D0"),
            new Piece("Kitchen", "Counter", -11f, 22.45f, 6f, 0.9f, 0.9f, "#E8E2D0"),
            new Piece("Kitchen", "Stove", -7.2f, 22.4f, 1.2f, 1f, 1f, "#2B2B2E"),
            new Piece("Kitchen", "Island", -11.5f, 18.8f, 2.4f, 0.9f, 1.2f, Oak),
            new Piece("Kitchen", "Fridge", -6.6f, 20f, 0.9f, 2.1f, 0.9f, "#C9D3D6"),

            // Laundry: washers, shelves, folding table
            new Piece("Laundry", "Washer", 8.4f, 16.5f, 0.9f, 1f, 0.9f, "#F2F2F2"),
            new Piece("Laundry", "Washer", 8.4f, 17.6f, 0.9f, 1f, 0.9f, "#F2F2F2"),
            new Piece("Laundry", "Shelf", 5f, 21.55f, 4f, 1.2f, 0.6f, Oak),
            new Piece("Laundry", "Folding table", 2f, 19f, 0.9f, 0.8f, 2f, Oak, 0f, PieceKind.Table),

            // Cellar corridor
            new Piece("CellarCorridor", "Crate", 7.3f, 26f, 1f, 0.8f, 1f, "#7D6440"),

            // Cellar: 10 x 10, everything along the walls; the middle stays empty for the magic circle
            new Piece("Cellar", "Shelf", -5.55f, 33f, 0.6f, 1.2f, 4f, Oak),
            new Piece("Cellar", "Shelf", -1f, 37.55f, 4f, 1.2f, 0.6f, Oak),
            new Piece("Cellar", "Crate", 3.2f, 37.2f, 1.2f, 1.2f, 1.2f, "#7D6440"),
            new Piece("Cellar", "Crate", 3.3f, 35.8f, 0.9f, 0.9f, 0.9f, "#8F744B"),
            new Piece("Cellar", "Crate", -5.2f, 37.2f, 1.2f, 1.2f, 1.2f, "#7D6440"),
            new Piece("Cellar", "Barrel", 3.3f, 30f, 0.9f, 1.2f, 0.9f, "#5A3820", 0f, PieceKind.Barrel),
            new Piece("Cellar", "Barrel", 3.3f, 31.1f, 0.9f, 1.2f, 0.9f, "#5A3820", 0f, PieceKind.Barrel),

            // Bedroom1
            new Piece("Bedroom1", "Bed", -12.7f, 2f, 2.3f, 0.6f, 1.8f, "#D9C7E0"),
            new Piece("Bedroom1", "Headboard", -13.8f, 2f, 0.15f, 1.3f, 1.8f, Dark),
            new Piece("Bedroom1", "Nightstand", -13.5f, 3.6f, 0.7f, 0.65f, 0.7f, Oak),
            new Piece("Bedroom1", "Wardrobe", -9f, 0.45f, 2f, 2.3f, 0.7f, Dark),
            new Piece("Bedroom1", "Curtain", -13.86f, 4.8f, 0.08f, 2.2f, 1.6f, Curtain, 0.5f),

            // Bathroom
            new Piece("Bathroom", "Bathtub", -13f, 9f, 1.2f, 0.7f, 2.4f, "#FFFFFF"),
            new Piece("Bathroom", "Sink", -9f, 11.55f, 1.4f, 0.9f, 0.6f, "#FFFFFF"),
            new Piece("Bathroom", "Mirror panel", -9f, 11.86f, 1f, 1f, 0.06f, "#6F8C99", 1.2f),
            new Piece("Bathroom", "Toilet", -13.4f, 11.3f, 0.6f, 0.5f, 0.8f, "#FFFFFF"),

            // Bedroom2
            new Piece("Bedroom2", "Bed", 12.7f, 2f, 2.3f, 0.6f, 1.8f, "#E9C9A8"),
            new Piece("Bedroom2", "Headboard", 13.8f, 2f, 0.15f, 1.3f, 1.8f, Dark),
            new Piece("Bedroom2", "Nightstand", 13.5f, 3.6f, 0.7f, 0.65f, 0.7f, Oak),
            new Piece("Bedroom2", "Dresser", 9f, 0.45f, 1.8f, 1f, 0.7f, Oak),
            new Piece("Bedroom2", "Curtain", 13.86f, 4.8f, 0.08f, 2.2f, 1.6f, Curtain, 0.5f),

            // Trophy / music room: piano, trophy case
            new Piece("Trophy", "Piano body", 12.9f, 9f, 1.2f, 1.1f, 2f, "#141414"),
            new Piece("Trophy", "Piano keys", 12.15f, 9f, 0.3f, 0.75f, 1.8f, "#F4F0E6"),
            new Piece("Trophy", "Trophy case", 9f, 11.55f, 2f, 1.1f, 0.6f, Dark),
            new Piece("Trophy", "Pennant", 13.86f, 7.2f, 0.06f, 1f, 1.2f, "#9C1C2B", 1.6f),
        };
    }
}
