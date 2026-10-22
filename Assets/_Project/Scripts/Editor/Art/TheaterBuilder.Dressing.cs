using UnityEngine;

namespace Scrubble.EditorTools
{
    internal sealed partial class TheaterBuilder
    {
        private static readonly Color32 Gold = Col("e0b040");
        private static readonly Color32 Cream = Col("f2e8d2");

        /// <summary>Set dressing that is not part of the shell: an aisle runner, marble pillars, rope lines, wall art, doors, banners, flight cases.</summary>
        private void BuildDressing()
        {
            Transform dressing = Group("Dressing");
            BuildRunner(dressing);
            BuildPillars(dressing);
            BuildRopeLines(dressing);
            BuildWallArt(dressing);
            BuildDoors(dressing);
            BuildBanners(dressing);
            BuildFlightCases(dressing);
            BuildFurniture(dressing);
        }

        private void BuildRunner(Transform parent)
        {
            var runner = new MeshBuilder();
            runner.RoundedBox(new Vector3(0f, 0.015f, -4.5f), new Vector3(3.4f, 0.03f, 36f), 0.012f, Col("a3162b"), 1);
            runner.RoundedBox(new Vector3(-1.62f, 0.035f, -4.5f), new Vector3(0.08f, 0.02f, 36f), 0.008f, Gold, 1);
            runner.RoundedBox(new Vector3(1.62f, 0.035f, -4.5f), new Vector3(0.08f, 0.02f, 36f), 0.008f, Gold, 1);
            // A gold diamond every few metres.
            for (float z = -21f; z < 12f; z += 4f)
                runner.RoundedBox(new Vector3(0f, 0.035f, z), new Vector3(0.9f, 0.02f, 0.9f), 0.01f, Gold, 1, Quaternion.Euler(0f, 45f, 0f));
            MeshObject("Aisle Runner", parent, runner, props, castShadows: false);
        }

        private void BuildPillars(Transform parent)
        {
            var pillars = new MeshBuilder();
            foreach (Vector2 spot in new[] { new Vector2(-10.5f, -7.5f), new Vector2(10.5f, -7.5f), new Vector2(-10.5f, 4f), new Vector2(10.5f, 4f) })
            {
                Vector3 baseCenter = new(spot.x, 0f, spot.y);
                float height = WallHeight - 0.6f;
                pillars.Cylinder(baseCenter + new Vector3(0f, height * 0.5f, 0f), 0.55f, height, 20, Col("f3ecdc"));
                for (int i = 0; i < 10; i++)
                {
                    float angle = i / 10f * Mathf.PI * 2f;
                    pillars.Cylinder(baseCenter + new Vector3(Mathf.Cos(angle) * 0.53f, height * 0.5f, Mathf.Sin(angle) * 0.53f), 0.045f, height - 0.5f, 6, Col("d9cdb4"));
                }
                pillars.Cylinder(baseCenter + new Vector3(0f, 0.25f, 0f), 0.8f, 0.5f, 20, Gold, topRadius: 0.62f);
                pillars.Cylinder(baseCenter + new Vector3(0f, height - 0.3f, 0f), 0.62f, 0.6f, 20, Gold, topRadius: 0.85f);
                pillars.Torus(baseCenter + new Vector3(0f, 0.75f, 0f), 0.56f, 0.06f, Gold, 20, 6);
                var capsule = new GameObject("Pillar Collider").AddComponent<CapsuleCollider>();
                capsule.transform.SetParent(parent, false);
                capsule.transform.localPosition = baseCenter + new Vector3(0f, 2f, 0f);
                capsule.radius = 0.6f;
                capsule.height = 4f;
            }
            MeshObject("Pillars", parent, pillars, marble);
        }

