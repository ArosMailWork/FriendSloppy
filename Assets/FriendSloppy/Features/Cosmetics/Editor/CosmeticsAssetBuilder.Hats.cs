// Placeholder hats added on top of the three in CosmeticsAssetBuilder.cs (head space, see there).
using FriendSloppy.Features.Cosmetics;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics.Editor
{
    public static partial class CosmeticsAssetBuilder
    {
        private static void MoreHats(CosmeticCatalog c)
        {
            Hat(c, "hat.wizard", "Wizard Hat", t =>
            {
                Disc(t, new Vector3(0f, 0.33f, 0f), 0.72f, 0.03f, Purple);
                Cone(t, new Vector3(0f, 0.33f, 0f), 0.48f, 0.46f, 0.04f, 8, Purple);
                Disc(t, new Vector3(0f, 0.41f, 0f), 0.42f, 0.05f, Gold);
                Ball(t, new Vector3(0.05f, 0.5f, 0.15f), Vector3.one * 0.06f, Gold);
                Ball(t, new Vector3(-0.07f, 0.61f, 0.09f), Vector3.one * 0.045f, Gold);
            });
            Hat(c, "hat.cowboy", "Cowboy Hat", t =>
            {
                Disc(t, new Vector3(0f, 0.33f, 0f), 0.68f, 0.035f, Tan);
                Sides(s => Box(t, new Vector3(s * 0.36f, 0.37f, 0f), new Vector3(0.15f, 0.035f, 0.42f), Tan,
                    new Vector3(0f, 0f, s * 35f)));
                Disc(t, new Vector3(0f, 0.43f, 0f), 0.42f, 0.18f, Tan);
                Sides(s => Ball(t, new Vector3(s * 0.09f, 0.52f, 0f), new Vector3(0.22f, 0.1f, 0.38f), Tan));
                Disc(t, new Vector3(0f, 0.37f, 0f), 0.43f, 0.05f, Brown);
            });
            Hat(c, "hat.viking", "Viking Helmet", t =>
            {
                Ball(t, new Vector3(0f, 0.28f, 0f), new Vector3(0.62f, 0.36f, 0.62f), Silver);
                Disc(t, new Vector3(0f, 0.27f, 0f), 0.64f, 0.05f, Brown);
                Sides(s =>
                {
                    Ball(t, new Vector3(s * 0.33f, 0.33f, 0f), Vector3.one * 0.13f, Ivory);
                    Ball(t, new Vector3(s * 0.4f, 0.38f, 0f), Vector3.one * 0.11f, Ivory);
                    Ball(t, new Vector3(s * 0.44f, 0.45f, 0f), Vector3.one * 0.085f, Ivory);
                    Ball(t, new Vector3(s * 0.45f, 0.52f, 0f), Vector3.one * 0.06f, Ivory);
                });
            });
            Hat(c, "hat.propeller", "Propeller Cap", t =>
            {
                Ball(t, new Vector3(0f, 0.3f, 0f), new Vector3(0.6f, 0.3f, 0.6f), Denim);
                Disc(t, new Vector3(0f, 0.3f, 0f), 0.62f, 0.05f, Yellow);
                Disc(t, new Vector3(0f, 0.49f, 0f), 0.035f, 0.11f, Silver);
                Ball(t, new Vector3(-0.16f, 0.55f, 0f), new Vector3(0.3f, 0.025f, 0.1f), Red, new Vector3(20f, 0f, 0f));
                Ball(t, new Vector3(0.16f, 0.55f, 0f), new Vector3(0.3f, 0.025f, 0.1f), Green, new Vector3(-20f, 0f, 0f));
                Ball(t, new Vector3(0f, 0.56f, 0f), Vector3.one * 0.06f, Yellow);
            });
            Hat(c, "hat.chef", "Chef Hat", t =>
            {
                Disc(t, new Vector3(0f, 0.42f, 0f), 0.46f, 0.18f, White);
                Ball(t, new Vector3(0f, 0.57f, 0f), new Vector3(0.48f, 0.24f, 0.48f), White);
                Ring(t, new Vector3(0f, 0.56f, 0f), 0.18f, 6, 0.22f, White);
            });
            Hat(c, "hat.party", "Party Cone", t =>
            {
                Cone(t, new Vector3(0f, 0.35f, 0f), 0.4f, 0.36f, 0.02f, 8, Pink);
                Ball(t, new Vector3(0f, 0.77f, 0f), Vector3.one * 0.09f, Yellow);
                Ball(t, new Vector3(0f, 0.45f, 0.14f), Vector3.one * 0.055f, Yellow);
                Ball(t, new Vector3(-0.1f, 0.54f, 0.06f), Vector3.one * 0.05f, Teal);
                Ball(t, new Vector3(0.11f, 0.49f, 0.07f), Vector3.one * 0.05f, White);
            });
            Hat(c, "hat.bunny", "Bunny Ears", t =>
            {
                for (int i = -10; i <= 10; i++) // headband over the top of the head
                    Ball(t, Quaternion.Euler(0f, 0f, i * 6f) * new Vector3(0f, 0.41f, 0f), Vector3.one * 0.05f, Pink);
                Sides(s =>
                {
                    var tilt = new Vector3(0f, 0f, -s * 12f);
                    Ball(t, new Vector3(s * 0.14f, 0.6f, 0f), new Vector3(0.13f, 0.42f, 0.07f), White, tilt);
                    Ball(t, new Vector3(s * 0.14f, 0.6f, 0.03f), new Vector3(0.065f, 0.3f, 0.03f), Pink, tilt);
                });
            });
            Hat(c, "hat.halo", "Halo", t => Ring(t, new Vector3(0f, 0.55f, 0f), 0.23f, 36, 0.055f, Gold)); // floats on purpose
            Hat(c, "hat.cone", "Traffic Cone", t =>
            {
                Box(t, new Vector3(0f, 0.385f, 0f), new Vector3(0.52f, 0.06f, 0.52f), Orange);
                Cone(t, new Vector3(0f, 0.41f, 0f), 0.44f, 0.34f, 0.08f, 8, Orange);
                Disc(t, new Vector3(0f, 0.58f, 0f), 0.28f, 0.08f, White);
            });
            Hat(c, "hat.pan", "Frying Pan", t =>
            {
                Disc(t, new Vector3(0f, 0.39f, 0f), 0.56f, 0.11f, Charcoal);
                Disc(t, new Vector3(0f, 0.447f, 0f), 0.44f, 0.012f, Black);
                Box(t, new Vector3(0.44f, 0.38f, 0f), new Vector3(0.34f, 0.045f, 0.08f), Brown);
            });
            Hat(c, "hat.duck", "Rubber Duck", t =>
            {
                Ball(t, new Vector3(0f, 0.48f, -0.02f), new Vector3(0.3f, 0.2f, 0.36f), Yellow);
                Ball(t, new Vector3(0f, 0.55f, -0.18f), new Vector3(0.12f, 0.07f, 0.12f), Yellow, new Vector3(35f, 0f, 0f));
                Ball(t, new Vector3(0f, 0.62f, 0.09f), Vector3.one * 0.19f, Yellow);
                Ball(t, new Vector3(0f, 0.6f, 0.19f), new Vector3(0.11f, 0.045f, 0.09f), Orange);
                Sides(s => Ball(t, new Vector3(s * 0.055f, 0.65f, 0.165f), Vector3.one * 0.035f, Black));
            });
            Hat(c, "hat.headphones", "Headphones", t =>
            {
                for (int i = -14; i <= 14; i++)
                    Ball(t, Quaternion.Euler(0f, 0f, i * 6f) * new Vector3(0f, 0.425f, 0f), Vector3.one * 0.055f, Charcoal);
                Sides(s =>
                {
                    Disc(t, new Vector3(s * 0.425f, 0.03f, 0f), 0.23f, 0.09f, Red, new Vector3(0f, 0f, 90f));
                    Disc(t, new Vector3(s * 0.475f, 0.03f, 0f), 0.12f, 0.02f, Silver, new Vector3(0f, 0f, 90f));
                });
            });
            Hat(c, "hat.mushroom", "Mushroom Cap", t =>
            {
                Ball(t, new Vector3(0f, 0.36f, 0f), new Vector3(0.8f, 0.4f, 0.8f), Red);
                Ball(t, new Vector3(0f, 0.56f, 0f), new Vector3(0.16f, 0.04f, 0.16f), White);
                Sides(s =>
                {
                    Ball(t, new Vector3(s * 0.26f, 0.5f, 0.1f), new Vector3(0.13f, 0.06f, 0.13f), White,
                        new Vector3(0f, 0f, -s * 30f));
                    Ball(t, new Vector3(0f, 0.495f, s * 0.29f), new Vector3(0.12f, 0.06f, 0.12f), White,
                        new Vector3(s * 32f, 0f, 0f));
                });
            });
        }

        private static void Hat(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Hat, CosmeticAnchor.Head, parts);
    }
}
