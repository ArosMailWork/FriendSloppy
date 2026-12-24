// Placeholder clothes added on top of the three in CosmeticsAssetBuilder.cs (body space, see there).
using FriendSloppy.Features.Cosmetics;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics.Editor
{
    public static partial class CosmeticsAssetBuilder
    {
        private static void MoreClothes(CosmeticCatalog c)
        {
            Outfit(c, "clothes.tutu", "Tutu", t =>
            {
                Disc(t, new Vector3(0f, -0.02f, 0f), 0.83f, 0.14f, Pink);
                Disc(t, new Vector3(0f, -0.1f, 0f), 1.1f, 0.03f, LightPink);
                Disc(t, new Vector3(0f, -0.14f, 0f), 1.0f, 0.03f, Pink);
                Ring(t, new Vector3(0f, -0.1f, 0f), 0.55f, 30, 0.085f, LightPink);
            });
            Outfit(c, "clothes.cape", "Hero Cape", t =>
            {
                Disc(t, new Vector3(0f, 0.22f, 0f), 0.83f, 0.05f, Red);
                Box(t, new Vector3(0f, -0.04f, -0.46f), new Vector3(0.66f, 0.62f, 0.03f), Red, new Vector3(12f, 0f, 0f));
                Sides(s => Box(t, new Vector3(s * 0.33f, -0.05f, -0.4f), new Vector3(0.2f, 0.58f, 0.03f), Red,
                    new Vector3(12f, -s * 35f, 0f)));
                Sides(s => Ball(t, new Vector3(s * 0.11f, 0.22f, 0.4f), Vector3.one * 0.08f, Gold));
            });
            Outfit(c, "clothes.armor", "Knight Armor", t =>
            {
                Disc(t, new Vector3(0f, 0.02f, 0f), 0.84f, 0.28f, Silver);
                Ball(t, new Vector3(0f, 0.07f, 0.36f), new Vector3(0.44f, 0.3f, 0.18f), Silver);
                Box(t, new Vector3(0f, 0.07f, 0.45f), new Vector3(0.03f, 0.16f, 0.02f), Gold);
                Sides(s => Ball(t, new Vector3(s * 0.41f, 0.2f, 0f), new Vector3(0.26f, 0.2f, 0.34f), Silver));
                Disc(t, new Vector3(0f, -0.13f, 0f), 0.85f, 0.06f, Gold);
            });
            Outfit(c, "clothes.barrel", "Barrel", t =>
            {
                Disc(t, new Vector3(0f, -0.03f, 0f), 0.91f, 0.38f, Tan);
                Disc(t, new Vector3(0f, -0.03f, 0f), 0.97f, 0.18f, Tan);
                Disc(t, new Vector3(0f, 0.13f, 0f), 0.93f, 0.04f, Charcoal);
                Disc(t, new Vector3(0f, -0.19f, 0f), 0.93f, 0.04f, Charcoal);
                Sides(s => Box(t, new Vector3(s * 0.2f, 0.22f, 0.36f), new Vector3(0.05f, 0.14f, 0.03f), Brown,
                    new Vector3(0f, s * 28f, 0f)));
            });
            Outfit(c, "clothes.duckring", "Duck Float", t =>
            {
                Ring(t, new Vector3(0f, -0.06f, 0f), 0.48f, 28, 0.21f, Yellow);
                Ball(t, new Vector3(0f, 0.08f, 0.54f), new Vector3(0.13f, 0.18f, 0.13f), Yellow);
                Ball(t, new Vector3(0f, 0.17f, 0.57f), Vector3.one * 0.18f, Yellow);
                Ball(t, new Vector3(0f, 0.15f, 0.67f), new Vector3(0.11f, 0.045f, 0.09f), Orange);
                Sides(s => Ball(t, new Vector3(s * 0.055f, 0.2f, 0.64f), Vector3.one * 0.032f, Black));
            });
            Outfit(c, "clothes.hula", "Grass Skirt", t =>
            {
                for (int i = 0; i < 30; i++)
                {
                    float a = i * 12f;
                    Box(t, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.14f, 0.44f), new Vector3(0.05f, 0.3f, 0.015f),
                        i % 2 == 0 ? Green : DarkGreen, new Vector3(-12f, a, 0f));
                }

                Disc(t, new Vector3(0f, 0f, 0f), 0.86f, 0.055f, Brown);
                for (int i = -2; i <= 2; i++)
                    Ball(t, Quaternion.Euler(0f, i * 28f, 0f) * new Vector3(0f, 0f, 0.44f), Vector3.one * 0.075f,
                        i % 2 == 0 ? Pink : Yellow);
            });
            Outfit(c, "clothes.bee", "Bee Costume", t =>
            {
                Disc(t, new Vector3(0f, -0.01f, 0f), 0.83f, 0.4f, Yellow);
                Disc(t, new Vector3(0f, -0.1f, 0f), 0.84f, 0.08f, Black);
                Disc(t, new Vector3(0f, 0.08f, 0f), 0.84f, 0.08f, Black);
                Sides(s => Ball(t, new Vector3(s * 0.38f, 0.22f, -0.42f), new Vector3(0.46f, 0.27f, 0.04f), White,
                    new Vector3(0f, s * 20f, s * 30f)));
                Ball(t, new Vector3(0f, -0.12f, -0.42f), Vector3.one * 0.14f, Black);
                Ball(t, new Vector3(0f, -0.13f, -0.5f), Vector3.one * 0.08f, Black);
                Ball(t, new Vector3(0f, -0.14f, -0.55f), Vector3.one * 0.04f, Black);
            });
            Outfit(c, "clothes.apron", "Apron", t =>
            {
                Wrap(t, 0.09f, 0.2f, 0.3f, 0.41f, White);  // bib
                Wrap(t, -0.1f, 0.2f, 0.42f, 0.41f, White);  // skirt
                Disc(t, new Vector3(0f, -0.005f, 0f), 0.825f, 0.04f, Red);
                Wrap(t, -0.09f, 0.1f, 0.2f, 0.425f, Red);  // pocket
                Sides(s => Box(t, new Vector3(s * 0.15f, 0.22f, 0.38f), new Vector3(0.035f, 0.11f, 0.03f), Red,
                    new Vector3(0f, s * 22f, 0f)));
            });
            Outfit(c, "clothes.jetpack", "Jetpack", t =>
            {
                Sides(s =>
                {
                    float x = s * 0.15f;
                    Disc(t, new Vector3(x, 0.05f, -0.5f), 0.23f, 0.38f, Silver);
                    Ball(t, new Vector3(x, 0.24f, -0.5f), new Vector3(0.23f, 0.15f, 0.23f), Red);
                    Disc(t, new Vector3(x, -0.16f, -0.5f), 0.14f, 0.06f, Charcoal);
                    Ball(t, new Vector3(x, -0.24f, -0.5f), new Vector3(0.13f, 0.17f, 0.13f), Orange);
                    Ball(t, new Vector3(x, -0.31f, -0.5f), new Vector3(0.07f, 0.12f, 0.07f), Yellow);
                    Box(t, new Vector3(s * 0.2f, 0.09f, 0.36f), new Vector3(0.07f, 0.34f, 0.03f), Charcoal,
                        new Vector3(0f, s * 29f, 0f));
                });
                Disc(t, new Vector3(0f, -0.09f, 0f), 0.825f, 0.06f, Charcoal);
            });
        }

        // A panel bent around the front of the body (narrow strips), so wide cloth does not stick out at its edges.
        private static void Wrap(Transform t, float y, float height, float width, float radius, Color color)
        {
            const int strips = 5;
            float step = width / strips / radius * Mathf.Rad2Deg;
            for (int i = 0; i < strips; i++)
            {
                float yaw = (i - (strips - 1) * 0.5f) * step;
                Box(t, Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, y, radius),
                    new Vector3(width / strips + 0.006f, height, 0.025f), color, new Vector3(0f, yaw, 0f));
            }
        }

        private static void Outfit(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Clothes, CosmeticAnchor.Body, parts);
    }
}
