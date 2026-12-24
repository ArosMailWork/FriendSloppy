// Placeholder glasses and face items added on top of those in CosmeticsAssetBuilder.cs (head space, see there).
using FriendSloppy.Features.Cosmetics;
using UnityEngine;

namespace FriendSloppy.Features.Cosmetics.Editor
{
    public static partial class CosmeticsAssetBuilder
    {
        private static void MoreGlasses(CosmeticCatalog c)
        {
            Glasses(c, "glasses.heart", "Heart Glasses", t =>
            {
                Sides(s =>
                {
                    var centre = new Vector3(s * 0.135f, 0.1f, 0.395f);
                    Quaternion yaw = Quaternion.Euler(0f, s * 20f, 0f);
                    Sides(half => Ball(t, centre + yaw * new Vector3(half * 0.037f, 0.025f, 0f), new Vector3(0.1f, 0.1f, 0.035f),
                        Red, new Vector3(0f, s * 20f, 0f)));
                    Box(t, centre + yaw * new Vector3(0f, -0.015f, 0f), new Vector3(0.083f, 0.083f, 0.03f), Red,
                        new Vector3(0f, s * 20f, 45f));
                });
                Box(t, new Vector3(0f, 0.125f, 0.415f), new Vector3(0.08f, 0.022f, 0.03f), Red);
                Arms(t, Red);
            });
            Glasses(c, "glasses.star", "Star Glasses", t =>
            {
                Sides(s =>
                {
                    var centre = new Vector3(s * 0.14f, 0.1f, 0.4f);
                    Quaternion yaw = Quaternion.Euler(0f, s * 20f, 0f);
                    Ball(t, centre, new Vector3(0.09f, 0.09f, 0.035f), Yellow, new Vector3(0f, s * 20f, 0f));
                    for (int i = 0; i < 5; i++)
                        Box(t, centre + yaw * (Quaternion.Euler(0f, 0f, i * 72f) * new Vector3(0f, 0.062f, 0f)),
                            new Vector3(0.036f, 0.075f, 0.025f), Yellow, new Vector3(0f, s * 20f, i * 72f));
                });
                Box(t, new Vector3(0f, 0.11f, 0.415f), new Vector3(0.07f, 0.022f, 0.03f), Yellow);
                Arms(t, Yellow);
            });
            Glasses(c, "glasses.3d", "3D Glasses", t =>
            {
                Sides(s =>
                {
                    var turn = new Vector3(0f, s * 20f, 0f);
                    Box(t, new Vector3(s * 0.14f, 0.1f, 0.385f), new Vector3(0.25f, 0.14f, 0.04f), White, turn);
                    Box(t, new Vector3(s * 0.145f, 0.098f, 0.402f), new Vector3(0.17f, 0.085f, 0.02f), s < 0 ? Red : Cyan, turn);
                });
                Box(t, new Vector3(0f, 0.15f, 0.41f), new Vector3(0.07f, 0.04f, 0.04f), White);
                Arms(t, White);
            });
            Glasses(c, "glasses.monocle", "Monocle", t =>
            {
                var centre = new Vector3(0.14f, 0.1f, 0.405f);
                Quaternion yaw = Quaternion.Euler(0f, 20f, 0f);
                for (int i = 0; i < 24; i++)
                    Ball(t, centre + yaw * (Quaternion.Euler(0f, 0f, i * 15f) * new Vector3(0f, 0.085f, 0f)),
                        Vector3.one * 0.032f, Gold);
                for (int i = 1; i <= 8; i++) // chain hanging down the cheek
                    Ball(t, Vector3.Lerp(new Vector3(0.21f, 0.05f, 0.38f), new Vector3(0.27f, -0.17f, 0.29f), i / 8f),
                        Vector3.one * 0.022f, Gold);
            });
            Glasses(c, "glasses.goggles", "Ski Goggles", t =>
            {
                Disc(t, new Vector3(0f, 0.11f, 0f), 0.815f, 0.07f, Teal); // strap, just outside the head
                Sides(s =>
                {
                    var turn = new Vector3(0f, s * 20f, 0f);
                    Box(t, new Vector3(s * 0.135f, 0.11f, 0.385f), new Vector3(0.29f, 0.2f, 0.06f), Teal, turn);
                    Box(t, new Vector3(s * 0.135f, 0.11f, 0.41f), new Vector3(0.24f, 0.14f, 0.03f), Orange, turn);
                });
                Box(t, new Vector3(0f, 0.13f, 0.425f), new Vector3(0.1f, 0.13f, 0.02f), Orange);
            });
            Glasses(c, "glasses.shutter", "Shutter Shades", t =>
            {
                Sides(s =>
                {
                    Quaternion yaw = Quaternion.Euler(0f, s * 20f, 0f);
                    var turn = new Vector3(0f, s * 20f, 0f);
                    var centre = new Vector3(s * 0.14f, 0.1f, 0.395f);
                    for (int i = -2; i <= 2; i++)
                        Box(t, centre + yaw * new Vector3(0f, i * 0.037f, 0f), new Vector3(0.24f, 0.016f, 0.03f), Green, turn);
                    Sides(edge => Box(t, centre + yaw * new Vector3(edge * 0.115f, 0f, 0f), new Vector3(0.022f, 0.165f, 0.03f),
                        Green, turn));
                });
                Box(t, new Vector3(0f, 0.16f, 0.415f), new Vector3(0.07f, 0.025f, 0.03f), Green);
                Arms(t, Green);
            });
            Glasses(c, "glasses.eyepatch", "Eye Patch", t =>
            {
                Vector3 front = new Vector3(0.13f, 0.1f, 0.37f).normalized, side = new Vector3(-0.85f, 0.4f, 0.19f).normalized;
                Disc(t, front * 0.41f, 0.17f, 0.025f, Black, new Vector3(75f, 19f, 0f));
                for (int i = 0; i < 72; i++) // strap: a tilted circle around the head, through the patch
                {
                    float a = i * Mathf.PI * 2f / 72f;
                    Ball(t, OnHead(front * Mathf.Cos(a) + side * Mathf.Sin(a)), Vector3.one * 0.038f, Black);
                }
            });
        }