        /// <summary>Two stanchion-and-rope lines across the audience floor with a gap in the middle.</summary>
        private void BuildRopeLines(Transform parent)
        {
            var ropes = new MeshBuilder();
            foreach (float z in new[] { -10.4f, 9.2f })
            {
                foreach ((float from, float to) in new[] { (-8.4f, -2.4f), (2.4f, 8.4f) })
                {
                    const int posts = 4;
                    for (int i = 0; i < posts; i++)
                    {
                        float x = Mathf.Lerp(from, to, i / (posts - 1f));
                        ropes.Cylinder(new Vector3(x, 0.04f, z), 0.2f, 0.08f, 14, Gold, topRadius: 0.17f);
                        ropes.Cylinder(new Vector3(x, 0.55f, z), 0.035f, 1.0f, 8, Gold);
                        ropes.Sphere(new Vector3(x, 1.08f, z), Vector3.one * 0.075f, Gold, 6, 10);
                        var post = new GameObject("Stanchion").AddComponent<CapsuleCollider>();
                        post.transform.SetParent(parent, false);
                        post.transform.localPosition = new Vector3(x, 0.55f, z);
                        post.radius = 0.2f;
                        post.height = 1.1f;
                        if (i < posts - 1)
                            AddRope(ropes, new Vector3(x, 0.98f, z), new Vector3(Mathf.Lerp(from, to, (i + 1) / (posts - 1f)), 0.98f, z));
                    }
                }
            }
            MeshObject("Rope Lines", parent, ropes, gilded);
        }

        private static void AddRope(MeshBuilder builder, Vector3 a, Vector3 b)
        {
            const int segments = 10;
            Vector3 previous = a;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 point = Vector3.Lerp(a, b, t) + Vector3.down * (0.16f * Mathf.Sin(t * Mathf.PI));
                Vector3 mid = (previous + point) * 0.5f;
                Vector3 direction = point - previous;
                builder.Cylinder(mid, 0.035f, direction.magnitude, 6, Col("a3162b"), Quaternion.FromToRotation(Vector3.up, direction.normalized));
                previous = point;
            }
        }

