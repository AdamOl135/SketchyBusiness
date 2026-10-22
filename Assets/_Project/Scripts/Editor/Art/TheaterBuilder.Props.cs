using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    internal sealed partial class TheaterBuilder
    {
        private const string KenneyFolder = "Assets/_Project/Art/Props/Kenney";
        /// <summary>
        /// Kenney's furniture is about 5 units per metre (a chair is 4.7 units tall), so 0.2 gives life size; 0.3 makes it a little
        /// bigger than life to suit the chunky avatars.
        /// </summary>
        private const float KenneyScale = 0.3f;

        private readonly Dictionary<string, Material> kenneyMaterials = new();

        /// <summary>Lounges, a snack bar, stage speakers and small touches made from the CC0 Kenney furniture kit.</summary>
        private void BuildFurniture(Transform parent)
        {
            Transform furniture = Group("Furniture", parent);

            // Left lounge: a sofa, a coffee table and two armchairs around a round rug.
            Kenney("rugRound", furniture, new Vector3(-14.8f, 0.02f, 9.5f), 0f, 1.8f, collide: false);
            Kenney("loungeSofa", furniture, new Vector3(-18f, 0f, 9.5f), 90f);
            Kenney("tableCoffee", furniture, new Vector3(-14.8f, 0f, 9.5f), 90f);
            Kenney("loungeChair", furniture, new Vector3(-14.8f, 0f, 6.7f), 0f);
            Kenney("loungeChair", furniture, new Vector3(-14.8f, 0f, 12.3f), 180f);
            Kenney("pottedPlant", furniture, new Vector3(-18.6f, 0f, 12.6f), 0f);
            Kenney("lampRoundFloor", furniture, new Vector3(-18.6f, 0f, 6.4f), 0f, collide: false);

            // Right lounge.
            Kenney("rugRounded", furniture, new Vector3(14.8f, 0.02f, 9.5f), 90f, 1.8f, collide: false);
            Kenney("loungeDesignSofa", furniture, new Vector3(18f, 0f, 9.5f), -90f);
            Kenney("tableCoffeeGlass", furniture, new Vector3(14.8f, 0f, 9.5f), 90f);
            Kenney("loungeChair", furniture, new Vector3(14.8f, 0f, 6.7f), 0f);
            Kenney("loungeChair", furniture, new Vector3(14.8f, 0f, 12.3f), 180f);
            Kenney("pottedPlant", furniture, new Vector3(18.6f, 0f, 12.6f), 0f);
            Kenney("lampSquareFloor", furniture, new Vector3(18.6f, 0f, 6.4f), 0f, collide: false);

            // Snack bar under the balcony.
            Kenney("kitchenBar", furniture, new Vector3(-14.6f, 0f, -24.4f), 0f);
            Kenney("kitchenBar", furniture, new Vector3(-13.3f, 0f, -24.4f), 0f);
            Kenney("kitchenBarEnd", furniture, new Vector3(-12.5f, 0f, -24.4f), 0f);
            Kenney("kitchenCoffeeMachine", furniture, new Vector3(-14.4f, 1.26f, -24.4f), 0f, collide: false);
            Kenney("kitchenFridgeSmall", furniture, new Vector3(-16.6f, 0f, -24.8f), 0f);
            Kenney("stoolBar", furniture, new Vector3(-14.4f, 0f, -23.3f), 0f);
            Kenney("stoolBar", furniture, new Vector3(-13.5f, 0f, -23.3f), 0f);
            Kenney("stoolBar", furniture, new Vector3(-12.6f, 0f, -23.3f), 0f);

            // Near the doors: benches, a coat rack, bins and plants.
            Kenney("benchCushion", furniture, new Vector3(-3.6f, 0f, -24.8f), 0f);
            Kenney("benchCushion", furniture, new Vector3(3.6f, 0f, -24.8f), 0f);
            Kenney("coatRackStanding", furniture, new Vector3(10.5f, 0f, -24.8f), 0f, collide: false);
            Kenney("trashcan", furniture, new Vector3(-2.0f, 0f, -24.9f), 0f, collide: false);
            Kenney("trashcan", furniture, new Vector3(2.0f, 0f, -24.9f), 0f, collide: false);
            Kenney("pottedPlant", furniture, new Vector3(-19f, 0f, -25f), 0f);
            Kenney("pottedPlant", furniture, new Vector3(19f, 0f, -25f), 0f);
            Kenney("bookcaseClosed", furniture, new Vector3(19.4f, 0f, -22f), -90f);
            Kenney("cabinetTelevision", furniture, new Vector3(16.6f, 0f, -24.8f), 0f);
            Kenney("televisionVintage", furniture, new Vector3(16.6f, 0.93f, -24.8f), 0f, collide: false);

            // On the stage: speakers either side, plants, and a teddy for the winners.
            foreach (float side in new[] { -1f, 1f })
            {
                Kenney("speaker", furniture, new Vector3(side * 9.2f, StageHeight, 20.2f), side * -25f);
                Kenney("pottedPlant", furniture, new Vector3(side * 9.4f, StageHeight, 23.6f), 0f);
            }
            Kenney("bear", furniture, new Vector3(5.2f, StageHeight, 19.6f), -160f, collide: false);
        }

        /// <summary>Places a Kenney model (CC0) with toon materials, optionally with a box collider fitted to it.</summary>
        private void Kenney(string model, Transform parent, Vector3 position, float yaw, float scale = 1f, bool collide = true)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{KenneyFolder}/{model}.fbx");
            if (source == null)
            {
                Debug.LogWarning($"[Theater] Missing Kenney model '{model}'.");
                return;
            }

            var holder = new GameObject(model).transform;
            holder.SetParent(parent, false);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, holder);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * (scale * KenneyScale);
            ConvertMaterials(instance);

            // Kenney's pivots sit at a corner of the model: recentre it on its footprint with its base at y = 0 (the holder is at the origin here).
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            instance.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

            if (collide)
            {
                var box = holder.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, bounds.size.y * 0.5f, 0f);
                box.size = bounds.size;
            }

            holder.localPosition = position;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Swaps the model's imported materials for toon ones of the same colour (shared by name and colour).</summary>
        private void ConvertMaterials(GameObject instance)
        {
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                Material[] originals = renderer.sharedMaterials;
                var converted = new Material[originals.Length];
                for (int i = 0; i < originals.Length; i++)
                {
                    Material original = originals[i];
                    Color color = original == null ? Color.white : original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : original.HasProperty("_Color") ? original.GetColor("_Color") : Color.white;
                    string key = $"Toon_K_{(original != null ? original.name : "none")}_{ColorUtility.ToHtmlStringRGB(color)}";
                    if (!kenneyMaterials.TryGetValue(key, out Material toon))
                    {
                        toon = ScrubbleSceneBuilder.ToonMaterial(key, color, specular: 0.12f, rim: 0.08f);
                        kenneyMaterials[key] = toon;
                    }
                    converted[i] = toon;
                }
                renderer.sharedMaterials = converted;
            }
        }
    }
}
