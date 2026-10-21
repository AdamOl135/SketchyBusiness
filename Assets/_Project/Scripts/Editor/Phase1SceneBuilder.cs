using System.IO;
using System.Linq;
using System.Reflection;
using Scrubble.Drawing;
using Scrubble.Gameplay;
using Scrubble.Networking;
using Scrubble.UI;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Rebuilds the Phase 1 sandbox: config assets (created once, never overwritten), the NetworkManager
    /// prefab, and the Main scene with every reference wired. Re-run it after changing the layout here;
    /// hand edits to Main.unity are lost when it runs. Placeholder debug UI only (final UI is Phase 5).
    /// </summary>
    public static class Phase1SceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ConfigFolder = Root + "/Config";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string SceneFolder = Root + "/Scenes";
        private const string MaterialFolder = Root + "/Materials";
        private const string ScenePath = SceneFolder + "/Main.unity";
        private const string InputActionsPath = Root + "/Input/Scrubble.inputactions";
        private const string SessionConfigPath = ConfigFolder + "/SessionConfig.asset";
        private const string DrawingConfigPath = ConfigFolder + "/DrawingConfig.asset";
        private const string PalettePath = ConfigFolder + "/ColorPalette.asset";
        private const string StampMaterialPath = MaterialFolder + "/BrushStamp.mat";
        private const string NetworkManagerPrefabPath = PrefabFolder + "/NetworkManager.prefab";

        private static readonly Color BackgroundColor = new(0.12f, 0.13f, 0.19f);
        private static readonly Color PanelColor = new(0.18f, 0.2f, 0.28f);
        private static readonly Color DebugPanelColor = new(0f, 0f, 0f, 0.55f);

        [MenuItem("Tools/Scrubble/Build Phase 1 Scene")]
        public static void Build()
        {
            EnsureFolders();

            // Create missing assets first and save: saving the prefab can reimport freshly created assets,
            // which would leave in-memory references stale. Everything is reloaded by path afterwards.
            LoadOrCreate<SessionConfig>(SessionConfigPath);
            LoadOrCreate<DrawingConfig>(DrawingConfigPath);
            LoadOrCreate<ColorPalette>(PalettePath);
            LoadOrCreateStampMaterial();
            AssetDatabase.SaveAssets();
            BuildNetworkManagerPrefab(AssetDatabase.LoadAssetAtPath<SessionConfig>(SessionConfigPath));
            AssetDatabase.SaveAssets();

            // NewScene unloads unreferenced assets, so load the references only after it.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var sessionConfig = AssetDatabase.LoadAssetAtPath<SessionConfig>(SessionConfigPath);
            var drawingConfig = AssetDatabase.LoadAssetAtPath<DrawingConfig>(DrawingConfigPath);
            var palette = AssetDatabase.LoadAssetAtPath<ColorPalette>(PalettePath);
            var stampMaterial = AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath);
            var networkManagerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(NetworkManagerPrefabPath);

            CreateCamera();
            CreateEventSystem();
            var networkManager = (GameObject)PrefabUtility.InstantiatePrefab(networkManagerPrefab, scene);

            // Canvas systems (plain MonoBehaviours, no networking).
            var systems = new GameObject("Canvas Systems");
            var surface = systems.AddComponent<CanvasSurface>();
            var painter = systems.AddComponent<CanvasPainter>();
            var tools = systems.AddComponent<DrawingToolState>();
            var input = systems.AddComponent<DrawingInputController>();

            // Networked session objects (in-scene placed NetworkObject).
            var session = new GameObject("Drawing Session");
            session.AddComponent<NetworkObject>();
            session.AddComponent<SessionPlayerRegistry>();
            var drawerRole = session.AddComponent<DrawerRole>();
            var drawingSync = session.AddComponent<DrawingNetworkSync>();

            // UI.
            Canvas canvas = CreateCanvas();
            CreateStretchedImage("Background", canvas.transform, BackgroundColor);
            CanvasView view = CreateCanvasView(canvas.transform, surface, drawingConfig);
            DrawingToolbar toolbar = CreateToolbar(canvas.transform);
            ConnectionPanel connection = CreateSidePanel(canvas.transform, out GameObject debugPanel, out TMP_Text debugText);
            var overlay = canvas.gameObject.AddComponent<DebugOverlay>();

            // Wiring.
            var sessionBehaviour = networkManager.GetComponent<NgoNetworkSession>();
            var identity = networkManager.GetComponent<DirectLocalIdentityProvider>();

            Wire(surface, ("config", drawingConfig), ("stampMaterial", stampMaterial));
            Wire(painter, ("surface", surface), ("config", drawingConfig), ("palette", palette));
            Wire(tools, ("config", drawingConfig), ("palette", palette));
            Wire(input,
                ("view", view), ("painter", painter), ("tools", tools), ("config", drawingConfig),
                ("pointAction", ActionReference("Drawing", "Point")),
                ("drawAction", ActionReference("Drawing", "Draw")),
                ("toggleEraserAction", ActionReference("Drawing", "ToggleEraser")),
                ("brushSizeUpAction", ActionReference("Drawing", "BrushSizeUp")),
                ("brushSizeDownAction", ActionReference("Drawing", "BrushSizeDown")));
            Wire(drawingSync,
                ("drawerRole", drawerRole), ("painter", painter), ("input", input),
                ("config", drawingConfig), ("palette", palette));
            Wire(toolbar, ("tools", tools), ("input", input), ("palette", palette), ("config", drawingConfig));
            Wire(connection, ("session", sessionBehaviour), ("identity", identity), ("config", sessionConfig));
            Wire(overlay,
                ("session", sessionBehaviour), ("drawerRole", drawerRole), ("drawingSync", drawingSync), ("painter", painter),
                ("panel", debugPanel), ("text", debugText),
                ("toggleAction", ActionReference("Debug", "ToggleOverlay")),
                ("passDrawerAction", ActionReference("Debug", "PassDrawerRole")));

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            RegisterInScenePlacedNetworkObjects(scene);
            ApplyProjectSettings();
            AssetDatabase.SaveAssets();

            Debug.Log($"[Scrubble] Phase 1 scene built at {ScenePath}.");
        }

        // ---------- Assets ----------

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { ConfigFolder, PrefabFolder, SceneFolder, MaterialFolder })
            {
                if (AssetDatabase.IsValidFolder(folder))
                    continue;
                string parent = Path.GetDirectoryName(folder)!.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            }
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void LoadOrCreateStampMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/BrushStamp"));
                AssetDatabase.CreateAsset(material, StampMaterialPath);
            }

            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        private static void BuildNetworkManagerPrefab(SessionConfig sessionConfig)
        {
            var root = new GameObject("NetworkManager");
            var networkManager = root.AddComponent<NetworkManager>();
            var transport = root.AddComponent<UnityTransport>();
            var configurator = root.AddComponent<DirectTransportConfigurator>();
            var identity = root.AddComponent<DirectLocalIdentityProvider>();
            var session = root.AddComponent<NgoNetworkSession>();
            var launcher = root.AddComponent<CommandLineSessionLauncher>();

            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.EnableSceneManagement = true;
            networkManager.NetworkConfig.PlayerPrefab = null;

            Wire(configurator, ("config", sessionConfig));
            Wire(session, ("config", sessionConfig), ("transportConfigurator", configurator), ("identityProvider", identity));
            Wire(launcher, ("session", session), ("identity", identity));

            PrefabUtility.SaveAsPrefabAsset(root, NetworkManagerPrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>
        /// NGO only flags a NetworkObject as in-scene placed (and gives it a stable GlobalObjectIdHash) in its
        /// editor OnValidate, and only once the scene is saved and in the build list. Objects created by code
        /// in an unsaved scene miss that, so run it now and save again.
        /// </summary>
        private static void RegisterInScenePlacedNetworkObjects(Scene scene)
        {
            MethodInfo onValidate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (onValidate == null)
            {
                Debug.LogError("[Scrubble] NetworkObject.OnValidate not found; reopen Main.unity and save it to register in-scene NetworkObjects.");
                return;
            }

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (NetworkObject networkObject in root.GetComponentsInChildren<NetworkObject>(true))
                {
                    onValidate.Invoke(networkObject, null);
                    EditorUtility.SetDirty(networkObject);
                    if (!networkObject.InScenePlaced)
                        Debug.LogError($"[Scrubble] {networkObject.name} was not registered as an in-scene placed NetworkObject.");
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static InputActionReference ActionReference(string mapName, string actionName)
        {
            InputActionReference reference = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath)
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.action.name == actionName && r.action.actionMap.name == mapName);

            if (reference == null)
                Debug.LogError($"[Scrubble] Input action {mapName}/{actionName} not found in {InputActionsPath}.");
            return reference;
        }

        private static void ApplyProjectSettings()
        {
            // Unfocused clients (MPPM players, a second build window) must keep networking and rendering.
            PlayerSettings.runInBackground = true;
            PlayerSettings.productName = "Scrubble With Friends";

            // The template's project-wide actions are replaced by Scrubble.inputactions (referenced explicitly).
            EditorBuildSettings.RemoveConfigObject("com.unity.input.settings.actions");
        }

        // ---------- Scene objects ----------

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = BackgroundColor;
            cameraObject.AddComponent<AudioListener>();
        }

        private static void CreateEventSystem()
        {
            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        private static Canvas CreateCanvas()
        {
            var canvasObject = new GameObject("UI Canvas", typeof(RectTransform));
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static CanvasView CreateCanvasView(Transform parent, CanvasSurface surface, DrawingConfig drawingConfig)
        {
            RectTransform area = CreateRect("Canvas Area", parent);
            area.anchorMin = new Vector2(0f, 0f);
            area.anchorMax = new Vector2(0.7f, 1f);
            area.offsetMin = new Vector2(32f, 150f);
            area.offsetMax = new Vector2(-16f, -32f);

            RectTransform frame = CreateRect("Canvas Frame", area);
            Stretch(frame);
            var fitter = frame.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = drawingConfig.CanvasSize.x / (float)drawingConfig.CanvasSize.y;

            RawImage artwork = CreateRawImage("Artwork Layer", frame, true);
            RawImage overlay = CreateRawImage("Overlay Layer", frame, false);

            var view = frame.gameObject.AddComponent<CanvasView>();
            Wire(view, ("surface", surface), ("artworkImage", artwork), ("overlayImage", overlay));
            return view;
        }

        private static DrawingToolbar CreateToolbar(Transform parent)
        {
            RectTransform bar = CreateRect("Toolbar", parent);
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(0.7f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(32f, 16f);
            bar.offsetMax = new Vector2(-16f, 136f);

            var group = bar.gameObject.AddComponent<CanvasGroup>();
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform colors = CreateRect("Colors", bar);
            colors.sizeDelta = new Vector2(12 * 40f, 2 * 40f);
            var grid = colors.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(36f, 36f);
            grid.spacing = new Vector2(4f, 4f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 12;
            Button colorTemplate = CreateSimpleButton("Color Template", colors, new Vector2(36f, 36f), Color.white);

            RectTransform sizes = CreateRect("Sizes", bar);
            sizes.sizeDelta = new Vector2(5 * 50f, 46f);
            var sizeLayout = sizes.gameObject.AddComponent<HorizontalLayoutGroup>();
            sizeLayout.spacing = 6f;
            sizeLayout.childControlWidth = false;
            sizeLayout.childControlHeight = false;
            sizeLayout.childForceExpandWidth = false;
            sizeLayout.childForceExpandHeight = false;
            sizeLayout.childAlignment = TextAnchor.MiddleCenter;
            Button sizeTemplate = CreateSimpleButton("Size Template", sizes, new Vector2(44f, 44f), new Color(0.85f, 0.85f, 0.9f));
            Image dot = CreateImage("Dot", sizeTemplate.transform, Color.black);
            dot.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            dot.raycastTarget = false;

            Button eraser = CreateTextButton("Eraser", bar, "Eraser", new Vector2(130f, 46f));
            Button clear = CreateTextButton("Clear", bar, "Clear", new Vector2(130f, 46f));

            var toolbar = bar.gameObject.AddComponent<DrawingToolbar>();
            Wire(toolbar,
                ("group", group), ("colorContainer", colors.transform), ("colorButtonTemplate", colorTemplate),
                ("sizeContainer", sizes.transform), ("sizeButtonTemplate", sizeTemplate),
                ("eraserButton", eraser), ("clearButton", clear));
            return toolbar;
        }

        private static ConnectionPanel CreateSidePanel(Transform parent, out GameObject debugPanel, out TMP_Text debugText)
        {
            RectTransform side = CreateRect("Side Panel", parent);
            side.anchorMin = new Vector2(0.7f, 0f);
            side.anchorMax = new Vector2(1f, 1f);
            side.offsetMin = new Vector2(16f, 16f);
            side.offsetMax = new Vector2(-32f, -32f);
            side.gameObject.AddComponent<Image>().color = PanelColor;
            AddVerticalLayout(side.gameObject, 20, 10f);

            AddLayoutHeight(CreateText("Title", side, "Scrubble - Phase 1 sandbox", 30, FontStyles.Bold).gameObject, 44f);

            RectTransform offline = CreateRect("Offline Group", side);
            AddVerticalLayout(offline.gameObject, 0, 8f);
            TMP_InputField nameField = CreateLabeledField(offline, "Name", "Your name");
            TMP_InputField addressField = CreateLabeledField(offline, "Host IP", "127.0.0.1");
            TMP_InputField portField = CreateLabeledField(offline, "Port", "7777");
            Button hostButton = CreateTextButton("Host", offline, "Host", Vector2.zero);
            AddLayoutHeight(hostButton.gameObject, 48f);
            Button joinButton = CreateTextButton("Join", offline, "Join", Vector2.zero);
            AddLayoutHeight(joinButton.gameObject, 48f);

            Button leaveButton = CreateTextButton("Leave", side, "Leave", Vector2.zero);
            AddLayoutHeight(leaveButton.gameObject, 48f);
            TMP_Text leaveLabel = leaveButton.GetComponentInChildren<TMP_Text>();

            TMP_Text status = CreateText("Status", side, "Not connected.", 20, FontStyles.Italic);
            status.textWrappingMode = TextWrappingModes.Normal;
            AddLayoutHeight(status.gameObject, 84f);

            RectTransform debugRect = CreateRect("Debug Panel", side);
            debugRect.gameObject.AddComponent<Image>().color = DebugPanelColor;
            var debugLayout = debugRect.gameObject.AddComponent<LayoutElement>();
            debugLayout.flexibleHeight = 1f;
            debugLayout.minHeight = 200f;
            debugText = CreateText("Debug Text", debugRect, "", 17, FontStyles.Normal);
            debugText.alignment = TextAlignmentOptions.TopLeft;
            debugText.textWrappingMode = TextWrappingModes.Normal;
            debugText.raycastTarget = false;
            Stretch(debugText.rectTransform, 12f);
            debugPanel = debugRect.gameObject;

            var panel = side.gameObject.AddComponent<ConnectionPanel>();
            Wire(panel,
                ("offlineGroup", offline.gameObject), ("nameField", nameField), ("addressField", addressField),
                ("portField", portField), ("hostButton", hostButton), ("joinButton", joinButton),
                ("leaveButton", leaveButton), ("leaveButtonLabel", leaveLabel), ("statusText", status));
            return panel;
        }

        // ---------- UI helpers ----------

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        private static void CreateStretchedImage(string name, Transform parent, Color color)
        {
            Image image = CreateImage(name, parent, color);
            image.raycastTarget = false;
            Stretch(image.rectTransform);
        }

        private static RawImage CreateRawImage(string name, Transform parent, bool raycastTarget)
        {
            RectTransform rect = CreateRect(name, parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = raycastTarget;
            return image;
        }

        private static Button CreateSimpleButton(string name, Transform parent, Vector2 size, Color color)
        {
            Image image = CreateImage(name, parent, color);
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.rectTransform.sizeDelta = size;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        private static Button CreateTextButton(string name, Transform parent, string label, Vector2 size)
        {
            Button button = CreateSimpleButton(name, parent, size, new Color(0.92f, 0.93f, 0.97f));
            TMP_Text text = CreateText("Label", button.transform, label, 22, FontStyles.Bold);
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.1f, 0.1f, 0.15f);
            text.raycastTarget = false;
            Stretch(text.rectTransform);
            return button;
        }

        private static TMP_Text CreateText(string name, Transform parent, string content, float fontSize, FontStyles style)
        {
            RectTransform rect = CreateRect(name, parent);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = Color.white;
            return text;
        }

        private static TMP_InputField CreateLabeledField(Transform parent, string label, string placeholder)
        {
            AddLayoutHeight(CreateText(label + " Label", parent, label, 18, FontStyles.Normal).gameObject, 24f);

            var resources = new TMP_DefaultControls.Resources
            {
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
            };
            GameObject fieldObject = TMP_DefaultControls.CreateInputField(resources);
            fieldObject.name = label + " Field";
            fieldObject.transform.SetParent(parent, false);
            AddLayoutHeight(fieldObject, 42f);

            var field = fieldObject.GetComponent<TMP_InputField>();
            field.textComponent.fontSize = 20;
            if (field.placeholder is TMP_Text placeholderText)
            {
                placeholderText.text = placeholder;
                placeholderText.fontSize = 20;
            }
            return field;
        }

        private static void AddVerticalLayout(GameObject target, int padding, float spacing)
        {
            var layout = target.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        private static void AddLayoutHeight(GameObject target, float height)
        {
            // No "??" here: a missing component is a Unity fake-null in the editor.
            if (!target.TryGetComponent(out LayoutElement element))
                element = target.AddComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
        }

        // ---------- Serialization ----------

        private static void Wire(Object target, params (string field, Object value)[] assignments)
        {
            var serialized = new SerializedObject(target);
            foreach ((string field, Object value) in assignments)
            {
                SerializedProperty property = serialized.FindProperty(field);
                if (property == null)
                {
                    Debug.LogError($"[Scrubble] {target.GetType().Name} has no serialized field '{field}'.");
                    continue;
                }
                property.objectReferenceValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