        /// <summary>Framed posters in the bays between the pilasters: bright panels with a little cartoon doodle.</summary>
        private void BuildWallArt(Transform parent)
        {
            var art = new MeshBuilder();
            string[] panels = { "2fb5c9", "f2a33a", "7d5fd1", "e8556d", "56b86b", "3d8bd9" };
            float[] bays = { -17f, -10.2f, -3.4f, 3.4f, 10.2f, 16.4f };
            int index = 0;
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in bays)
                {
                    float x = side * (RoomHalfWidth - 0.12f);
                    float y = z < -15f ? 8.6f : 6.4f;
                    Vector3 center = new(x, y, z);
                    Vector3 right = Vector3.forward;
                    Vector3 up = Vector3.up;
                    Vector3 inward = new(-side, 0f, 0f); // The poster faces into the room.

                    art.RoundedBox(center, new Vector3(0.14f, 4.4f, 3.2f), 0.05f, Gold, 2);
                    art.RoundedBox(center + inward * 0.06f, new Vector3(0.12f, 4.0f, 2.8f), 0.04f, Col(panels[index % panels.Length]), 2);
                    // A simple doodle: a big circle (sun/face) and a small triangle-ish body made of two squashed spheres.
                    art.Sphere(center + inward * 0.14f + up * 0.55f, new Vector3(0.12f, 0.8f, 0.8f), Col("fff6dd"), 8, 14);
                    art.Sphere(center + inward * 0.14f - up * 0.85f + right * 0.3f, new Vector3(0.1f, 0.5f, 0.9f), Col("2a1a2e"), 6, 12);
                    art.Sphere(center + inward * 0.14f + up * 0.7f + right * 0.28f, new Vector3(0.12f, 0.12f, 0.12f), Col("2a1a2e"), 5, 8);
                    art.Sphere(center + inward * 0.14f + up * 0.7f - right * 0.28f, new Vector3(0.12f, 0.12f, 0.12f), Col("2a1a2e"), 5, 8);
                    index++;
                }
            }
            MeshObject("Wall Art", parent, art, props);
        }

        private void BuildDoors(Transform parent)
        {
            var doors = new MeshBuilder();
            var signs = new MeshBuilder();
            foreach (float x in new[] { -7f, 7f })
            {
                float z = -RoomHalfDepth + 0.15f;
                doors.RoundedBox(new Vector3(x, 1.9f, z), new Vector3(3.2f, 3.8f, 0.3f), 0.08f, Cream, 2);
                doors.RoundedBox(new Vector3(x - 0.7f, 1.7f, z + 0.1f), new Vector3(1.3f, 3.3f, 0.12f), 0.05f, Col("5a3524"), 2);
                doors.RoundedBox(new Vector3(x + 0.7f, 1.7f, z + 0.1f), new Vector3(1.3f, 3.3f, 0.12f), 0.05f, Col("5a3524"), 2);
                doors.Sphere(new Vector3(x - 0.15f, 1.6f, z + 0.2f), Vector3.one * 0.08f, Gold, 6, 8);
                doors.Sphere(new Vector3(x + 0.15f, 1.6f, z + 0.2f), Vector3.one * 0.08f, Gold, 6, 8);
                doors.RoundedBox(new Vector3(x, 3.95f, z + 0.05f), new Vector3(3.7f, 0.4f, 0.45f), 0.1f, Gold, 2);
                signs.RoundedBox(new Vector3(x, 4.6f, z + 0.25f), new Vector3(1.0f, 0.4f, 0.1f), 0.04f, Col("52e39a"), 2);
            }
            MeshObject("Doors", parent, doors, props);
            var exit = ScrubbleSceneBuilder.ToonMaterial("Toon_ExitSign", new Color(0.3f, 0.9f, 0.55f), emission: new Color(0.5f, 1.8f, 0.9f), rim: 0f);
            MeshObject("Exit Signs", parent, signs, exit, castShadows: false);
        }

        private void BuildBanners(Transform parent)
        {
            var banners = new MeshBuilder();
            (float x, float z, string light, string dark)[] spots =
            {
                (-13f, -4f, "2fb5c9", "17707f"), (13f, -4f, "f2a33a", "b06a12"),
                (-13f, 6f, "e8556d", "9a2238"), (13f, 6f, "7d5fd1", "47318a")
            };
            foreach ((float x, float z, string light, string dark) in spots)
            {
                AddCurtain(banners, new Vector3(x, WallHeight - 1.6f, z), 1.8f, 5.5f, 2, 0.08f, Col(light), Col(dark));
                banners.Cylinder(new Vector3(x, WallHeight - 1.55f, z), 0.06f, 2.2f, 8, Gold, Quaternion.Euler(0f, 0f, 90f));
                banners.Sphere(new Vector3(x - 1.1f, WallHeight - 1.55f, z), Vector3.one * 0.12f, Gold, 6, 8);
                banners.Sphere(new Vector3(x + 1.1f, WallHeight - 1.55f, z), Vector3.one * 0.12f, Gold, 6, 8);
                banners.Cylinder(new Vector3(x, WallHeight - 0.8f, z), 0.025f, 1.5f, 6, Gold);
            }
            MeshObject("Banners", parent, banners, cloth);
        }

        private void BuildFlightCases(Transform parent)
        {
            var cases = new MeshBuilder();
            Color32 body = Col("2f2c3a");
            Color32 metal = Col("c5c9d2");
            foreach (float side in new[] { -1f, 1f })
            {
                (Vector3 center, Vector3 size, float yaw)[] boxes =
                {
                    (new Vector3(side * 16.2f, 0.5f, 14.4f), new Vector3(1.5f, 1.0f, 1.0f), 4f * side),
                    (new Vector3(side * 17.9f, 0.5f, 14.3f), new Vector3(1.0f, 1.0f, 1.5f), -3f * side),
                    (new Vector3(side * 16.9f, 1.5f, 14.35f), new Vector3(1.2f, 1.0f, 1.0f), 9f * side)
                };
                foreach ((Vector3 center, Vector3 size, float yaw) in boxes)
                {
                    Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                    cases.RoundedBox(center, size, 0.07f, body, 2, rotation);
                    foreach (Vector3 corner in new[] { new Vector3(1, 1, 1), new Vector3(-1, 1, 1), new Vector3(1, 1, -1), new Vector3(-1, 1, -1), new Vector3(1, -1, 1), new Vector3(-1, -1, 1), new Vector3(1, -1, -1), new Vector3(-1, -1, -1) })
                        cases.Sphere(center + rotation * Vector3.Scale(corner, size * 0.5f), Vector3.one * 0.075f, metal, 5, 8);
                    cases.RoundedBox(center + rotation * new Vector3(0f, 0f, -size.z * 0.5f - 0.005f), new Vector3(size.x * 0.4f, 0.12f, 0.03f), 0.01f, metal, 1, rotation);
                    var box = new GameObject("Case Collider").AddComponent<BoxCollider>();
                    box.transform.SetParent(parent, false);
                    box.transform.localPosition = center;
                    box.transform.localRotation = rotation;
                    box.size = size;
                }
            }
            MeshObject("Flight Cases", parent, cases, props);
        }
    }
}
