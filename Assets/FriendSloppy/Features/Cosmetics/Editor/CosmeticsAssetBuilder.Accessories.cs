// Placeholder necklaces, shoes and hand items added on top of those in CosmeticsAssetBuilder.cs (spaces: see there).
using FriendSloppy.Features.Cosmetics;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics.Editor
{
    public static partial class CosmeticsAssetBuilder
    {
        private static void MoreNecklaces(CosmeticCatalog c)
        {
            Neck(c, "necklace.bowtie", "Bow Tie", t =>
            {
                Disc(t, new Vector3(0f, 0.17f, 0f), 0.835f, 0.025f, Black);
                Sides(s =>
                {
                    for (int i = 1; i <= 3; i++) // three slices growing outwards make the triangle
                        Box(t, new Vector3(s * 0.048f * i, 0.17f, 0.432f - 0.014f * i), new Vector3(0.05f, 0.045f * i + 0.01f, 0.035f),
                            Red, new Vector3(0f, s * 6f * i, 0f));
                });
                Ball(t, new Vector3(0f, 0.17f, 0.43f), Vector3.one * 0.06f, Black);
            });
            Neck(c, "necklace.lei", "Flower Lei", t => Beads(t, 22, 0.12f, Pink, Yellow, White, Orange));
            Neck(c, "necklace.cowbell", "Cowbell", t =>
            {
                Disc(t, new Vector3(0f, 0.18f, 0f), 0.85f, 0.06f, Brown);
                Cone(t, new Vector3(0f, 0f, 0.47f), 0.15f, 0.19f, 0.1f, 4, Gold);
                Ball(t, new Vector3(0f, -0.005f, 0.47f), Vector3.one * 0.06f, Charcoal);
            });
            Neck(c, "necklace.medal", "Winner Medal", t =>
            {
                Sides(s => Box(t, new Vector3(s * 0.085f, 0.165f, 0.415f), new Vector3(0.065f, 0.26f, 0.02f), Denim,
                    new Vector3(0f, s * 12f, -s * 40f)));
                var facing = new Vector3(90f, 0f, 0f);
                Disc(t, new Vector3(0f, 0.035f, 0.43f), 0.19f, 0.035f, Gold, facing);
                Disc(t, new Vector3(0f, 0.035f, 0.446f), 0.1f, 0.012f, Orange, facing);
            });
        }

        private static void MoreShoes(CosmeticCatalog c)
        {
            Shoe(c, "shoes.flippers", "Flippers", t => Pair(x =>
            {
                float yaw = Mathf.Sign(x) * 18f;
                Ball(t, new Vector3(x, -0.33f, 0.16f), new Vector3(0.21f, 0.13f, 0.28f), Teal);
                Ball(t, new Vector3(x * 1.4f, -0.378f, 0.36f), new Vector3(0.18f, 0.035f, 0.34f), Teal, new Vector3(0f, yaw, 0f));
                Box(t, new Vector3(x * 1.65f, -0.378f, 0.5f), new Vector3(0.24f, 0.025f, 0.11f), Teal, new Vector3(0f, yaw, 0f));
            }));
            Shoe(c, "shoes.skates", "Roller Skates", t => Pair(x =>
            {
                Ball(t, new Vector3(x, -0.27f, 0.18f), new Vector3(0.22f, 0.15f, 0.36f), White);
                Disc(t, new Vector3(x * 1.2f, -0.22f, 0.13f), 0.18f, 0.14f, White);
                Box(t, new Vector3(x, -0.34f, 0.19f), new Vector3(0.12f, 0.025f, 0.34f), Silver);
                foreach (float z in new[] { 0.07f, 0.31f })
                    Disc(t, new Vector3(x, -0.36f, z), 0.08f, 0.17f, Red, new Vector3(0f, 0f, 90f));
            }));
            Shoe(c, "shoes.bunny", "Bunny Slippers", t => Pair(x =>
            {
                Ball(t, new Vector3(x, -0.31f, 0.2f), new Vector3(0.28f, 0.18f, 0.38f), White);
                Ball(t, new Vector3(x, -0.3f, 0.39f), Vector3.one * 0.05f, Pink);
                Sides(s =>
                {
                    Ball(t, new Vector3(x + s * 0.055f, -0.26f, 0.36f), Vector3.one * 0.032f, Black);
                    Ball(t, new Vector3(x + s * 0.065f, -0.17f, 0.27f), new Vector3(0.065f, 0.19f, 0.04f), Pink,
                        new Vector3(-20f, 0f, -s * 18f));
                });
            }));
            Shoe(c, "shoes.elf", "Elf Shoes", t => Pair(x =>
            {
                Ball(t, new Vector3(x, -0.32f, 0.18f), new Vector3(0.22f, 0.15f, 0.36f), Green);
                Disc(t, new Vector3(x * 1.2f, -0.26f, 0.12f), 0.2f, 0.07f, Red);
                Ball(t, new Vector3(x, -0.32f, 0.37f), Vector3.one * 0.11f, Green);
                Ball(t, new Vector3(x, -0.28f, 0.44f), Vector3.one * 0.085f, Green);
                Ball(t, new Vector3(x, -0.215f, 0.46f), Vector3.one * 0.065f, Green);
                Ball(t, new Vector3(x, -0.165f, 0.43f), Vector3.one * 0.065f, Gold);
            }));
            Shoe(c, "shoes.skis", "Skis", t => Pair(x =>
            {
                Ball(t, new Vector3(x, -0.31f, 0.18f), new Vector3(0.2f, 0.14f, 0.32f), Charcoal);
                Box(t, new Vector3(x, -0.385f, 0.15f), new Vector3(0.13f, 0.025f, 0.95f), Orange);
                Box(t, new Vector3(x, -0.35f, 0.68f), new Vector3(0.13f, 0.025f, 0.15f), Orange, new Vector3(-32f, 0f, 0f));
            }));
        }

        private static void MoreHandItems(CosmeticCatalog c)
        {
            Hand(c, "hands.watch", "Wristwatch", t =>
            {
                WristRing(t, -0.095f, 0.085f, 0.024f, Charcoal, Charcoal);
                Disc(t, new Vector3(0f, 0.097f, -0.095f), 0.085f, 0.022f, Silver);
                Disc(t, new Vector3(0f, 0.11f, -0.095f), 0.062f, 0.006f, White);
                Box(t, new Vector3(0f, 0.114f, -0.082f), new Vector3(0.006f, 0.004f, 0.028f), Black);
            });
            Hand(c, "hands.spikes", "Spiked Bands", t =>
            {
                WristRing(t, -0.095f, 0.085f, 0.033f, Black, Black);
                for (int i = 0; i < 8; i++)
                {
                    Quaternion turn = Quaternion.Euler(0f, 0f, i * 45f);
                    Ball(t, turn * new Vector3(0f, 0.11f, -0.095f), new Vector3(0.018f, 0.052f, 0.018f), Silver,
                        new Vector3(0f, 0f, i * 45f));
                }
            });
        }

        private static void Neck(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Necklace, CosmeticAnchor.Body, parts);

        private static void Shoe(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Shoes, CosmeticAnchor.Body, parts);

        private static void Hand(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Hands, CosmeticAnchor.Hands, parts);
    }
}
