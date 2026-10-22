using Scrubble.Drawing;
using Scrubble.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    internal sealed partial class HangarBuilder
    {
        // ---------- Control deck: a raised steel platform in front of the screen (the theater's stage) ----------

        private void BuildControlDeck()
        {
            Transform deck = Group("Control Deck");
            float depth = InnerZ - DeckFrontZ;
            float centerZ = DeckFrontZ + depth * 0.5f;

            var plate = new MeshBuilder();
            plate.RoundedBox(new Vector3(0f, DeckHeight * 0.5f, centerZ), new Vector3(DeckHalfWidth * 2f, DeckHeight, depth), 0f, Col("ffffff"));
            MeshObject("Deck Plate", deck, plate, deckPlate);
            Collider(deck, "Deck Collider", new Vector3(0f, DeckHeight * 0.5f, centerZ), new Vector3(DeckHalfWidth * 2f, DeckHeight, depth));

            // Hazard-yellow nosing along the front edge, a dark skirt below it and corner posts.
            var trim = new MeshBuilder();
            Color32 yellow = Col("e3a90f");
            Color32 dark = Col("2a3138");
            trim.RoundedBox(new Vector3(0f, DeckHeight + 0.02f, DeckFrontZ - 0.04f), new Vector3(DeckHalfWidth * 2f + 0.3f, 0.1f, 0.34f), 0.03f, yellow, 1);
            trim.RoundedBox(new Vector3(0f, DeckHeight * 0.55f, DeckFrontZ - 0.06f), new Vector3(DeckHalfWidth * 2f, DeckHeight * 0.7f, 0.1f), 0.02f, dark, 1);
            foreach (float side in new[] { -1f, 1f })
            {
                trim.RoundedBox(new Vector3(side * (DeckHalfWidth + 0.04f), DeckHeight * 0.5f, DeckFrontZ + depth * 0.5f), new Vector3(0.12f, DeckHeight, depth), 0.02f, dark, 1);
                trim.RoundedBox(new Vector3(side * DeckHalfWidth, DeckHeight * 0.5f, DeckFrontZ - 0.05f), new Vector3(0.4f, DeckHeight + 0.1f, 0.4f), 0.04f, yellow, 2);
            }
            MeshObject("Deck Trim", deck, trim, steel);

            // A cyan light strip along the skirt.
            var glow = new MeshBuilder();
            glow.RoundedBox(new Vector3(0f, DeckHeight * 0.3f, DeckFrontZ - 0.12f), new Vector3(DeckHalfWidth * 2f - 1f, 0.07f, 0.04f), 0.01f, Col("ffffff"), 1);
            MeshObject("Deck Glow", deck, glow, stripCyan, castShadows: false);

            // Steps up to the deck at both ends (rise 0.24, within the avatar's step offset).
            const float stepX = 8.6f;
            for (int side = -1; side <= 1; side += 2)
            {
                var steps = new MeshBuilder();
                const int count = 5;
                float rise = DeckHeight / count;
                for (int i = 0; i < count; i++)
                {
                    float z = DeckFrontZ - 0.5f * (count - i) + 0.25f;
                    steps.RoundedBox(new Vector3(0f, rise * (i + 1) * 0.5f, z), new Vector3(2.4f, rise * (i + 1), 0.5f), 0.02f, Col("ffffff"), 1);
                    Collider(deck, $"Step {side} {i}", new Vector3(side * stepX, rise * (i + 1) * 0.5f, z), new Vector3(2.4f, rise * (i + 1), 0.5f));
                }
                MeshObject($"Steps {(side < 0 ? "Left" : "Right")}", deck, steps, deckPlate, position: new Vector3(side * stepX, 0f, 0f));
            }

            BuildConsoles(deck);
            BuildScreen(deck);
            BuildWinnersBlocks(deck);
        }

        /// <summary>Two control desks at the sides of the deck with glowing panels: pure set dressing.</summary>
        private void BuildConsoles(Transform parent)
        {
            var desks = new MeshBuilder();
            var panels = new MeshBuilder();
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 centre = new(side * 9.4f, DeckHeight, 24.6f);
                desks.RoundedBox(centre + new Vector3(0f, 0.5f, 0f), new Vector3(4.4f, 1.0f, 1.2f), 0.06f, Col("39424b"), 2);
                desks.RoundedBox(centre + new Vector3(0f, 1.03f, 0.1f), new Vector3(4.5f, 0.08f, 1.3f), 0.03f, Col("e3a90f"), 1, Quaternion.Euler(-12f, 0f, 0f));
                for (int i = -1; i <= 1; i++)
                    panels.RoundedBox(centre + new Vector3(i * 1.4f, 1.06f, 0.1f), new Vector3(1.1f, 0.03f, 0.8f), 0.01f, Col("ffffff"), 1, Quaternion.Euler(-12f, 0f, 0f));
                Collider(parent, $"Console Collider {side}", centre + new Vector3(0f, 0.55f, 0f), new Vector3(4.4f, 1.1f, 1.2f));
            }
            MeshObject("Consoles", parent, desks, steel);
            MeshObject("Console Panels", parent, panels, stripCyan, castShadows: false);
        }

        private void BuildScreen(Transform parent)
        {
            // A dark steel housing with hazard-yellow corner brackets around the canvas screen, and a thin glow along its foot.
            var frame = new MeshBuilder();
            Color32 dark = Col("232a31");
            Color32 yellow = Col("e3a90f");
            const float border = 0.5f;
            float z = ScreenZ + 0.1f;
            frame.RoundedBox(new Vector3(0f, ScreenCenterY + ScreenHeight * 0.5f + border * 0.5f, z), new Vector3(ScreenWidth + border * 2f, border, 0.34f), 0.08f, dark, 2);
            frame.RoundedBox(new Vector3(0f, ScreenCenterY - ScreenHeight * 0.5f - border * 0.5f, z), new Vector3(ScreenWidth + border * 2f, border, 0.34f), 0.08f, dark, 2);
            frame.RoundedBox(new Vector3(-ScreenWidth * 0.5f - border * 0.5f, ScreenCenterY, z), new Vector3(border, ScreenHeight, 0.34f), 0.08f, dark, 2);
            frame.RoundedBox(new Vector3(ScreenWidth * 0.5f + border * 0.5f, ScreenCenterY, z), new Vector3(border, ScreenHeight, 0.34f), 0.08f, dark, 2);
            frame.RoundedBox(new Vector3(0f, ScreenCenterY, z + 0.14f), new Vector3(ScreenWidth + 0.3f, ScreenHeight + 0.3f, 0.12f), 0.02f, Col("0e1114"), 1);
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sy in new[] { -1f, 1f })
                    frame.RoundedBox(new Vector3(sx * (ScreenWidth * 0.5f + border), ScreenCenterY + sy * (ScreenHeight * 0.5f + border), z - 0.1f), new Vector3(0.9f, 0.9f, 0.18f), 0.06f, yellow, 2);
            }
            MeshObject("Screen Frame", parent, frame, steel);

            var glow = new MeshBuilder();
            glow.RoundedBox(new Vector3(0f, ScreenCenterY - ScreenHeight * 0.5f - border - 0.08f, z - 0.1f), new Vector3(ScreenWidth + border * 2f, 0.08f, 0.05f), 0.01f, Col("ffffff"), 1);
            MeshObject("Screen Glow", parent, glow, stripCyan, castShadows: false);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Canvas Screen";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, ScreenCenterY, ScreenZ);
            quad.transform.localScale = new Vector3(ScreenWidth, ScreenHeight, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ScrubbleSceneBuilder.ScreenMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            screenDisplay = quad.AddComponent<CanvasScreenDisplay>();
            screen = quad.transform;
        }

        /// <summary>Winners' blocks: 1st in the middle (tallest), 2nd left, 3rd right, facing the audience.</summary>
        private void BuildWinnersBlocks(Transform parent)
        {
            const float placeZ = 22.8f;
            (float x, float height, string colour)[] blocks = { (0f, 0.32f, "e8b92e"), (-2.6f, 0.22f, "c3c9d1"), (2.6f, 0.12f, "c47a3f") };
            stagePlaces = new TeleportZone[3];
            for (int i = 0; i < blocks.Length; i++)
            {
                (float x, float height, string colour) = blocks[i];
                var block = new MeshBuilder();
                block.RoundedBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(2f, height, 2f), 0.08f, Col(colour), 2);
                MeshObject($"Place {i + 1} Block", parent, block, steel, position: new Vector3(x, DeckHeight, placeZ));
                Collider(parent, $"Place {i + 1} Collider", new Vector3(x, DeckHeight + height * 0.5f, placeZ), new Vector3(2f, height, 2f));

                var place = new GameObject($"Place {i + 1}").AddComponent<TeleportZone>();
                place.transform.SetParent(parent, false);
                place.transform.localPosition = new Vector3(x, DeckHeight + height + 0.05f, placeZ);
                place.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                stagePlaces[i] = place;
            }

            // Aimed below the blocks so the winners sit in the upper half, above the standings banner.
            ceremonyPose = ScrubbleSceneBuilder.Pivot("Ceremony Pose", root, new Vector3(0f, 4.4f, 13.4f));
            ceremonyPose.LookAt(new Vector3(0f, DeckHeight + 0.2f, placeZ));
        }

        // ---------- Gameplay points ----------

        private void BuildGameplayPoints()
        {
            Transform points = Group("Gameplay");

            // Podium: the drawer stands here; the camera frames the screen from the drawer's own eyes.
            Transform lectern = Group("Podium Props", points);
            var dais = new MeshBuilder();
            dais.Cylinder(new Vector3(0f, 0.04f, 0f), 1.5f, 0.08f, 32, Col("e3a90f"));
            dais.Cylinder(new Vector3(0f, 0.1f, 0f), 1.3f, 0.06f, 32, Col("2a3138"));
            MeshObject("Dais", lectern, dais, steel, position: new Vector3(0f, 0f, PodiumZ));
            var ring = new MeshBuilder();
            ring.Torus(new Vector3(0f, 0.14f, 0f), 1.15f, 0.03f, Col("ffffff"), 40, 6);
            MeshObject("Dais Ring", lectern, ring, stripCyan, castShadows: false, position: new Vector3(0f, 0f, PodiumZ));
            var stand = new MeshBuilder();
            // Low enough that the drawer's eyes see the whole screen over it.
            stand.RoundedBox(new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.5f), 0.05f, Col("39424b"), 2);
            stand.RoundedBox(new Vector3(0f, 0.72f, -0.04f), new Vector3(1.0f, 0.07f, 0.6f), 0.03f, Col("e3a90f"), 2, Quaternion.Euler(8f, 0f, 0f));
            MeshObject("Lectern", lectern, stand, steel, position: new Vector3(0f, 0.1f, PodiumZ + 0.9f));
            Collider(lectern, "Lectern Collider", new Vector3(0f, 0.5f, PodiumZ + 0.9f), new Vector3(0.9f, 0.8f, 0.5f));

            podium = new GameObject("Drawing Podium").AddComponent<DrawingPodium>();
            podium.transform.SetParent(points, false);
            podium.transform.localPosition = new Vector3(0f, 0f, PodiumZ);
            Transform standPoint = ScrubbleSceneBuilder.Pivot("Stand Point", podium.transform, new Vector3(0f, 0.1f, 0f));
            Transform cameraPose = ScrubbleSceneBuilder.Pivot("Camera Pose", podium.transform, new Vector3(0f, DrawerEyeHeight + 0.1f, 0f));
            cameraPose.LookAt(new Vector3(0f, ScreenCenterY, ScreenZ));
            ScrubbleSceneBuilder.Wire(podium, ("standPoint", standPoint), ("cameraPose", cameraPose));

            // Where players spawn: the open floor in the middle of the hall.
            spawnArea = new GameObject("Spawn Area").AddComponent<SpawnArea>();
            spawnArea.transform.SetParent(points, false);
            spawnArea.transform.localPosition = new Vector3(0f, 0f, -3f);
            ScrubbleSceneBuilder.SetVector2(spawnArea, "size", new Vector2(12f, 9f));

            // Pickups appear on the open floor (most), on the gallery and on the control deck. They rest on whatever is below the point.
            var floorSurface = AddPickupSurface(points, "Floor", new Vector3(0f, 0f, -4f), new Vector2(HalfWidth * 2f - 4f, 42f));
            var deckSurface = AddPickupSurface(points, "Deck", new Vector3(0f, DeckHeight + 0.4f, 22.8f), new Vector2(18f, 5f));
            var westGallery = AddPickupSurface(points, "West Gallery", new Vector3(-InnerX + 1f, GalleryHeight + 0.4f, 3f), new Vector2(1.4f, 38f));
            var eastGallery = AddPickupSurface(points, "East Gallery", new Vector3(InnerX - 1f, GalleryHeight + 0.4f, 3f), new Vector2(1.4f, 38f));
            var southGallery = AddPickupSurface(points, "South Gallery", new Vector3(0f, GalleryHeight + 0.4f, -InnerZ + 1f), new Vector2(26f, 1.4f));
            pickupSurfaces = new[] { floorSurface, deckSurface, westGallery, eastGallery, southGallery };

            bounds = new GameObject("Hangar Bounds").AddComponent<TheaterBounds>();
            bounds.transform.SetParent(points, false);
            ScrubbleSceneBuilder.SetVector3(bounds, "size", new Vector3(HalfWidth * 2f - 1f, 19f, HalfDepth * 2f - 1f));

            overviewPose = ScrubbleSceneBuilder.Pivot("Overview Pose", points, new Vector3(0f, 10f, -20f));
            overviewPose.LookAt(screen.position);
        }

        private static PickupSpawnSurface AddPickupSurface(Transform parent, string label, Vector3 position, Vector2 size)
        {
            var surface = new GameObject($"Pickup Surface ({label})").AddComponent<PickupSpawnSurface>();
            surface.transform.SetParent(parent, false);
            surface.transform.localPosition = position;
            ScrubbleSceneBuilder.SetVector2(surface, "size", size);
            return surface;
        }
    }
}
