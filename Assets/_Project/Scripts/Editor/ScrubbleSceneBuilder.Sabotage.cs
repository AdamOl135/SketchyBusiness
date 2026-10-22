using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>Sabotage: network controller, theater hooks, placeholder props, HUD and splat overlay.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private struct SabotageRefs
        {
            public SabotageController Controller;
            public ThrowAim Aim;
            public PickupInput Pickups;
            public ItemSelection Items;
            public ScreenShake Shake;
        }

        /// <summary>Adds the controller to the match object and builds the local/world pieces around it.</summary>
        private static SabotageRefs BuildSabotage(GameObject match, MatchController controller, MatchNetworkState state, MatchRoster roster,
            CameraModeController cameraController, TheaterRefs theater)
        {
            var config = AssetDatabase.LoadAssetAtPath<SabotageConfig>(SabotageConfigPath);
            int avatarLayer = EnsureLayer(AvatarLayerName);
            int hitMask = (1 << theater.EnvironmentLayer) | (1 << avatarLayer);

            var sabotage = match.AddComponent<SabotageController>();

            var root = new GameObject("Sabotage");
            var spawner = root.AddComponent<PickupSpawner>();
            var world = root.AddComponent<TheaterSabotageWorld>();
            var aim = root.AddComponent<ThrowAim>();
            var pickupInput = root.AddComponent<PickupInput>();

            var projectiles = new GameObject("Projectiles").AddComponent<ProjectileVisuals>();
            projectiles.transform.SetParent(root.transform, false);
            var pickupVisuals = new GameObject("Pickups").AddComponent<PickupVisuals>();
            pickupVisuals.transform.SetParent(root.transform, false);
            var shake = cameraController.gameObject.AddComponent<ScreenShake>();

            Material tomato = ToonMaterial("Toon_Tomato", new Color(0.86f, 0.14f, 0.1f));
            Material leaf = ToonMaterial("Toon_Leaf", new Color(0.25f, 0.6f, 0.2f));
            Material bomb = ToonMaterial("Toon_ShakeBomb", new Color(0.42f, 0.2f, 0.62f));
            Material fuse = ToonMaterial("Toon_Fuse", new Color(0.15f, 0.12f, 0.1f));
            Material cabbage = ToonMaterial("Toon_Cabbage", new Color(0.55f, 0.8f, 0.38f));
            Material crate = ToonMaterial("Toon_Crate", new Color(0.62f, 0.45f, 0.26f));
            Material poop = ToonMaterial("Toon_Poop", new Color(0.4f, 0.24f, 0.1f));
            Material stinkLine = ToonMaterial("Toon_StinkLine", new Color(0.45f, 0.8f, 0.2f));
            Material batWood = ToonMaterial("Toon_BatWood", new Color(0.82f, 0.64f, 0.36f));
            Material batGrip = ToonMaterial("Toon_BatGrip", new Color(0.16f, 0.12f, 0.12f));

            GameObject tomatoTemplate = Template("Tomato Template", projectiles.transform);
            Prop(PrimitiveType.Sphere, tomatoTemplate.transform, Vector3.zero, new Vector3(0.22f, 0.2f, 0.22f), tomato);
            Prop(PrimitiveType.Sphere, tomatoTemplate.transform, new Vector3(0f, 0.1f, 0f), new Vector3(0.1f, 0.03f, 0.1f), leaf);

            GameObject bombTemplate = Template("Shake Bomb Template", projectiles.transform);
            Prop(PrimitiveType.Sphere, bombTemplate.transform, Vector3.zero, Vector3.one * 0.24f, bomb);
            Prop(PrimitiveType.Cylinder, bombTemplate.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.04f, 0.05f, 0.04f), fuse);

            // Impacts: a flat red splat facing the hit normal; a purple puff for the shake bomb.
            GameObject splatTemplate = Template("Tomato Splat Template", projectiles.transform);
            Prop(PrimitiveType.Sphere, splatTemplate.transform, Vector3.zero, new Vector3(0.5f, 0.5f, 0.05f), tomato);
            GameObject puffTemplate = Template("Shake Puff Template", projectiles.transform);
            Prop(PrimitiveType.Sphere, puffTemplate.transform, Vector3.zero, Vector3.one * 0.7f, bomb);

            // Poop: a little swirl for flying, a brown splat on impact.
            GameObject poopTemplate = Template("Poop Template", projectiles.transform);
            PoopSwirl(poopTemplate.transform, poop, 1f);
            GameObject poopSplatTemplate = Template("Poop Splat Template", projectiles.transform);
            Prop(PrimitiveType.Sphere, poopSplatTemplate.transform, Vector3.zero, new Vector3(0.55f, 0.55f, 0.06f), poop);
            Prop(PrimitiveType.Sphere, poopSplatTemplate.transform, new Vector3(0.22f, 0.12f, 0f), new Vector3(0.16f, 0.16f, 0.05f), poop);
            Prop(PrimitiveType.Sphere, poopSplatTemplate.transform, new Vector3(-0.2f, -0.15f, 0f), new Vector3(0.12f, 0.12f, 0.05f), poop);

            // Pickup props, resting on the floor at their origin.
            GameObject crateTemplate = Template("Pickup Crate", pickupVisuals.transform);
            Prop(PrimitiveType.Cube, crateTemplate.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.24f, 0.32f), crate);
            for (int i = 0; i < 3; i++)
                Prop(PrimitiveType.Sphere, crateTemplate.transform, new Vector3(-0.12f + i * 0.12f, 0.28f, 0f), new Vector3(0.12f, 0.11f, 0.12f), tomato);
            GameObject cabbageTemplate = Template("Pickup Cabbage", pickupVisuals.transform);
            Prop(PrimitiveType.Sphere, cabbageTemplate.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.34f, 0.3f, 0.34f), cabbage);
            GameObject bigTomatoTemplate = Template("Pickup Big Tomato", pickupVisuals.transform);
            Prop(PrimitiveType.Sphere, bigTomatoTemplate.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.34f, 0.3f, 0.34f), tomato);
            Prop(PrimitiveType.Sphere, bigTomatoTemplate.transform, new Vector3(0f, 0.31f, 0f), new Vector3(0.14f, 0.04f, 0.14f), leaf);

            // The poop pile pickup (with a few green stink lines) and the bat lying on the floor.
            GameObject poopPileTemplate = Template("Pickup Poop Pile", pickupVisuals.transform);
            PoopSwirl(poopPileTemplate.transform, poop, 1.5f);
            for (int i = 0; i < 3; i++)
                Prop(PrimitiveType.Cylinder, poopPileTemplate.transform, new Vector3(-0.12f + i * 0.12f, 0.55f, 0f), new Vector3(0.018f, 0.12f, 0.018f), stinkLine);
            GameObject batPickupTemplate = Template("Pickup Bat", pickupVisuals.transform);
            Transform lyingBat = Pivot("Lying Bat", batPickupTemplate.transform, new Vector3(0f, 0.075f, 0f));
            lyingBat.localRotation = Quaternion.Euler(0f, 30f, 90f);
            BatModel(lyingBat, batWood, batGrip, 1f);
            GameObject batTemplate = Template("Bat Template", root.transform);
            BatModel(batTemplate.transform, batWood, batGrip, 1f);

            // Stink cloud: one particle system template with the soft smoke material.
            ParticleSystem smokeTemplate = BuildSmokeTemplate(root.transform);
            var clouds = new GameObject("Stink Clouds").AddComponent<StinkCloudVisuals>();
            clouds.transform.SetParent(root.transform, false);

            var items = root.AddComponent<ItemSelection>();
            var batVisuals = root.AddComponent<BatVisuals>();

            spawner.Configure(theater.PickupSurfaces, theater.Bounds, 1 << theater.EnvironmentLayer);
            EditorUtility.SetDirty(spawner);
            Wire(world, ("pickupSpawner", spawner));
            SetLayerMask(world, "hitMask", hitMask);
            SetLayerMask(world, "groundMask", 1 << theater.EnvironmentLayer);
            Wire(sabotage, ("controller", controller), ("state", state), ("config", config), ("world", world));
            Wire(projectiles, ("sabotage", sabotage), ("tomatoTemplate", tomatoTemplate), ("shakeBombTemplate", bombTemplate),
                ("tomatoSplatTemplate", splatTemplate), ("shakePuffTemplate", puffTemplate),
                ("poopTemplate", poopTemplate), ("poopSplatTemplate", poopSplatTemplate));
            Wire(pickupVisuals, ("sabotage", sabotage));
            WireArray(pickupVisuals, "variantTemplates",
                new Object[] { crateTemplate, cabbageTemplate, bigTomatoTemplate, poopPileTemplate, batPickupTemplate });
            Wire(clouds, ("sabotage", sabotage), ("template", smokeTemplate));
            Wire(items, ("sabotage", sabotage),
                ("item1Action", ActionReference("Sabotage", "Item1")), ("item2Action", ActionReference("Sabotage", "Item2")),
                ("item3Action", ActionReference("Sabotage", "Item3")), ("item4Action", ActionReference("Sabotage", "Item4")),
                ("nextAction", ActionReference("Sabotage", "ItemNext")), ("previousAction", ActionReference("Sabotage", "ItemPrev")));
            Wire(batVisuals, ("sabotage", sabotage), ("cameraController", cameraController), ("batTemplate", batTemplate),
                ("firstPersonArms", cameraController.GetComponent<FirstPersonArms>()));
            Wire(aim, ("sabotage", sabotage), ("roster", roster), ("cameraController", cameraController),
                ("viewCamera", cameraController.GetComponent<Camera>()), ("visuals", projectiles), ("items", items),
                ("aimAction", ActionReference("Sabotage", "Aim")), ("throwAction", ActionReference("Sabotage", "Throw")),
                ("dropAction", ActionReference("Sabotage", "DropItem")));
            SetLayerMask(aim, "aimMask", hitMask);
            Wire(pickupInput, ("sabotage", sabotage), ("state", state), ("pickUpAction", ActionReference("Sabotage", "PickUp")));
            Wire(shake, ("sabotage", sabotage), ("state", state), ("cameraController", cameraController));

            return new SabotageRefs { Controller = sabotage, Aim = aim, Pickups = pickupInput, Items = items, Shake = shake };
        }

        /// <summary>A little soft-serve swirl of poop: three stacked, shrinking blobs with a curled tip.</summary>
        private static void PoopSwirl(Transform parent, Material poop, float scale)
        {
            Prop(PrimitiveType.Sphere, parent, new Vector3(0f, 0.07f, 0f) * scale, new Vector3(0.26f, 0.14f, 0.26f) * scale, poop);
            Prop(PrimitiveType.Sphere, parent, new Vector3(0f, 0.16f, 0f) * scale, new Vector3(0.2f, 0.12f, 0.2f) * scale, poop);
            Prop(PrimitiveType.Sphere, parent, new Vector3(0.01f, 0.24f, 0f) * scale, new Vector3(0.13f, 0.1f, 0.13f) * scale, poop);
            Prop(PrimitiveType.Sphere, parent, new Vector3(0.03f, 0.3f, 0f) * scale, new Vector3(0.05f, 0.07f, 0.05f) * scale, poop);
        }

        /// <summary>A baseball bat standing up from the origin (grip at the bottom), about 0.95 m long.</summary>
        private static void BatModel(Transform parent, Material wood, Material grip, float scale)
        {
            Prop(PrimitiveType.Sphere, parent, Vector3.zero, Vector3.one * 0.075f * scale, grip);
            Prop(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.2f, 0f) * scale, new Vector3(0.04f, 0.2f, 0.04f) * scale, grip);
            Prop(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.45f, 0f) * scale, new Vector3(0.055f, 0.06f, 0.055f) * scale, wood);
            Prop(PrimitiveType.Cylinder, parent, new Vector3(0f, 0.68f, 0f) * scale, new Vector3(0.082f, 0.26f, 0.082f) * scale, wood);
            Prop(PrimitiveType.Sphere, parent, new Vector3(0f, 0.94f, 0f) * scale, new Vector3(0.164f, 0.09f, 0.164f) * scale, wood);
        }

        /// <summary>The stink smoke: rising soft green puffs from a disc on the ground, drifting with a little noise.</summary>
        private static ParticleSystem BuildSmokeTemplate(Transform parent)
        {
            const string path = MaterialFolder + "/SmokePuff.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/SmokePuff"));
                AssetDatabase.CreateAsset(material, path);
            }

            var go = new GameObject("Stink Smoke Template");
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0f;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(-90f, 0f, 0f); // The disc lies flat and emits upwards.

            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.7f;
            noise.frequency = 0.35f;
            noise.scrollSpeed = 0.3f;
            noise.damping = true;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.55f), new Keyframe(1f, 1.35f)));

            ParticleSystem.ColorOverLifetimeModule color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.18f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = 0f;

            go.SetActive(false);
            return system;
        }

        private static GameObject Template(string name, Transform parent)
        {
            var template = new GameObject(name);
            template.transform.SetParent(parent, false);
            template.SetActive(false);
            return template;
        }

        /// <summary>A primitive without a collider (visual only).</summary>
        private static void Prop(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
        {
            GameObject prop = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(prop.GetComponent<Collider>());
            prop.transform.SetParent(parent, false);
            prop.transform.localPosition = localPosition;
            prop.transform.localScale = scale;
            prop.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>Crosshair, ammo panel, pickup prompt and throw feedback on the game HUD.</summary>
        private static void CreateSabotageHud(Transform parent, SabotageRefs refs, MatchNetworkState state)
        {
            RectTransform holder = CreateRect("Sabotage HUD", parent);
            Stretch(holder);

            // Crosshair: a ring with a dot.
            RectTransform crosshair = CreateCentered("Crosshair", holder, new Vector2(36f, 36f));
            Image ring = CreateImage("Ring", crosshair, new Color(1f, 1f, 1f, 0.9f), false);
            ring.sprite = KnobSprite;
            Stretch(ring.rectTransform);
            Image inner = CreateImage("Inner", crosshair, new Color(0.1f, 0.1f, 0.12f, 0.65f), false);
            inner.sprite = KnobSprite;
            Stretch(inner.rectTransform, 4f);
            Image dot = CreateImage("Dot", crosshair, new Color(1f, 0.35f, 0.3f, 1f), false);
            dot.sprite = KnobSprite;
            Stretch(dot.rectTransform, 14f);

            Image ammo = CreatePanel("Ammo Panel", holder, ThemeColor.HudPanel);
            ammo.raycastTarget = false;
            ammo.rectTransform.anchorMin = ammo.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            ammo.rectTransform.pivot = new Vector2(0.5f, 0f);
            ammo.rectTransform.sizeDelta = new Vector2(480f, 82f);
            ammo.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            AddVerticalLayout(ammo.gameObject, 6, 4f, TextAnchor.MiddleCenter);

            RectTransform slotRow = CreateRect("Item Bar", ammo.transform);
            AddHorizontalLayout(slotRow.gameObject, 0, 6f, TextAnchor.MiddleCenter);
            Size(slotRow, height: 40f);
            var bar = slotRow.gameObject.AddComponent<ItemBar>();
            var slotImages = new Image[ItemSelection.ItemCount];
            var slotNames = new TMP_Text[ItemSelection.ItemCount];
            var slotCounts = new TMP_Text[ItemSelection.ItemCount];
            for (int i = 0; i < ItemSelection.ItemCount; i++)
            {
                Image slot = CreatePanel("Slot " + (i + 1), slotRow, new Color(1f, 1f, 1f, 0.12f));
                slot.raycastTarget = false;
                Size(slot, 112f, 38f);
                AddHorizontalLayout(slot.gameObject, 4, 4f);
                slotNames[i] = CreateText("Name", slot.transform, string.Empty, 12f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
                slotNames[i].textWrappingMode = TextWrappingModes.NoWrap;
                Size(slotNames[i], height: 32f, flexibleWidth: 1f);
                slotCounts[i] = CreateText("Count", slot.transform, "0", 18f, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
                Size(slotCounts[i], 28f, 32f);
                slotImages[i] = slot;
            }
            Wire(bar, ("sabotage", refs.Controller), ("selection", refs.Items));
            var barObject = new SerializedObject(bar);
            SerializedProperty slotsProperty = barObject.FindProperty("slots");
            slotsProperty.arraySize = ItemSelection.ItemCount;
            for (int i = 0; i < ItemSelection.ItemCount; i++)
            {
                SerializedProperty element = slotsProperty.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("Background").objectReferenceValue = slotImages[i];
                element.FindPropertyRelative("Name").objectReferenceValue = slotNames[i];
                element.FindPropertyRelative("Count").objectReferenceValue = slotCounts[i];
            }
            barObject.ApplyModifiedPropertiesWithoutUndo();

            TMP_Text status = CreateText("Status", ammo.transform, string.Empty, 14f, FontStyles.Italic, TextAlignmentOptions.Center);
            Size(status, height: 20f);

            Image prompt = CreatePanel("Pickup Prompt", holder, ThemeColor.HudPanel);
            prompt.raycastTarget = false;
            prompt.rectTransform.anchorMin = prompt.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            prompt.rectTransform.sizeDelta = new Vector2(220f, 50f);
            prompt.rectTransform.anchoredPosition = new Vector2(0f, -140f);
            TMP_Text promptText = CreateText("Text", prompt.transform, MatchText.PickUpPrompt, 22f, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(promptText.rectTransform);

            TMP_Text feedback = CreateText("Feedback", holder, string.Empty, 26f, FontStyles.Bold, TextAlignmentOptions.Center);
            feedback.color = new Color(1f, 0.75f, 0.35f);
            feedback.rectTransform.anchorMin = feedback.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            feedback.rectTransform.sizeDelta = new Vector2(500f, 40f);
            feedback.rectTransform.anchoredPosition = new Vector2(0f, 80f);
            feedback.gameObject.SetActive(false);

            var hud = holder.gameObject.AddComponent<SabotageHud>();
            Wire(hud, ("sabotage", refs.Controller), ("state", state), ("aim", refs.Aim), ("pickups", refs.Pickups), ("crosshair", crosshair.gameObject),
                ("items", refs.Items), ("ammoPanel", ammo.gameObject), ("statusText", status), ("pickupPrompt", prompt.gameObject),
                ("pickupText", promptText), ("feedbackText", feedback));
        }

        /// <summary>Its own canvas above the HUD, with no raycaster, so splats never block clicks.</summary>
        private static void CreateSabotageOverlay(SabotageController sabotage, MatchNetworkState state, ScreenShake shake)
        {
            Canvas canvas = CreateCanvas("Sabotage Overlay", 20);
            Object.DestroyImmediate(canvas.GetComponent<GraphicRaycaster>());

            // Standing in a stink cloud: a green tint and a dark haze under everything else on this canvas.
            Image stinkTint = CreateImage("Stink Tint", canvas.transform, Color.clear, false);
            Stretch(stinkTint.rectTransform);
            Image stinkHaze = CreateImage("Stink Haze", canvas.transform, Color.clear, false);
            Stretch(stinkHaze.rectTransform);
            var exposure = stinkTint.gameObject.AddComponent<StinkExposure>();
            Wire(exposure, ("sabotage", sabotage), ("screenShake", shake), ("tint", stinkTint), ("haze", stinkHaze));

            Image vignette = CreateImage("Shake Pulse", canvas.transform, Color.clear, false);
            Stretch(vignette.rectTransform);
            var pulse = vignette.gameObject.AddComponent<ShakePulse>();
            Wire(pulse, ("sabotage", sabotage), ("vignette", vignette));

            RectTransform container = CreateRect("Splats", canvas.transform);
            Stretch(container);
            Image template = CreateImage("Splat Template", container, Color.white, false);
            template.rectTransform.anchorMin = template.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            template.preserveAspect = true;

            TMP_Text hint = CreateText("Wipe Hint", canvas.transform, MatchText.WipeHint, 34f, FontStyles.Bold, TextAlignmentOptions.Center);
            hint.color = new Color(1f, 0.95f, 0.85f);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            hint.rectTransform.sizeDelta = new Vector2(600f, 50f);
            hint.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, ToolbarHeight + 2f * Margin);

            var overlay = container.gameObject.AddComponent<SplatOverlay>();
            Wire(overlay, ("sabotage", sabotage), ("state", state), ("container", container), ("splatTemplate", template),
                ("wipeHint", hint), ("wipeAction", ActionReference("Sabotage", "Wipe")));

            // The slow blink after a bat hit: two lids closing from the top and bottom (on top of the splats).
            RectTransform eyelids = CreateRect("Eyelids", canvas.transform);
            Stretch(eyelids);
            (RectTransform topLid, Image topImage) = Lid("Top Lid", eyelids, top: true);
            (RectTransform bottomLid, Image bottomImage) = Lid("Bottom Lid", eyelids, top: false);
            var blink = eyelids.gameObject.AddComponent<EyelidBlink>();
            Wire(blink, ("sabotage", sabotage), ("topLid", topLid), ("bottomLid", bottomLid), ("topImage", topImage), ("bottomImage", bottomImage));
        }

        /// <summary>A lid anchored to the top or bottom edge; its height is driven by <see cref="EyelidBlink"/>.</summary>
        private static (RectTransform, Image) Lid(string name, Transform parent, bool top)
        {
            RectTransform rect = CreateRect(name, parent);
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0f, 0f);

            // The sprite is solid at its bottom edge and feathers upwards: right for the bottom lid, flipped for the top one.
            Image image = CreateImage("Lid", rect, Color.black, false);
            Stretch(image.rectTransform);
            if (top)
                image.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            return (rect, image);
        }
    }
}
