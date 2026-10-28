using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Scrubble.EditorTools
{
    /// <summary>Accessory prefabs and catalog, the avatar preview rig, and the Customize panel.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string AccessoryFolder = PrefabFolder + "/Accessories";
        private const string AccessoryCatalogPath = ConfigFolder + "/AccessoryCatalog.asset";
        private const string PreviewTexturePath = ArtFolder + "/AvatarPreview.renderTexture";
        private const string PreviewLayerName = "Preview";

        /// <summary>Builds the accessories (always in this order: never reorder, only append): four hats, then glasses, a mask, a watch and a bow tie.</summary>
        private static AccessoryCatalog BuildAccessories()
        {
            if (!AssetDatabase.IsValidFolder(AccessoryFolder))
                AssetDatabase.CreateFolder(PrefabFolder, "Accessories");

            Material partyPink = ToonMaterial("Toon_PartyHat", new Color(0.95f, 0.35f, 0.65f), outline: 0.012f);
            Material yellow = ToonMaterial("Toon_PomPom", new Color(1f, 0.85f, 0.25f), outline: 0.012f);
            Material capBlue = ToonMaterial("Toon_Cap", new Color(0.25f, 0.5f, 0.95f), outline: 0.012f);
            Material capRed = ToonMaterial("Toon_CapBrim", new Color(0.9f, 0.25f, 0.2f), outline: 0.012f);
            Material metal = ToonMaterial("Toon_Metal", new Color(0.7f, 0.72f, 0.76f), outline: 0.012f);
            Material bulb = ToonMaterial("Toon_Bulb", new Color(1f, 0.3f, 0.25f), outline: 0.012f);
            Material black = ToonMaterial("Toon_TopHat", new Color(0.12f, 0.12f, 0.14f), outline: 0.012f);
            Mesh cone = SaveMesh(ConeMesh.Create(0.11f, 0.3f), ArtFolder + "/Cone.asset");

            var entries = new List<AccessoryCatalog.Entry>
            {
                SaveAccessory("party_hat", "Party hat", hat =>
                {
                    Transform body = Piece(PrimitiveType.Cube, hat, new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0f, -12f), Vector3.one, partyPink);
                    body.GetComponent<MeshFilter>().sharedMesh = cone;
                    Piece(PrimitiveType.Sphere, body, new Vector3(0f, 0.3f, 0f), Vector3.zero, Vector3.one * 0.06f, yellow);
                }),
                SaveAccessory("propeller_cap", "Propeller cap", cap =>
                {
                    Piece(PrimitiveType.Sphere, cap, Vector3.zero, Vector3.zero, new Vector3(0.32f, 0.16f, 0.32f), capBlue);
                    Piece(PrimitiveType.Sphere, cap, new Vector3(0f, 0f, 0.15f), Vector3.zero, new Vector3(0.2f, 0.025f, 0.16f), capRed);
                    Piece(PrimitiveType.Cylinder, cap, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.03f, 0.04f, 0.03f), metal);
                    Transform propeller = Pivot("Propeller", cap, new Vector3(0f, 0.15f, 0f));
                    propeller.gameObject.AddComponent<Spinner>();
                    Piece(PrimitiveType.Cube, propeller, Vector3.zero, Vector3.zero, new Vector3(0.3f, 0.012f, 0.06f), capRed);
                    Piece(PrimitiveType.Cube, propeller, Vector3.zero, Vector3.zero, new Vector3(0.06f, 0.012f, 0.3f), yellow);
                    Piece(PrimitiveType.Sphere, propeller, Vector3.zero, Vector3.zero, Vector3.one * 0.045f, metal);
                }),
                SaveAccessory("robot_antenna", "Robot antenna", antenna =>
                {
                    Piece(PrimitiveType.Sphere, antenna, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(0.12f, 0.05f, 0.12f), metal);
                    Piece(PrimitiveType.Cylinder, antenna, new Vector3(0f, 0.12f, 0f), Vector3.zero, new Vector3(0.025f, 0.11f, 0.025f), metal);
                    Piece(PrimitiveType.Sphere, antenna, new Vector3(0f, 0.25f, 0f), Vector3.zero, Vector3.one * 0.08f, bulb);
                }),
                SaveAccessory("top_hat", "Tiny top hat", hat =>
                {
                    Piece(PrimitiveType.Cylinder, hat, new Vector3(0f, 0.01f, 0f), Vector3.zero, new Vector3(0.28f, 0.008f, 0.28f), black);
                    Piece(PrimitiveType.Cylinder, hat, new Vector3(0f, 0.1f, 0f), Vector3.zero, new Vector3(0.18f, 0.09f, 0.18f), black);
                    Piece(PrimitiveType.Cylinder, hat, new Vector3(0f, 0.035f, 0f), Vector3.zero, new Vector3(0.185f, 0.02f, 0.185f), capRed);
                })
            };
            entries.AddRange(BuildPlaceAccessories());

            var catalog = LoadOrCreate<AccessoryCatalog>(AccessoryCatalogPath);
            catalog.SetEntries(entries.ToArray());
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static AccessoryCatalog.Entry SaveAccessory(string id, string displayName, Action<Transform> build, AccessorySocket socket = AccessorySocket.Head)
        {
            var root = new GameObject(displayName);
            build(root.transform);
            string path = $"{AccessoryFolder}/{id}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return new AccessoryCatalog.Entry { Id = id, DisplayName = displayName, Prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path), Socket = socket };
        }

        /// <summary>A primitive without a collider, positioned, rotated and scaled under <paramref name="parent"/>.</summary>
        private static Transform Piece(PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 localEuler, Vector3 scale, Material material)
        {
            GameObject piece = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPosition;
            piece.transform.localEulerAngles = localEuler;
            piece.transform.localScale = scale;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            return piece.transform;
        }

        /// <summary>
        /// A display-only avatar far outside the level on its own layer, with a camera rendering it into a texture for
        /// the Customize panel. Scenes without their own lighting (the menu) get a light for it.
        /// </summary>
        private static AvatarPreview BuildAvatarPreview(bool addLight)
        {
            int layer = EnsureLayer(PreviewLayerName);
            var avatarConfig = AssetDatabase.LoadAssetAtPath<AvatarConfig>(AvatarConfigPath);
            var catalog = AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(AccessoryCatalogPath);

            var root = new GameObject("Avatar Preview");
            root.transform.position = new Vector3(200f, 0f, 0f);
            var model = new GameObject("Model");
            model.transform.SetParent(root.transform, false);
            model.transform.localRotation = Quaternion.Euler(0f, 25f, 0f); // Three-quarter view of the face.
            AvatarRig rig = BuildAvatarVisuals(model, avatarConfig);

            var texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(PreviewTexturePath);
            if (texture == null)
            {
                texture = new RenderTexture(512, 512, 24) { name = "AvatarPreview" };
                AssetDatabase.CreateAsset(texture, PreviewTexturePath);
            }

            var cameraObject = new GameObject("Preview Camera");
            cameraObject.transform.SetParent(root.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 0.85f, 2.9f);
            cameraObject.transform.LookAt(root.transform.position + new Vector3(0f, 0.7f, 0f));
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.2f, 0.22f, 0.3f);
            camera.fieldOfView = 30f;
            camera.cullingMask = 1 << layer;
            camera.targetTexture = texture;

            if (addLight)
            {
                var light = new GameObject("Preview Light").AddComponent<Light>();
                light.type = LightType.Point; // Local to the preview: the menu background (the theater) has its own lights.
                light.range = 14f;
                light.intensity = 25f;
                light.transform.SetParent(root.transform, false);
                light.transform.localPosition = new Vector3(-1.5f, 3f, 3.5f);
            }

            SetLayerRecursively(root, layer);
            var preview = root.AddComponent<AvatarPreview>();
            Wire(preview, ("rig", rig), ("catalog", catalog), ("previewCamera", camera));
            return preview;
        }

        /// <summary>The Customize window (character picture on the left, colour and accessory on the right), opened by any of <paramref name="openButtons"/>.</summary>
        private static CustomizePanel CreateCustomizePanel(Transform parent, AvatarPreview preview, params Button[] openButtons)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(AccessoryCatalogPath);
            Kit kit = LoadKit();
            WindowParts window = KitWindow(kit, parent, "Customize Panel", MatchText.Customize, null, MatchText.Cancel);
            // Opens over other windows (host, lobby): fully opaque, so their titles do not show through.
            Color solid = window.Dim.color;
            solid.a = 1f;
            window.Dim.color = solid;
            var panel = window.Holder.gameObject.AddComponent<CustomizePanel>();

            // The picture (drag it to turn the character) with the Spin button under it.
            RectTransform previewColumn = CreateRect("Preview Column", window.Content);
            previewColumn.anchorMin = Vector2.zero;
            previewColumn.anchorMax = new Vector2(0f, 1f);
            previewColumn.pivot = new Vector2(0f, 0.5f);
            previewColumn.sizeDelta = new Vector2(440f, 0f);
            previewColumn.anchoredPosition = Vector2.zero;
            RawImage previewImage = CreateRawImage("Preview", previewColumn, true);
            Corner(previewImage.rectTransform, new Vector2(0f, 1f), new Vector2(440f, 440f), Vector2.zero);
            var drag = previewImage.gameObject.AddComponent<PreviewDrag>();
            Wire(drag, ("preview", preview));
            GlowButton spin = KitButton(kit, "Spin", previewColumn, MatchText.Spin, highlight: false, fontSize: 30f);
            Corner(spin.targetGraphic.rectTransform, new Vector2(0f, 1f), new Vector2(440f, 72f), new Vector2(0f, -460f));

            // Colour and accessory, in a page that scrolls if it ever does not fit.
            RectTransform controls = CreateRect("Controls", window.Content);
            Place(controls, Vector2.zero, Vector2.one, 480f, 0f, 0f, 0f);
            RectTransform list = KitScrollPage(kit, "Controls Page", controls, 6f, out ScrollRect _);
            int row = 0;
            KitSection(kit, list, MatchText.Colour);
            BarSlider red = AddChannelSlider(kit, list, ref row, "R", new Color(0.9f, 0.3f, 0.3f));
            BarSlider green = AddChannelSlider(kit, list, ref row, "G", new Color(0.3f, 0.85f, 0.4f));
            BarSlider blue = AddChannelSlider(kit, list, ref row, "B", new Color(0.35f, 0.55f, 0.95f));

            KitRow(kit, list, "Hex", row++, out RectTransform hexHost, 400f);
            Image swatch = KitPanel("Swatch", hexHost, Color.white);
            Place(swatch.rectTransform, Vector2.zero, new Vector2(0f, 1f), 0f, 2f, 0f, 2f);
            swatch.rectTransform.sizeDelta = new Vector2(110f, swatch.rectTransform.sizeDelta.y);
            RectTransform hexInputHost = CreateRect("Input Host", hexHost);
            Place(hexInputHost, Vector2.zero, Vector2.one, 130f, 0f, 0f, 0f);
            TMP_InputField hex = KitInputField(kit, hexInputHost, "#RRGGBB");
            hex.characterLimit = 7;

            KitRow(kit, list, MatchText.ColourPresets, row++, out RectTransform presetHost, 400f);
            AddHorizontalLayout(presetHost.gameObject, 0, 8f, TextAnchor.MiddleLeft);
            Button presetTemplate = CreateSimpleButton("Preset Template", presetHost, Vector2.zero, Color.white);
            Size(presetTemplate, 40f, 40f);

            KitSection(kit, list, MatchText.Accessory);
            RectTransform accessories = CreateRect("Accessories", list);
            var grid = accessories.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(208f, 56f);
            grid.spacing = new Vector2(8f, 8f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            Size(accessories, height: 3 * 64f);
            GlowButton accessoryTemplate = KitButton(kit, "Accessory Template", accessories, "-", highlight: false, fontSize: 24f);

            GlowButton done = KitButton(kit, "Done", previewColumn, MatchText.Done, highlight: true, fontSize: 36f);
            Corner(done.targetGraphic.rectTransform, new Vector2(0f, 1f), new Vector2(440f, 76f), new Vector2(0f, -548f));

            Wire(panel, ("window", window.Window), ("style", kit.Style), ("preview", preview), ("previewImage", previewImage), ("catalog", catalog),
                ("redSlider", red), ("greenSlider", green), ("blueSlider", blue),
                ("hexField", hex), ("swatch", swatch), ("presetTemplate", presetTemplate),
                ("accessoryTemplate", accessoryTemplate), ("spinButton", spin), ("doneButton", done));
            WireArray(panel, "openButtons", openButtons);
            AddFocusRoot(window.Dim.gameObject, 30, modal: true, first: red, cancel: window.Back);
            return panel;
        }

        private static BarSlider AddChannelSlider(Kit kit, Transform page, ref int row, string label, Color fill)
        {
            BarSlider slider = AddSlider(kit, page, ref row, label, null, 0f, 255f, wholeNumbers: true, controlWidth: 400f);
            slider.fillRect.GetComponent<Image>().color = fill;
            return slider;
        }
    }
}
