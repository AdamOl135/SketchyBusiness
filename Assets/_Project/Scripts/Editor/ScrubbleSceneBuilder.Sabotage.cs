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
            CameraModeController cameraController, TheaterRefs theater, MapLoader maps)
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

            Material stinkLine = ToonMaterial("Toon_StinkLine", new Color(0.45f, 0.8f, 0.2f));
            itemMaterial = null; // Recreate the shared item materials with the current settings.
            Mesh tomatoMesh = TomatoMesh();

            GameObject tomatoTemplate = Template("Tomato Template", projectiles.transform);
            ItemObject("Tomato", tomatoTemplate.transform, tomatoMesh);

            GameObject bombTemplate = Template("Shake Bomb Template", projectiles.transform);
            ItemObject("Bomb", bombTemplate.transform, BombMesh());
            ItemObject("Spark", bombTemplate.transform, SparkMesh(), spark: true);

            // The neck bomb: a red bomb with crossbones in flight and a flash of fire when it goes off.
            GameObject neckBombTemplate = Template("Neck Bomb Template", projectiles.transform);
            ItemObject("NeckBomb", neckBombTemplate.transform, NeckBombMesh());
            ItemObject("Spark", neckBombTemplate.transform, SparkMesh(), spark: true);
            GameObject neckBlastTemplate = Template("Neck Blast Template", projectiles.transform);
            GameObject blast = ItemObject("Blast", neckBlastTemplate.transform, NeckBlastMesh(), spark: true, scale: Vector3.one * (config.NeckBlastRadius / 0.55f));
            blast.GetComponent<MeshRenderer>().sharedMaterial = ToonMaterial("Toon_NeckBlast", new Color(1f, 0.45f, 0.1f), emission: new Color(1.5f, 0.42f, 0.06f), rim: 0f);

            // The confusion potion: a green flask in flight, a green splash where it breaks.
            GameObject potionTemplate = Template("Potion Template", projectiles.transform);
            ItemObject("Potion", potionTemplate.transform, PotionMesh());
            GameObject potionSplatTemplate = Template("Potion Splat Template", projectiles.transform);
            ItemObject("Splat", potionSplatTemplate.transform, SplatMesh("PotionSplat", "4fb82a", "a6f06a", 5));

            // Impacts: a splat facing the hit normal; a purple burst for the shake bomb.
            GameObject splatTemplate = Template("Tomato Splat Template", projectiles.transform);
            ItemObject("Splat", splatTemplate.transform, SplatMesh("TomatoSplat", "d62a1c", "ff9a8a", 3));
            GameObject puffTemplate = Template("Shake Puff Template", projectiles.transform);
            ItemObject("Puff", puffTemplate.transform, PuffMesh());

            // Poop: the swirl (with eyes) for flying, a brown splat on impact.
            Mesh poopMesh = PoopMesh();
            GameObject poopTemplate = Template("Poop Template", projectiles.transform);
            ItemObject("Poop", poopTemplate.transform, poopMesh);
            GameObject poopSplatTemplate = Template("Poop Splat Template", projectiles.transform);
            ItemObject("Splat", poopSplatTemplate.transform, SplatMesh("PoopSplat", "6e4120", "a06a38", 8));

            // Pickup props, resting on the floor at their origin.
            GameObject crateTemplate = Template("Pickup Crate", pickupVisuals.transform);
            ItemObject("Crate", crateTemplate.transform, CrateMesh());
            for (int i = 0; i < 3; i++)
                ItemObject("Tomato", crateTemplate.transform, tomatoMesh, position: new Vector3(-0.12f + i * 0.12f, 0.19f, 0f), scale: Vector3.one * 0.75f);
            GameObject cabbageTemplate = Template("Pickup Cabbage", pickupVisuals.transform);
            ItemObject("Cabbage", cabbageTemplate.transform, CabbageMesh());
            GameObject bigTomatoTemplate = Template("Pickup Big Tomato", pickupVisuals.transform);
            ItemObject("Tomato", bigTomatoTemplate.transform, tomatoMesh, position: new Vector3(0f, 0.15f, 0f), scale: Vector3.one * 1.5f);

            // The poop pile pickup (with a few green stink lines) and the bat lying on the floor.
            GameObject poopPileTemplate = Template("Pickup Poop Pile", pickupVisuals.transform);
            ItemObject("Poop", poopPileTemplate.transform, poopMesh, scale: Vector3.one * 1.5f);
            for (int i = 0; i < 3; i++)
                Prop(PrimitiveType.Cylinder, poopPileTemplate.transform, new Vector3(-0.12f + i * 0.12f, 0.62f, 0f), new Vector3(0.018f, 0.12f, 0.018f), stinkLine);
            Mesh batMesh = BatMesh();
            GameObject batPickupTemplate = Template("Pickup Bat", pickupVisuals.transform);
            Transform lyingBat = Pivot("Lying Bat", batPickupTemplate.transform, new Vector3(0f, 0.05f, 0f));
            lyingBat.localRotation = Quaternion.Euler(0f, 30f, 90f);
            ItemObject("Bat", lyingBat, batMesh);
            GameObject batTemplate = Template("Bat Template", root.transform);
            ItemObject("Bat", batTemplate.transform, batMesh);

            // Pickups for the other items: a shake bomb, a needle and the purple serum (variants 5, 6, 7).
            GameObject bombPickupTemplate = Template("Pickup Bomb", pickupVisuals.transform);
            ItemObject("Bomb", bombPickupTemplate.transform, BombMesh(), position: new Vector3(0f, 0.16f, 0f), scale: Vector3.one * 1.3f);
            ItemObject("Spark", bombPickupTemplate.transform, SparkMesh(), spark: true, position: new Vector3(0f, 0.16f, 0f), scale: Vector3.one * 1.3f);
            // The needle and the serum use the supplied models (a syringe and a purple stylized flask) when they are in the project, and
            // the generated cartoon meshes otherwise.
            GameObject needlePickupTemplate = Template("Pickup Needle", pickupVisuals.transform);
            Transform lyingSyringe = Pivot("Lying Syringe", needlePickupTemplate.transform, Vector3.zero);
            lyingSyringe.localRotation = Quaternion.Euler(0f, 30f, 0f);
            if (!PlaceModel(SyringePrefabPath, lyingSyringe, new Vector3(0.19f, 0.05f, 0f), Quaternion.Euler(0f, 0f, 90f), 2.4f))
                ItemObject("Needle", needlePickupTemplate.transform, NeedleMesh(), position: new Vector3(0f, 0.06f, 0f), scale: Vector3.one * 1.2f,
                    rotation: Quaternion.Euler(0f, 30f, 90f));
            GameObject serumPickupTemplate = Template("Pickup Serum", pickupVisuals.transform);
            if (!PlaceModel(FlaskPrefabPath, serumPickupTemplate.transform, Vector3.zero, Quaternion.identity, 0.55f, SerumFlaskMaterial()))
                ItemObject("Serum", serumPickupTemplate.transform, SerumMesh(), position: new Vector3(0f, 0f, 0f), scale: Vector3.one * 1.1f);

            GameObject neckBombPickupTemplate = Template("Pickup Neck Bomb", pickupVisuals.transform);
            ItemObject("NeckBomb", neckBombPickupTemplate.transform, NeckBombMesh(), position: new Vector3(0f, 0.16f, 0f), scale: Vector3.one * 1.3f);
            ItemObject("Spark", neckBombPickupTemplate.transform, SparkMesh(), spark: true, position: new Vector3(0f, 0.16f, 0f), scale: Vector3.one * 1.3f);

            GameObject potionPickupTemplate = Template("Pickup Potion", pickupVisuals.transform);
            ItemObject("Potion", potionPickupTemplate.transform, PotionMesh(), position: new Vector3(0f, 0.15f, 0f), scale: Vector3.one * 1.4f);

            // The chainsaw lying on the floor (variant 11) and the model held in hands.
            Mesh chainsawMesh = ChainsawMesh();
            GameObject chainsawPickupTemplate = Template("Pickup Chainsaw", pickupVisuals.transform);
            Transform lyingSaw = Pivot("Lying Chainsaw", chainsawPickupTemplate.transform, new Vector3(0f, 0.09f, 0f));
            lyingSaw.localRotation = Quaternion.Euler(0f, 30f, 90f);
            ItemObject("Chainsaw", lyingSaw, chainsawMesh, position: new Vector3(0f, -0.42f, 0f));
            GameObject chainsawTemplate = Template("Chainsaw Template", root.transform);
            ItemObject("Chainsaw", chainsawTemplate.transform, chainsawMesh);

            // The coin for the "collect coins" mission: a gold disc standing on its edge (variant 8).
            GameObject coinTemplate = Template("Pickup Coin", pickupVisuals.transform);
            Material gold = ToonMaterial("Toon_Coin", new Color(1f, 0.78f, 0.15f), specular: 0.6f, emission: new Color(0.3f, 0.2f, 0f));
            Transform coin = Pivot("Coin", coinTemplate.transform, new Vector3(0f, 0.4f, 0f));
            coin.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prop(PrimitiveType.Cylinder, coin, Vector3.zero, new Vector3(0.44f, 0.035f, 0.44f), gold);
            Prop(PrimitiveType.Cylinder, coin, Vector3.zero, new Vector3(0.3f, 0.05f, 0.3f), ToonMaterial("Toon_CoinRim", new Color(1f, 0.92f, 0.5f)));

            // Droplet / puff bursts for impacts and coughs: one inactive particle template, cloned per burst.
            var bursts = new GameObject("Bursts").AddComponent<BurstEffects>();
            bursts.transform.SetParent(root.transform, false);
            ParticleSystem burstTemplate = BuildBurstTemplate(bursts.transform);
            Wire(bursts, ("template", burstTemplate));

            // Stink cloud: one particle system template with the soft smoke material.
            ParticleSystem smokeTemplate = BuildSmokeTemplate(root.transform);
            var clouds = new GameObject("Stink Clouds").AddComponent<StinkCloudVisuals>();
            clouds.transform.SetParent(root.transform, false);

            var items = root.AddComponent<ItemSelection>();
            var neckVisuals = root.AddComponent<NeckVisuals>();
            Wire(neckVisuals, ("sabotage", sabotage), ("cameraController", cameraController));
            var confusionVisuals = root.AddComponent<ConfusionVisuals>();
            Wire(confusionVisuals, ("sabotage", sabotage));
            var carryVisuals = root.AddComponent<CarryVisuals>();
            Wire(carryVisuals, ("sabotage", sabotage));
            var batVisuals = root.AddComponent<BatVisuals>();
            var chainsawVisuals = root.AddComponent<ChainsawVisuals>();
            var shrinkVisuals = root.AddComponent<ShrinkVisuals>();

            spawner.Configure(maps, 1 << theater.EnvironmentLayer);
            EditorUtility.SetDirty(spawner);
            Wire(world, ("pickupSpawner", spawner));
            SetLayerMask(world, "hitMask", hitMask);
            SetLayerMask(world, "groundMask", 1 << theater.EnvironmentLayer);
            Wire(sabotage, ("controller", controller), ("state", state), ("config", config), ("world", world));
            Wire(projectiles, ("sabotage", sabotage), ("tomatoTemplate", tomatoTemplate), ("shakeBombTemplate", bombTemplate),
                ("tomatoSplatTemplate", splatTemplate), ("shakePuffTemplate", puffTemplate),
                ("poopTemplate", poopTemplate), ("poopSplatTemplate", poopSplatTemplate), ("bursts", bursts),
                ("neckBombTemplate", neckBombTemplate), ("neckBlastTemplate", neckBlastTemplate),
                ("potionTemplate", potionTemplate), ("potionSplatTemplate", potionSplatTemplate));
            Wire(pickupVisuals, ("sabotage", sabotage));
            WireArray(pickupVisuals, "variantTemplates",
                new Object[] { crateTemplate, cabbageTemplate, bigTomatoTemplate, poopPileTemplate, batPickupTemplate, bombPickupTemplate, needlePickupTemplate, serumPickupTemplate, coinTemplate, neckBombPickupTemplate, potionPickupTemplate, chainsawPickupTemplate });
            Wire(clouds, ("sabotage", sabotage), ("template", smokeTemplate));
            Wire(items, ("sabotage", sabotage));
            Wire(batVisuals, ("sabotage", sabotage), ("cameraController", cameraController), ("batTemplate", batTemplate),
                ("firstPersonArms", cameraController.GetComponent<FirstPersonArms>()));
            Wire(chainsawVisuals, ("sabotage", sabotage), ("cameraController", cameraController), ("chainsawTemplate", chainsawTemplate),
                ("firstPersonArms", cameraController.GetComponent<FirstPersonArms>()));
            Wire(shrinkVisuals, ("sabotage", sabotage), ("cameraController", cameraController));
            Wire(aim, ("sabotage", sabotage), ("roster", roster), ("cameraController", cameraController),
                ("viewCamera", cameraController.GetComponent<Camera>()), ("visuals", projectiles), ("items", items),
                ("aimAction", ActionReference("Sabotage", "Aim")), ("throwAction", ActionReference("Sabotage", "Throw")),
                ("dropAction", ActionReference("Sabotage", "DropItem")));
            SetLayerMask(aim, "aimMask", hitMask);
            Wire(pickupInput, ("sabotage", sabotage), ("state", state), ("roster", roster), ("pickUpAction", ActionReference("Sabotage", "PickUp")));
            Wire(shake, ("sabotage", sabotage), ("state", state), ("cameraController", cameraController));

            return new SabotageRefs { Controller = sabotage, Aim = aim, Pickups = pickupInput, Items = items, Shake = shake };
        }

        /// <summary>A one-shot spray of small soft droplets (tinted per burst) that arc down under gravity and shrink away.</summary>
        private static ParticleSystem BuildBurstTemplate(Transform parent)
        {
            var go = new GameObject("Burst Template");
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.gravityModifier = 1.1f;
            main.maxParticles = 80;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 0f;

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 0.06f;

            ParticleSystem.SizeOverLifetimeModule size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.7f, 0.8f), new Keyframe(1f, 0f)));

            // Round droplets: the smoke material's lumpy edge turns small particles into triangles, so this one has none.
            const string path = MaterialFolder + "/BurstPuff.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/SmokePuff"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Wobble", 0f);
            material.SetFloat("_Softness", 0.35f);
            EditorUtility.SetDirty(material);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            go.SetActive(false);
            return system;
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
            ammo.rectTransform.sizeDelta = new Vector2(430f, 82f);
            ammo.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            AddVerticalLayout(ammo.gameObject, 6, 4f, TextAnchor.MiddleCenter);

            RectTransform slotRow = CreateRect("Item Bar", ammo.transform);
            AddHorizontalLayout(slotRow.gameObject, 0, 6f, TextAnchor.MiddleCenter);
            Size(slotRow, height: 40f);
            var bar = slotRow.gameObject.AddComponent<ItemBar>();
            Image slot = CreatePanel("Slot", slotRow, new Color(1f, 1f, 1f, 0.12f));
            slot.raycastTarget = false;
            Size(slot, 260f, 38f);
            AddHorizontalLayout(slot.gameObject, 6, 6f);
            TMP_Text slotName = CreateText("Name", slot.transform, string.Empty, 16f, FontStyles.Bold, TextAlignmentOptions.MidlineLeft);
            slotName.textWrappingMode = TextWrappingModes.NoWrap;
            Size(slotName, height: 32f, flexibleWidth: 1f);
            TMP_Text slotCount = CreateText("Count", slot.transform, string.Empty, 20f, FontStyles.Bold, TextAlignmentOptions.MidlineRight);
            Size(slotCount, 36f, 32f);
            Wire(bar, ("sabotage", refs.Controller), ("selection", refs.Items), ("background", slot), ("itemName", slotName), ("count", slotCount));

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

        /// <summary>A banner under the mission panel while the local player's controls are reversed.</summary>
        private static void CreateConfusionHud(Transform parent, SabotageController sabotage)
        {
            Image panel = CreatePanel("Confusion Banner", parent, new Color(0.25f, 0.55f, 0.15f, 0.8f));
            panel.raycastTarget = false;
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            panel.rectTransform.pivot = new Vector2(0.5f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(560f, 40f);
            panel.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, -(SideTop + 100f));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = 0f;
            TMP_Text label = CreateText("Text", panel.transform, string.Empty, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(label.rectTransform);
            var hud = panel.gameObject.AddComponent<ConfusionHud>();
            Wire(hud, ("sabotage", sabotage), ("panel", group), ("label", label));
        }

        /// <summary>A banner under the confusion banner while the local player's legs are cut off and movement is locked.</summary>
        private static void CreateLegsCutHud(Transform parent, SabotageController sabotage)
        {
            Image panel = CreatePanel("Legs Cut Banner", parent, new Color(0.75f, 0.25f, 0.15f, 0.85f));
            panel.raycastTarget = false;
            panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            panel.rectTransform.pivot = new Vector2(0.5f, 1f);
            panel.rectTransform.sizeDelta = new Vector2(560f, 40f);
            panel.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, -(SideTop + 148f));
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = 0f;
            TMP_Text label = CreateText("Text", panel.transform, string.Empty, 18f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(label.rectTransform);
            var hud = panel.gameObject.AddComponent<LegsCutHud>();
            Wire(hud, ("sabotage", sabotage), ("panel", group), ("label", label));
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
            // A needle hit: one half of the screen goes black (the left or right eye), until the turn ends.
            RectTransform blindRoot = CreateRect("One Eye Blind", canvas.transform);
            Stretch(blindRoot);
            (GameObject leftHalf, Image leftEdge) = BlindHalf("Left Half", blindRoot, left: true);
            (GameObject rightHalf, Image rightEdge) = BlindHalf("Right Half", blindRoot, left: false);
            var blind = blindRoot.gameObject.AddComponent<OneEyeBlind>();
            Wire(blind, ("sabotage", sabotage), ("leftHalf", leftHalf), ("rightHalf", rightHalf), ("leftEdge", leftEdge), ("rightEdge", rightEdge));

            var blink = eyelids.gameObject.AddComponent<EyelidBlink>();
            Wire(blink, ("sabotage", sabotage), ("topLid", topLid), ("bottomLid", bottomLid), ("topImage", topImage), ("bottomImage", bottomImage));
        }

        private const string SyringePrefabPath = "Assets/Syringe_With_Water/Prefabs/Syringe_With_Water.prefab";
        private const string FlaskPrefabPath = "Assets/StylizedFlasks/URP/Prefabs/Flasks_02.prefab";

        /// <summary>Puts a supplied model prefab under <paramref name="parent"/>; false (nothing placed) if it is not in the project.</summary>
        private static bool PlaceModel(string path, Transform parent, Vector3 localPosition, Quaternion localRotation, float scale, Material material = null)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                return false;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetLocalPositionAndRotation(localPosition, localRotation);
            instance.transform.localScale = Vector3.one * scale;
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(collider);
            if (material != null)
            {
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                    renderer.sharedMaterial = material;
            }
            return true;
        }

        /// <summary>The supplied flask, tinted and made to glow purple (the pack's flasks are teal, red and green).</summary>
        private static Material SerumFlaskMaterial()
        {
            var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/StylizedFlasks/URP/Materials/M_Flask_02.mat");
            if (source == null)
                return null;

            const string path = MaterialFolder + "/Serum_Flask.mat";
            AssetDatabase.DeleteAsset(path);
            var material = new Material(source);
            material.SetColor("_BaseColor", new Color(1f, 0.28f, 1f));
            material.SetColor("_Color", new Color(1f, 0.28f, 1f));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(1f, 0.08f, 1f) * 1.7f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Half the screen in black with a soft edge towards the middle (the blinded eye).</summary>
        private static (GameObject, Image) BlindHalf(string name, Transform parent, bool left)
        {
            RectTransform half = CreateRect(name, parent);
            half.anchorMin = new Vector2(left ? 0f : 0.5f, 0f);
            half.anchorMax = new Vector2(left ? 0.5f : 1f, 1f);
            half.offsetMin = half.offsetMax = Vector2.zero;
            Image body = CreateImage("Body", half, Color.black, false);
            Stretch(body.rectTransform);

            // The soft edge sits just past the middle line, fading towards the seeing eye.
            Image edge = CreateImage("Edge", half, Color.white, false);
            edge.color = Color.black;
            edge.rectTransform.anchorMin = new Vector2(left ? 1f : 0f, 0f);
            edge.rectTransform.anchorMax = new Vector2(left ? 1f : 0f, 1f);
            edge.rectTransform.pivot = new Vector2(left ? 0f : 1f, 0.5f);
            edge.rectTransform.sizeDelta = new Vector2(120f, 0f);
            edge.rectTransform.anchoredPosition = Vector2.zero;
            if (!left)
                edge.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            return (half.gameObject, edge);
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