        // Where a ray from the head origin leaves the drawn body: the capsule mesh is stretched in height, so its cap is a
        // flattened dome (0.4 wide, 0.2875 tall, starting at y 0.1125), wider than a sphere around the head origin.
        private static Vector3 OnHead(Vector3 direction)
        {
            const float radius = 0.403f, capY = 0.1125f, capHeight = 0.29f;
            Vector3 d = direction.normalized;
            float flat = (d.x * d.x + d.z * d.z) / (radius * radius);
            float side = flat > 0f ? 1f / Mathf.Sqrt(flat) : float.MaxValue;
            if (d.y * side <= capY) return d * side;

            float a = flat + d.y * d.y / (capHeight * capHeight), b = -2f * d.y * capY / (capHeight * capHeight);
            float c = capY * capY / (capHeight * capHeight) - 1f;
            return d * ((-b + Mathf.Sqrt(b * b - 4f * a * c)) / (2f * a));
        }

        private static void MoreFaces(CosmeticCatalog c)
        {
            Face(c, "face.clownnose", "Clown Nose", t => Ball(t, new Vector3(0f, -0.005f, 0.425f), Vector3.one * 0.12f, Red));
            Face(c, "face.snout", "Pig Snout", t =>
            {
                Ball(t, new Vector3(0f, -0.02f, 0.41f), new Vector3(0.18f, 0.13f, 0.09f), Pink);
                Sides(s => Ball(t, new Vector3(s * 0.037f, -0.02f, 0.45f), new Vector3(0.035f, 0.06f, 0.025f), Brown));
            });
            Face(c, "face.beak", "Duck Beak", t =>
            {
                Ball(t, new Vector3(0f, -0.025f, 0.45f), new Vector3(0.22f, 0.065f, 0.22f), Orange);
                Ball(t, new Vector3(0f, -0.075f, 0.43f), new Vector3(0.17f, 0.04f, 0.17f), Orange, new Vector3(12f, 0f, 0f));
            });
            Face(c, "face.beard", "Big Beard", t =>
            {
                Ball(t, new Vector3(0f, -0.17f, 0.37f), new Vector3(0.38f, 0.24f, 0.14f), Silver);
                Sides(s => Ball(t, new Vector3(s * 0.17f, -0.11f, 0.345f), new Vector3(0.15f, 0.18f, 0.12f), Silver));
                Sides(s => Ball(t, new Vector3(s * 0.07f, -0.06f, 0.4f), new Vector3(0.17f, 0.06f, 0.06f), Silver,
                    new Vector3(0f, s * 12f, -s * 15f)));
                Ball(t, new Vector3(0f, -0.27f, 0.37f), new Vector3(0.18f, 0.17f, 0.11f), Silver);
            });
            Face(c, "face.tongue", "Tongue Out", t =>
            {
                Ball(t, new Vector3(0f, -0.08f, 0.385f), new Vector3(0.2f, 0.07f, 0.045f), Black);
                Ball(t, new Vector3(0.02f, -0.135f, 0.39f), new Vector3(0.095f, 0.13f, 0.045f), Pink, new Vector3(-12f, 0f, 8f));
                Box(t, new Vector3(0.02f, -0.135f, 0.416f), new Vector3(0.008f, 0.07f, 0.006f), Red, new Vector3(-12f, 0f, 8f));
            });
            Face(c, "face.fangs", "Vampire Fangs", t =>
            {
                Box(t, new Vector3(0f, -0.065f, 0.397f), new Vector3(0.2f, 0.028f, 0.025f), Red);
                Sides(s => Cone(t, new Vector3(s * 0.055f, -0.075f, 0.402f), -0.085f, 0.05f, 0.008f, 4, White));
            });
            Face(c, "face.brows", "Angry Brows", t => Sides(s =>
                Box(t, new Vector3(s * 0.12f, 0.215f, 0.335f), new Vector3(0.17f, 0.045f, 0.045f), Black,
                    new Vector3(0f, s * 20f, s * 22f))));
            Face(c, "face.cheeks", "Rosy Cheeks", t => Sides(s =>
            {
                Ball(t, new Vector3(s * 0.228f, -0.02f, 0.328f), new Vector3(0.13f, 0.085f, 0.035f), Pink,
                    new Vector3(0f, s * 35f, 0f));
                Ball(t, new Vector3(s * 0.196f, 0.005f, 0.367f), Vector3.one * 0.018f, Brown);
                Ball(t, new Vector3(s * 0.238f, -0.01f, 0.348f), Vector3.one * 0.018f, Brown);
                Ball(t, new Vector3(s * 0.27f, 0.015f, 0.319f), Vector3.one * 0.018f, Brown);
            }));
        }

        private static void Glasses(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Glasses, CosmeticAnchor.Head, parts);

        private static void Face(CosmeticCatalog c, string id, string displayName, System.Action<Transform> parts) =>
            Item(c, id, displayName, CosmeticSlot.Face, CosmeticAnchor.Head, parts);
    }
}
