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
            // Hall: fireplace (north), sofas, coffee table, closed front door (south). Rug and chandelier: MansionDecor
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

            // Kitchen: counters, stove, island
            new Piece("Kitchen", "Counter", -15.45f, 17.6f, 0.9f, 0.9f, 3.2f, "#E8E2D0"),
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
            new Piece("Bedroom1", "Bed", -14.7f, 2f, 2.3f, 0.6f, 1.8f, "#D9C7E0"),
            new Piece("Bedroom1", "Headboard", -15.8f, 2f, 0.15f, 1.3f, 1.8f, Dark),
            new Piece("Bedroom1", "Nightstand", -15.5f, 3.6f, 0.7f, 0.65f, 0.7f, Oak),
            new Piece("Bedroom1", "Wardrobe", -11f, 0.45f, 2f, 2.3f, 0.7f, Dark),
            new Piece("Bedroom1", "Curtain", -15.86f, 4.8f, 0.08f, 2.2f, 1.6f, Curtain, 0.5f),

            // Bathroom
            new Piece("Bathroom", "Bathtub", -15f, 9.2f, 1.2f, 0.7f, 2.4f, "#FFFFFF"),
            new Piece("Bathroom", "Sink", -11f, 11.55f, 1.4f, 0.9f, 0.6f, "#FFFFFF"),
            new Piece("Bathroom", "Mirror panel", -11f, 11.86f, 1f, 1f, 0.06f, "#6F8C99", 1.2f),
            new Piece("Bathroom", "Toilet", -15.4f, 11.3f, 0.6f, 0.5f, 0.8f, "#FFFFFF"),

            // Bedroom2
            new Piece("Bedroom2", "Bed", 13.7f, 2f, 2.3f, 0.6f, 1.8f, "#E9C9A8"),
            new Piece("Bedroom2", "Headboard", 14.8f, 2f, 0.15f, 1.3f, 1.8f, Dark),
            new Piece("Bedroom2", "Nightstand", 14.5f, 3.6f, 0.7f, 0.65f, 0.7f, Oak),
            new Piece("Bedroom2", "Dresser", 10f, 0.45f, 1.8f, 1f, 0.7f, Oak),
            new Piece("Bedroom2", "Curtain", 14.86f, 4.8f, 0.08f, 2.2f, 1.6f, Curtain, 0.5f),

            // Trophy / music room: piano, trophy case
            new Piece("Trophy", "Piano body", 13.9f, 9f, 1.2f, 1.1f, 2f, "#141414"),
            new Piece("Trophy", "Piano keys", 13.15f, 9f, 0.3f, 0.75f, 1.8f, "#F4F0E6"),
            new Piece("Trophy", "Trophy case", 10f, 11.55f, 2f, 1.1f, 0.6f, Dark),
            new Piece("Trophy", "Pennant", 14.86f, 7.2f, 0.06f, 1f, 1.2f, "#9C1C2B", 1.6f),
            // Galleries and corridors: shallow things against the walls
            new Piece("WestGallery", "Cabinet", -18.65f, 4f, 0.4f, 1.2f, 2f, Dark),
            new Piece("WestGallery", "Bench", -18.65f, 17f, 0.4f, 0.5f, 1.8f, Oak),
            new Piece("WestGallery", "Dark window", -18.86f, 24f, 0.08f, 1.4f, 1.4f, Night, 0.9f),
            new Piece("EastGallery", "Cabinet", 17.65f, 4f, 0.4f, 1.2f, 2f, Dark),
            new Piece("EastGallery", "Bench", 15.35f, 20f, 0.4f, 0.5f, 1.8f, Oak),
            new Piece("EastGallery", "Dark window", 17.86f, 23f, 0.08f, 1.4f, 1.4f, Night, 0.9f),
            new Piece("NorthCorridor", "Bench", -13f, 27.65f, 1.8f, 0.5f, 0.45f, Oak),
            new Piece("NorthCorridor", "Console", -1f, 25.35f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("NorthCorridor", "Console", 11f, 27.65f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),

            // Ballroom: piano on the far wall, two small tables
            new Piece("Ballroom", "Grand piano", 0f, 39.3f, 2.6f, 1.1f, 1.2f, "#141414"),
            new Piece("Ballroom", "Ball table", -2.8f, 36f, 1f, 0.8f, 1f, Oak, 0f, PieceKind.Table),
            new Piece("Ballroom", "Ball table", 2.8f, 36f, 1f, 0.8f, 1f, Oak, 0f, PieceKind.Table),

            // Crypt: stone tombs
            new Piece("Crypt", "Tomb", -11.5f, 35.5f, 1.1f, 0.8f, 2.2f, Stone),
            new Piece("Crypt", "Tomb", -8f, 35.5f, 1.1f, 0.8f, 2.2f, Stone),
            new Piece("Crypt", "Altar", -10f, 37.4f, 2f, 1f, 0.8f, Stone),

            // Wine cellar: casks, a rack and a tasting table
            new Piece("WineCellar", "Cask", 10.35f, 30f, 0.9f, 1.2f, 0.9f, "#5A3820", 0f, PieceKind.Barrel),
            new Piece("WineCellar", "Cask", 10.35f, 31.1f, 0.9f, 1.2f, 0.9f, "#5A3820", 0f, PieceKind.Barrel),
            new Piece("WineCellar", "Cask", 10.35f, 32.2f, 0.9f, 1.2f, 0.9f, "#5A3820", 0f, PieceKind.Barrel),
            new Piece("WineCellar", "Wine rack", 7f, 37.55f, 4f, 1.2f, 0.6f, Oak),
            new Piece("WineCellar", "Tasting table", 6.5f, 30.5f, 1.2f, 0.8f, 1f, Oak, 0f, PieceKind.Table),

            // Upper corridors
            new Piece("UpperWest", "Bookcase", -18.6f, 3f, 0.5f, 2.4f, 3f, Oak, 0f, PieceKind.Shelf),
            new Piece("UpperWest", "Chest of drawers", -18.65f, 23f, 0.4f, 0.9f, 1.6f, Dark),
            new Piece("UpperEast", "Chest of drawers", 17.65f, 4f, 0.4f, 0.9f, 1.6f, Dark),
            new Piece("UpperEast", "Bench", 17.65f, 23f, 0.4f, 0.5f, 1.8f, Oak),
            new Piece("UpperHall", "Console", -8.5f, 14.65f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("UpperHall", "Console", 0f, 12.35f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("UpperHall", "Console", 8f, 14.65f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("UpperNorth", "Console", -9f, 27.65f, 1.4f, 0.8f, 0.45f, Dark, 0f, PieceKind.Table),
            new Piece("UpperNorth", "Bench", 9f, 27.65f, 1.8f, 0.5f, 0.45f, Oak),

            // Nursery
            new Piece("Nursery", "Crib", -15.2f, 17f, 1.2f, 0.7f, 1.8f, "#F4F0E6"),
            new Piece("Nursery", "Toy shelf", -15.6f, 23f, 0.5f, 1.2f, 2f, Oak, 0f, PieceKind.Shelf),
            new Piece("Nursery", "Play table", -13f, 19f, 1f, 0.5f, 1f, "#C7785A", 0f, PieceKind.Table),

            // Sewing room
            new Piece("Sewing", "Cutting table", -5.5f, 20f, 2.2f, 0.8f, 1.1f, Oak, 0f, PieceKind.Table),
            new Piece("Sewing", "Mannequin", -8.4f, 17f, 0.5f, 1.5f, 0.5f, "#D9C7A0"),
            new Piece("Sewing", "Cloth cabinet", -4f, 24.55f, 3f, 1.3f, 0.6f, Dark),

            // Landing: a folding screen breaks the line of sight
            new Piece("Landing", "Folding screen", 2.5f, 20.2f, 3f, 2.2f, 0.2f, "#5E2A2A"),
            new Piece("Landing", "Map table", 6.6f, 16.2f, 1.4f, 0.8f, 1f, Oak, 0f, PieceKind.Table),

            // Guest room
            new Piece("GuestRoom", "Bed", 13.8f, 17.2f, 2f, 0.6f, 1.8f, "#D8E2EE"),
            new Piece("GuestRoom", "Wardrobe", 14.5f, 23.2f, 0.7f, 2.3f, 1.8f, Dark),

            // Attic: stored things
            new Piece("Attic", "Old table", 0f, 21f, 1.6f, 0.8f, 0.9f, Dark, 0f, PieceKind.Table),
            new Piece("Attic", "Crate", -5f, 24.3f, 1.2f, 1.2f, 1.2f, "#7D6440"),
            new Piece("Attic", "Crate", -3.6f, 24.4f, 0.9f, 0.9f, 0.9f, "#8F744B"),
            new Piece("Attic", "Trunk", 4f, 24.4f, 1.6f, 0.7f, 0.8f, "#43291A"),
            new Piece("Attic", "Beam post", -2f, 19f, 0.3f, 3.2f, 0.3f, "#3B2418"),
            new Piece("Attic", "Beam post", 2f, 23f, 0.3f, 3.2f, 0.3f, "#3B2418"),
        };
    }
}
