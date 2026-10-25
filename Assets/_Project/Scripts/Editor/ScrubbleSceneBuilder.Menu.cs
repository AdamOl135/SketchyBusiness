using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Game;
using Scrubble.UI;
using Scrubble.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    public static partial class ScrubbleSceneBuilder
    {
        private static void BuildMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateBootstrapGuard();
            CreateCamera();
            CreateEventSystem();
            AvatarPreview preview = BuildAvatarPreview(addLight: true);
            TitleScreenDirector director = BuildTitleBackground();

            // No solid background: the theater shows behind the panels.
            Canvas canvas = CreateCanvas("Menu Canvas");

            // A dark band behind the title: it sits over the bright board and would not be readable otherwise.
            Image banner = CreatePanel("Title Banner", canvas.transform, new Color(0.08f, 0.09f, 0.18f, 0.82f));
            banner.raycastTarget = false;
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = banner.rectTransform.pivot = new Vector2(0.5f, 1f);
            banner.rectTransform.sizeDelta = new Vector2(980f, 112f);
            banner.rectTransform.anchoredPosition = new Vector2(0f, -52f);

            TMP_Text title = CreateText("Title", canvas.transform, MatchText.GameTitle, 72f, FontStyles.Bold, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), 0f, -170f, 0f, 60f);

            // Left: name, join, host.
            Image left = CreatePanel("Play Panel", canvas.transform, ThemeColor.Panel);
            Place(left.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 0f, 0f);
            left.rectTransform.anchorMin = left.rectTransform.anchorMax = left.rectTransform.pivot = new Vector2(0f, 0.5f);
            left.rectTransform.sizeDelta = new Vector2(500f, 620f);
            left.rectTransform.anchoredPosition = new Vector2(24f, -60f);
            left.color = new Color(left.color.r, left.color.g, left.color.b, 0.9f);
            AddVerticalLayout(left.gameObject, 32, 12f);

            Size(CreateText("Name Label", left.transform, MatchText.YourName, 22f), height: 30f);
            RectTransform nameRow = CreateRect("Name Row", left.transform);
            AddHorizontalLayout(nameRow.gameObject, 0, 12f);
            Size(nameRow, height: 52f);
            TMP_InputField nameField = CreateInputField("Name Field", nameRow, MatchText.YourName, 24f);
            Size(nameField, height: 52f, flexibleWidth: 1f);
            Button customize = CreateTextButton("Customize Button", nameRow, MatchText.Customize, Vector2.zero, 20f);
            Size(customize, 150f, 52f);

            Size(CreateText("Join Label", left.transform, MatchText.JoinCodeOrIp, 22f), height: 30f);
            TMP_InputField joinField = CreateInputField("Join Field", left.transform, MatchText.JoinPlaceholder, 24f);
            Size(joinField, height: 52f);

            Button joinButton = CreateTextButton("Join Button", left.transform, MatchText.Join, Vector2.zero, 26f);
            Size(joinButton, height: 60f);

            Size(CreateRect("Spacer", left.transform), height: 16f);
            RectTransform hostRow = CreateRect("Host Row", left.transform);
            AddHorizontalLayout(hostRow.gameObject, 0, 12f);
            Size(hostRow, height: 60f);
            Button hostButton = CreateTextButton("Host Button", hostRow, MatchText.HostAGame, Vector2.zero, 26f);
            Size(hostButton, height: 60f, flexibleWidth: 1f);
            Button viewButton = CreateTextButton("View Button", hostRow, MatchText.ViewButton(ViewMode.ThirdPerson), Vector2.zero, 18f);
            Size(viewButton, 190f, 60f);

            TMP_Text status = CreateText("Status", left.transform, string.Empty, 20f, FontStyles.Italic);
            Size(status, height: 90f);

            // Right: LAN games.
            Image right = CreatePanel("LAN Panel", canvas.transform, ThemeColor.Panel);
            Place(right.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), 0f, 0f, 0f, 0f);
            right.rectTransform.anchorMin = right.rectTransform.anchorMax = right.rectTransform.pivot = new Vector2(1f, 0.5f);
            right.rectTransform.sizeDelta = new Vector2(500f, 620f);
            right.rectTransform.anchoredPosition = new Vector2(-24f, -60f);
            right.color = new Color(right.color.r, right.color.g, right.color.b, 0.9f);
            AddVerticalLayout(right.gameObject, 32, 12f);

            Size(CreateText("LAN Title", right.transform, SessionMessages.SearchingLan, 26f, FontStyles.Bold), height: 36f);
            RectTransform listContent = CreateScrollList("LAN List", right.transform, out ScrollRect scroll);
            Size(scroll, flexibleHeight: 1f);
            Button template = CreateTextButton("Listing Template", listContent, "Game", Vector2.zero, 22f);
            template.GetComponentInChildren<TMP_Text>().alignment = TextAlignmentOptions.MidlineLeft;
            Size(template, height: 52f);
            TMP_Text empty = CreateText("No Games", right.transform, SessionMessages.NoLanGames, 20f, FontStyles.Italic);
            Size(empty, height: 30f);

            Button settings = CreateTextButton("Settings Button", canvas.transform, MatchText.Settings, Vector2.zero, 22f);
            Place((RectTransform)settings.transform, Vector2.one, Vector2.one, 0f, 0f, 0f, 0f);
            ((RectTransform)settings.transform).sizeDelta = new Vector2(180f, 56f);
            ((RectTransform)settings.transform).anchoredPosition = new Vector2(-(Margin + 90f), -(Margin + 28f));

            AddFocusRoot(canvas.gameObject, 0, modal: true, first: hostButton);
            var menu = canvas.gameObject.AddComponent<MenuScreen>();
            Wire(menu,
                ("nameField", nameField), ("joinField", joinField), ("hostButton", hostButton), ("joinButton", joinButton),
                ("viewButton", viewButton), ("viewLabel", viewButton.GetComponentInChildren<TMP_Text>()),
                ("rules", AssetDatabase.LoadAssetAtPath<MatchRulesConfig>(MatchRulesPath)),
                ("statusText", status), ("listingContainer", listContent), ("listingTemplate", template), ("noListingsText", empty));

            CreateCustomizePanel(canvas.transform, preview, customize);
            CreateSettingsPanel(canvas.transform, settings);

            // The greeting plays again whenever Customize or Settings closes.
            Transform customizeDim = canvas.transform.Find("Customize Panel/Dim");
            Transform settingsDim = canvas.transform.Find("Settings Panel/Dim");
            WireArray(director, "overlays", new Object[] { customizeDim != null ? customizeDim.gameObject : null, settingsDim != null ? settingsDim.gameObject : null });
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }

        // The two characters as the owner posed them in the theater (position, turn, colour, accessory 1 = party hat, 2 = propeller cap),
        // and the camera framing of that shot.
        private static readonly Vector3 TitleCameraPosition = new(-3.81f, 0.96f, -6.53f);
        private static readonly Vector3 TitleCameraEuler = new(358.8f, 23f, 0f);
        private const float TitleCameraFieldOfView = 60f;

        /// <summary>
        /// The living background of the title screen: the theater, two characters, the camera on the posed shot and the director that
        /// makes one wave and writes "Welcome!" on the board. Without the theater prefab (not built yet) the menu just has a plain background.
        /// </summary>
        private static TitleScreenDirector BuildTitleBackground()
        {
            var theaterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TheaterPrefabPath);
            Camera camera = Camera.main;
            camera.transform.SetPositionAndRotation(TitleCameraPosition, Quaternion.Euler(TitleCameraEuler));
            camera.fieldOfView = TitleCameraFieldOfView;
            camera.nearClipPlane = 0.1f;
            // Shifted a little so the posed shot sits in the free middle between the two menu panels.
            camera.usePhysicalProperties = true;
            camera.gateFit = Camera.GateFitMode.Vertical;
            camera.sensorSize = new Vector2(36f, 24f);
            camera.focalLength = 12f / Mathf.Tan(TitleCameraFieldOfView * 0.5f * Mathf.Deg2Rad); // The same vertical field of view as before.
            camera.lensShift = new Vector2(-0.035f, 0f);
            camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            AddPostProcessingVolume();
            if (theaterPrefab == null)
                return new GameObject("Title Director").AddComponent<TitleScreenDirector>();

            var theater = (GameObject)PrefabUtility.InstantiatePrefab(theaterPrefab);
            theater.name = "Theater";

            var avatarConfig = AssetDatabase.LoadAssetAtPath<AvatarConfig>(AvatarConfigPath);
            AvatarRig blue = TitleCharacter("Title Character (Waving)", new Vector3(-2.83f, 0.03f, 1.19f), 186.1f, avatarConfig);
            AvatarRig orange = TitleCharacter("Title Character (Propeller)", new Vector3(-2.16f, 0.01f, -4.49f), 231.4f, avatarConfig);

            var canvasObject = new GameObject("Title Board Canvas");
            var surface = canvasObject.AddComponent<CanvasSurface>();
            Wire(surface, ("config", AssetDatabase.LoadAssetAtPath<DrawingConfig>(DrawingConfigPath)),
                ("stampMaterial", AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath)),
                ("fillMaterial", AssetDatabase.LoadAssetAtPath<Material>(FillMaterialPath)));

            var director = new GameObject("Title Director").AddComponent<TitleScreenDirector>();
            Wire(director, ("map", theater.GetComponent<MapRoot>()), ("surface", surface),
                ("catalog", AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(AccessoryCatalogPath)), ("waver", blue.GetComponent<AvatarAnimator>()));
            SerializedObject serialized = new(director);
            SerializedProperty list = serialized.FindProperty("characters");
            list.arraySize = 2;
            SetTitleCharacter(list.GetArrayElementAtIndex(0), blue, new Color32(0x34, 0x9A, 0xF3, 255), 1);
            SetTitleCharacter(list.GetArrayElementAtIndex(1), orange, new Color32(0xFA, 0x84, 0x19, 255), 2);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return director;
        }

        private static AvatarRig TitleCharacter(string name, Vector3 position, float yaw, AvatarConfig config)
        {
            var root = new GameObject(name);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return BuildAvatarVisuals(root, config);
        }

        private static void SetTitleCharacter(SerializedProperty entry, AvatarRig rig, Color color, int accessory)
        {
            entry.FindPropertyRelative("Rig").objectReferenceValue = rig;
            entry.FindPropertyRelative("Color").colorValue = color;
            entry.FindPropertyRelative("Accessory").intValue = accessory;
        }
    }
}
