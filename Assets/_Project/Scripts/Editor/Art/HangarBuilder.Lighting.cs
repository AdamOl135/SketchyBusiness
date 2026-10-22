using UnityEngine;

namespace Scrubble.EditorTools
{
    internal sealed partial class HangarBuilder
    {
        private Transform lightsRoot;

        private Light AddLight(string name, LightType type, Vector3 position, Color color, float intensity, float range, LightShadows shadows = LightShadows.None)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(lightsRoot, false);
            light.transform.localPosition = position;
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows;
            return light;
        }

        private void BuildLighting()
        {
            lightsRoot = Group("Lighting");

            // Daylight through the skylights: a cool directional with soft shadows, so avatars and props ground themselves on the floor.
            var sun = new GameObject("Skylight Sun").AddComponent<Light>();
            sun.transform.SetParent(lightsRoot, false);
            sun.type = LightType.Directional;
            sun.color = new Color(0.82f, 0.9f, 1f);
            sun.intensity = 1.0f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.7f;
            sun.transform.rotation = Quaternion.Euler(64f, 28f, 0f);

            // Hanging lamps in three rows down the hall, each lit by a soft point light below the ceiling.
            foreach (float x in new[] { -6.5f, 0f, 6.5f })
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = -22f + i * 11f;
                    Place("Props/Misc Props/Hanging Light", lightsRoot, new Vector3(x, WallHeight - 0.45f, z));
                    AddLight("Lamp Light", LightType.Point, new Vector3(x, 13.5f, z), new Color(0.82f, 0.92f, 1f), 8f, 21f);
                }
            }

            // Warm amber pools under the gallery, by the bay doors.
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float z in new[] { -14f, 0f, 14f })
                    AddLight("Gallery Fill", LightType.Point, new Vector3(side * (InnerX - 3.2f), 3.3f, z), new Color(1f, 0.64f, 0.3f), 5f, 9f);
            }

            // The screen end: a cyan glow from the screen itself and a warm fill on the deck.
            AddLight("Screen Glow", LightType.Point, new Vector3(0f, 7.5f, 21.5f), new Color(0.45f, 0.85f, 1f), 5f, 14f);
            AddLight("Deck Fill Left", LightType.Point, new Vector3(-9f, 4f, 22f), new Color(1f, 0.78f, 0.5f), 4f, 10f);
            AddLight("Deck Fill Right", LightType.Point, new Vector3(9f, 4f, 22f), new Color(1f, 0.78f, 0.5f), 4f, 10f);
            NoShadows(lightsRoot.gameObject); // The lamps are small and high up.
        }
    }
}
