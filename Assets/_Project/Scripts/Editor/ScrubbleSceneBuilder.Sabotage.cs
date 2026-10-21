using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>Sabotage: network controller, theater hooks, placeholder props, HUD, splat overlay and settings panel.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private struct SabotageRefs
        {
            public SabotageController Controller;
            public ThrowAim Aim;
            public PickupInput Pickups;
        }

        /// <summary>Adds the controller to the match object and builds the local/world pieces around it.</summary>
        private static SabotageRefs BuildSabotage(GameObject match, MatchController controller, MatchNetworkState state, MatchRoster roster,
            CameraModeController cameraController, TheaterRefs theater)
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<SabotageConfig>(SabotageConfigPath);
            int avatarLayer = EnsureLayer(AvatarLayerName);
            int hitMask = (1 << theater.EnvironmentLayer) | (1 << avatarLayer);

            var sabotage = match.AddComponent<SabotageController>();

            var root = new GameObject("Sabotage");
            var spawner = root.AddComponent<PickupSpawner>();
            var world = root.AddComponent<TheaterSabotageWorld>();
            var aim = root.AddComponent<ThrowAim>();
            var pickupInput = root.AddComponent<PickupInput>();
            root.AddComponent<SfxPlayer>();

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

            spawner.Configure(theater.PickupSurfaces, theater.Bounds, 1 << theater.EnvironmentLayer);
            UnityEditor.EditorUtility.SetDirty(spawner);
            Wire(world, ("pickupSpawner", spawner));
            SetLayerMask(world, "hitMask", hitMask);
            Wire(sabotage, ("controller", controller), ("state", state), ("config", config), ("world", world));
            Wire(projectiles, ("sabotage", sabotage), ("tomatoTemplate", tomatoTemplate), ("shakeBombTemplate", bombTemplate),
                ("tomatoSplatTemplate", splatTemplate), ("shakePuffTemplate", puffTemplate));
            Wire(pickupVisuals, ("sabotage", sabotage));
            WireArray(pickupVisuals, "variantTemplates", new Object[] { crateTemplate, cabbageTemplate, bigTomatoTemplate });
            Wire(aim, ("sabotage", sabotage), ("roster", roster), ("cameraController", cameraController),
                ("viewCamera", cameraController.GetComponent<Camera>()), ("visuals", projectiles),
                ("aimAction", ActionReference("Sabotage", "Aim")), ("throwAction", ActionReference("Sabotage", "Throw")),
                ("throwShakeAction", ActionReference("Sabotage", "ThrowShake")));
            SetLayerMask(aim, "aimMask", hitMask);
            Wire(pickupInput, ("sabotage", sabotage), ("state", state), ("pickUpAction", ActionReference("Sabotage", "PickUp")));
            Wire(shake, ("sabotage", sabotage), ("state", state), ("cameraController", cameraController));

            return new SabotageRefs { Controller = sabotage, Aim = aim, Pickups = pickupInput };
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

            Image ammo = CreatePanel("Ammo Panel", holder, HudPanelColor);
            ammo.raycastTarget = false;
            ammo.rectTransform.anchorMin = ammo.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            ammo.rectTransform.pivot = new Vector2(0.5f, 0f);
            ammo.rectTransform.sizeDelta = new Vector2(560f, 92f);
            ammo.rectTransform.anchoredPosition = new Vector2((LeftPanelWidth - RightPanelWidth) * 0.5f, Margin);
            AddVerticalLayout(ammo.gameObject, 10, 2f, TextAnchor.MiddleCenter);
            TMP_Text ammoText = CreateText("Ammo", ammo.transform, string.Empty, 26f, FontStyles.Bold, TextAlignmentOptions.Center);
            Size(ammoText, height: 38f);
            TMP_Text status = CreateText("Status", ammo.transform, string.Empty, 19f, FontStyles.Italic, TextAlignmentOptions.Center);
            Size(status, height: 28f);

            Image prompt = CreatePanel("Pickup Prompt", holder, HudPanelColor);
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
                ("ammoPanel", ammo.gameObject), ("ammoText", ammoText), ("statusText", status), ("pickupPrompt", prompt.gameObject),
                ("pickupText", promptText), ("feedbackText", feedback));
        }

        /// <summary>Its own canvas above the HUD, with no raycaster, so splats never block clicks.</summary>
        private static void CreateSabotageOverlay(SabotageController sabotage, MatchNetworkState state)
        {
            Canvas canvas = CreateCanvas("Sabotage Overlay", 20);
            Object.DestroyImmediate(canvas.GetComponent<GraphicRaycaster>());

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
        }

        /// <summary>The player's own settings dialog (menu and in-game), opened by <paramref name="openButton"/>.</summary>
        private static void CreateSettingsPanel(Transform parent, Button openButton)
        {
            RectTransform holder = CreateRect("Settings Panel", parent);
            Stretch(holder);
            var panel = holder.gameObject.AddComponent<SettingsPanel>();

            Image dim = CreateImage("Dim", holder, DimColor);
            Stretch(dim.rectTransform);
            Image box = CreatePanel("Box", dim.transform, OverlayColor);
            box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(560f, 320f);
            AddVerticalLayout(box.gameObject, 28, 14f);

            Size(CreateText("Title", box.transform, MatchText.Settings, 34f, FontStyles.Bold), height: 46f);
            Size(CreateText("Accessibility", box.transform, MatchText.Accessibility, 24f, FontStyles.Bold), height: 34f);
            Toggle shake = CreateToggle("Screen Shake", box.transform, MatchText.ScreenShakeOption);
            Size(shake, height: 40f);
            Size(CreateRect("Spacer", box.transform), flexibleHeight: 1f);

            RectTransform buttons = CreateRect("Buttons", box.transform);
            AddHorizontalLayout(buttons.gameObject, 0, 0f, TextAnchor.MiddleCenter);
            Size(buttons, height: 56f);
            Button close = CreateTextButton("Close", buttons, MatchText.Close, Vector2.zero);
            Size(close, 200f, 52f);

            Wire(panel, ("openButton", openButton), ("root", dim.gameObject), ("closeButton", close), ("screenShakeToggle", shake));
        }
    }
}
