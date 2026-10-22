using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    internal sealed partial class TheaterBuilder
    {
        private Transform lightsRoot;

        private Light AddLight(string name, LightType type, Vector3 position, Color color, float intensity, float range, float spotAngle = 60f, Vector3? lookAt = null,
            LightShadows shadows = LightShadows.None)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(lightsRoot, false);
            light.transform.localPosition = position;
            if (lookAt.HasValue)
                light.transform.LookAt(root.TransformPoint(lookAt.Value));
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.innerSpotAngle = spotAngle * 0.6f;
            light.shadows = shadows;
            return light;
        }

        private void BuildLighting()
        {
            lightsRoot = Group("Lighting");

            // The house light: a warm directional with soft shadows, so props and avatars ground themselves on the floor.
            var house = new GameObject("House Light").AddComponent<Light>();
            house.transform.SetParent(lightsRoot, false);
            house.type = LightType.Directional;
            house.color = new Color(1f, 0.93f, 0.82f);
            house.intensity = 1.0f;
            house.shadows = LightShadows.Soft;
            house.shadowStrength = 0.8f;
            house.transform.rotation = Quaternion.Euler(58f, -22f, 0f);

            var fixtures = new MeshBuilder();
            var lenses = new MeshBuilder();

            // Stage truss over the front of the stage with gelled spots aimed at the winners' blocks and the screen.
            float trussY = 13.4f;
            float trussZ = 15.2f;
            var truss = new MeshBuilder();
            truss.Cylinder(new Vector3(0f, trussY, trussZ), 0.07f, 22f, 8, Col("2a2833"), Quaternion.Euler(0f, 0f, 90f));
            truss.Cylinder(new Vector3(0f, trussY - 0.35f, trussZ), 0.05f, 22f, 8, Col("2a2833"), Quaternion.Euler(0f, 0f, 90f));
            for (float x = -10.5f; x <= 10.6f; x += 1.5f)
                truss.Cylinder(new Vector3(x, trussY - 0.17f, trussZ), 0.03f, 0.4f, 6, Col("2a2833"));
            truss.Cylinder(new Vector3(-10.5f, (trussY + WallHeight) * 0.5f, trussZ), 0.03f, WallHeight - trussY, 6, Col("2a2833"));
            truss.Cylinder(new Vector3(10.5f, (trussY + WallHeight) * 0.5f, trussZ), 0.03f, WallHeight - trussY, 6, Col("2a2833"));
            MeshObject("Truss", lightsRoot, truss, props, castShadows: false);

            (float x, Vector3 target, Color gel)[] spots =
            {
                (-8f, new Vector3(-3.2f, StageHeight, 21.5f), new Color(0.55f, 0.75f, 1f)),
                (-4f, new Vector3(-2.6f, StageHeight, 21.5f), new Color(1f, 0.9f, 0.7f)),
                (0f, new Vector3(0f, StageHeight, 21.8f), new Color(1f, 0.95f, 0.85f)),
                (4f, new Vector3(2.6f, StageHeight, 21.5f), new Color(1f, 0.9f, 0.7f)),
                (8f, new Vector3(3.2f, StageHeight, 21.5f), new Color(1f, 0.62f, 0.8f))
            };
            foreach ((float x, Vector3 target, Color gel) in spots)
            {
                Vector3 position = new(x, trussY - 0.7f, trussZ);
                AddFixture(fixtures, lenses, position, target);
                AddLight($"Stage Spot {x}", LightType.Spot, position, gel, 14f, 24f, 52f, target);
            }

            // Chandeliers over the audience floor.
            foreach (Vector2 spot in new[] { new Vector2(-9f, -2f), new Vector2(9f, -2f), new Vector2(0f, 6f), new Vector2(0f, -10f) })
            {
                AddChandelier(fixtures, lenses, new Vector3(spot.x, WallHeight - 3.6f, spot.y));
                AddLight("Chandelier Light", LightType.Point, new Vector3(spot.x, WallHeight - 4.2f, spot.y), new Color(1f, 0.82f, 0.55f), 5.5f, 18f);
            }

            // Wall sconces between the pilasters.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -10.2f, -3.4f, 3.4f, 10.2f })
                {
                    AddSconce(fixtures, lenses, new Vector3(side * (RoomHalfWidth - 0.35f), 3.6f, z), side);
                    AddLight("Sconce Light", LightType.Point, new Vector3(side * (RoomHalfWidth - 1.2f), 3.9f, z), new Color(1f, 0.78f, 0.5f), 2.2f, 7f);
                }
            }

            // Warm fill under the balcony, where the house light cannot reach.
            foreach (float x in new[] { -10f, 0f, 10f })
                AddLight("Balcony Fill", LightType.Point, new Vector3(x, BalconyHeight - 1.0f, -21f), new Color(1f, 0.8f, 0.55f), 3.2f, 11f);

            MeshObject("Fixtures", lightsRoot, fixtures, props, castShadows: false);
            MeshObject("Bulbs", lightsRoot, lenses, bulbs, castShadows: false);
        }

        private static void AddFixture(MeshBuilder body, MeshBuilder lens, Vector3 position, Vector3 target)
        {
            Quaternion aim = Quaternion.LookRotation((target - position).normalized) * Quaternion.Euler(90f, 0f, 0f);
            Vector3 forward = (target - position).normalized;
            body.Cylinder(position, 0.27f, 0.7f, 14, Col("26232e"), aim, topRadius: 0.2f);
            body.Cylinder(position + forward * 0.38f, 0.29f, 0.06f, 14, Col("e0b040"), aim);
            lens.Cylinder(position + forward * 0.42f, 0.23f, 0.03f, 14, Col("ffffff"), aim);
            body.RoundedBox(position + Vector3.up * 0.34f, new Vector3(0.12f, 0.22f, 0.12f), 0.03f, Col("26232e"), 1);
        }

        private static void AddChandelier(MeshBuilder body, MeshBuilder lens, Vector3 center)
        {
            Color32 gold = Col("e0b040");
            body.Cylinder(center + new Vector3(0f, (WallHeight - center.y) * 0.5f, 0f), 0.04f, WallHeight - center.y, 6, gold);
            body.Sphere(center + new Vector3(0f, 0.3f, 0f), new Vector3(0.22f, 0.3f, 0.22f), gold, 7, 10);
            body.Torus(center - new Vector3(0f, 0.15f, 0f), 1.5f, 0.07f, gold, 30, 6);
            body.Torus(center + new Vector3(0f, 0.5f, 0f), 0.95f, 0.06f, gold, 26, 6);
            body.Sphere(center - new Vector3(0f, 0.45f, 0f), new Vector3(0.2f, 0.28f, 0.2f), gold, 7, 10);
            for (int i = 0; i < 12; i++)
            {
                float angle = i / 12f * Mathf.PI * 2f;
                Vector3 outer = center + new Vector3(Mathf.Cos(angle) * 1.5f, -0.15f, Mathf.Sin(angle) * 1.5f);
                body.Cylinder(outer + Vector3.up * 0.14f, 0.045f, 0.28f, 6, Col("f3ead4"));
                lens.Sphere(outer + Vector3.up * 0.34f, new Vector3(0.06f, 0.1f, 0.06f), Col("ffffff"), 5, 8);
                // A hanging crystal under each candle.
                body.Sphere(outer - Vector3.up * 0.15f, new Vector3(0.05f, 0.1f, 0.05f), Col("bfe4ff"), 5, 6);
            }
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f + 0.2f;
                Vector3 inner = center + new Vector3(Mathf.Cos(angle) * 0.95f, 0.5f, Mathf.Sin(angle) * 0.95f);
                body.Cylinder(inner + Vector3.up * 0.12f, 0.04f, 0.24f, 6, Col("f3ead4"));
                lens.Sphere(inner + Vector3.up * 0.3f, new Vector3(0.055f, 0.09f, 0.055f), Col("ffffff"), 5, 8);
            }
        }

        private static void AddSconce(MeshBuilder body, MeshBuilder lens, Vector3 position, float side)
        {
            Color32 gold = Col("e0b040");
            body.RoundedBox(position, new Vector3(0.1f, 0.5f, 0.28f), 0.04f, gold, 2);
            body.RoundedBox(position - new Vector3(side * 0.12f, -0.1f, 0f), new Vector3(0.22f, 0.08f, 0.08f), 0.03f, gold, 1);
            body.Cylinder(position - new Vector3(side * 0.25f, -0.18f, 0f), 0.09f, 0.1f, 10, gold, topRadius: 0.13f);
            lens.Sphere(position - new Vector3(side * 0.25f, -0.36f, 0f), new Vector3(0.13f, 0.17f, 0.13f), Col("ffffff"), 6, 10);
        }
    }
}
