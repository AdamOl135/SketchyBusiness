using System.IO;
using System.Linq;
using System.Reflection;
using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Game;
using Scrubble.Networking;
using Scrubble.World;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Rebuilds the placeholder scenes (Bootstrap, Menu, Game), the persistent NetworkManager prefab and the
    /// content assets, with every reference wired. Config assets are created once and never overwritten.
    /// Hand edits to the three scenes are lost when this runs; the final UI is built by hand in Phase 5.
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ConfigFolder = Root + "/Config";
        private const string ContentFolder = Root + "/Content";
        private const string PrefabFolder = Root + "/Prefabs";
        private const string SceneFolder = Root + "/Scenes";
        private const string MaterialFolder = Root + "/Materials";

        private const string BootstrapScenePath = SceneFolder + "/Bootstrap.unity";
        private const string MenuScenePath = SceneFolder + "/Menu.unity";
        private const string GameScenePath = SceneFolder + "/Game.unity";
        private const string LegacyScenePath = SceneFolder + "/Main.unity";

        private const string InputActionsPath = Root + "/Input/Scrubble.inputactions";
        private const string SessionConfigPath = ConfigFolder + "/SessionConfig.asset";
        private const string DrawingConfigPath = ConfigFolder + "/DrawingConfig.asset";
        private const string PalettePath = ConfigFolder + "/ColorPalette.asset";
        private const string MatchRulesPath = ConfigFolder + "/MatchRulesConfig.asset";
        private const string MapCatalogPath = ConfigFolder + "/MapCatalog.asset";
        private const string MapFolder = Root + "/Maps";
        private const string SabotageConfigPath = ConfigFolder + "/SabotageConfig.asset";
        private const string WordPackPath = ContentFolder + "/Words/WordPack_en.asset";
        private const string WordListPath = ContentFolder + "/Words/en/default.txt";
        private const string FilterListPath = ContentFolder + "/Filters/en.txt";
        private const string WordLibraryPath = ContentFolder + "/WordLibrary.asset";
        private const string StampMaterialPath = MaterialFolder + "/BrushStamp.mat";
        private const string FillMaterialPath = MaterialFolder + "/MaskFill.mat";
        private const string NetworkManagerPrefabPath = PrefabFolder + "/NetworkManager.prefab";

        [MenuItem("Tools/Scrubble/Build Scenes")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[Scrubble] Exit Play Mode before building scenes.");
                return;
            }

            EnsureFolders();
            ScrubbleLocalizationSetup.Ensure();
            englishKeys = null; // Reload: the table may have changed since the last build.
            CreateAssets();
            BuildAvatarPrefab();
            BuildNetworkManagerPrefab();
            AssetDatabase.SaveAssets();

            BuildBootstrapScene();
            BuildGameScene();
            BuildMenuScene(); // After the game: its background is the theater prefab and the game's post-processing profile.

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LegacyScenePath) != null)
                AssetDatabase.DeleteAsset(LegacyScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootstrapScenePath, true),
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };

            // In-scene NetworkObjects only register once their scene is saved and in the build list.
            Scene game = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            RegisterInScenePlacedNetworkObjects(game);

            ApplyProjectSettings();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapScenePath, OpenSceneMode.Single);
            Debug.Log("[Scrubble] Built Bootstrap, Menu and Game scenes.");
        }

        // ---------- Assets ----------

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { ConfigFolder, ContentFolder, ContentFolder + "/Words", PrefabFolder, SceneFolder, MaterialFolder })
            {
                if (AssetDatabase.IsValidFolder(folder))
                    continue;
                string parent = Path.GetDirectoryName(folder)!.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            }
        }

        private static void CreateAssets()
        {
            LoadOrCreate<SessionConfig>(SessionConfigPath);
            LoadOrCreate<DrawingConfig>(DrawingConfigPath);
            LoadOrCreate<ColorPalette>(PalettePath);
            LoadOrCreate<MatchRulesConfig>(MatchRulesPath);
            LoadOrCreate<SabotageConfig>(SabotageConfigPath);
            LoadOrCreate<AvatarConfig>(AvatarConfigPath);
            LoadOrCreate<CameraRigConfig>(CameraRigConfigPath);

            var pack = LoadOrCreate<WordPack>(WordPackPath);
            var packObject = new SerializedObject(pack);
            packObject.FindProperty("languageCode").stringValue = "en";
            packObject.FindProperty("displayName").stringValue = "English";
            packObject.FindProperty("wordsFile").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(WordListPath);
            packObject.ApplyModifiedPropertiesWithoutUndo();

            var library = LoadOrCreate<WordLibrary>(WordLibraryPath);
            var libraryObject = new SerializedObject(library);
            SerializedProperty packs = libraryObject.FindProperty("packs");
            packs.arraySize = 1;
            packs.GetArrayElementAtIndex(0).objectReferenceValue = pack;
            SerializedProperty filters = libraryObject.FindProperty("filterLists");
            filters.arraySize = 1;
            SerializedProperty filter = filters.GetArrayElementAtIndex(0);
            filter.FindPropertyRelative("LanguageCode").stringValue = "en";
            filter.FindPropertyRelative("Words").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(FilterListPath);
            libraryObject.ApplyModifiedPropertiesWithoutUndo();

            var material = AssetDatabase.LoadAssetAtPath<Material>(StampMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/BrushStamp"));
                AssetDatabase.CreateAsset(material, StampMaterialPath);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            if (AssetDatabase.LoadAssetAtPath<Material>(FillMaterialPath) == null)
                AssetDatabase.CreateAsset(new Material(Shader.Find("Scrubble/MaskFill")), FillMaterialPath);
            EditorUtility.SetDirty(pack);
            EditorUtility.SetDirty(library);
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

        /// <summary>The persistent session root: NetworkManager, transport, identity, session, LAN discovery, scene flow.</summary>
        private static void BuildNetworkManagerPrefab()
        {
            var sessionConfig = AssetDatabase.LoadAssetAtPath<SessionConfig>(SessionConfigPath);
            var root = new GameObject("NetworkManager");
            var networkManager = root.AddComponent<NetworkManager>();
            var transport = root.AddComponent<UnityTransport>();
            var configurator = root.AddComponent<DirectTransportConfigurator>();
            var identity = root.AddComponent<DirectLocalIdentityProvider>();
            var session = root.AddComponent<NgoNetworkSession>();
            var launcher = root.AddComponent<CommandLineSessionLauncher>();
            var beacon = root.AddComponent<LanBeacon>();
            var browser = root.AddComponent<LanBrowser>();
            var sceneFlow = root.AddComponent<SessionSceneFlow>();
            var services = root.AddComponent<SessionServices>();

            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.EnableSceneManagement = true;
            networkManager.NetworkConfig.PlayerPrefab = null; // Avatars are spawned by the Game scene's AvatarSpawner.
            networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();
            networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetworkPrefabsPath));

            Wire(configurator, ("config", sessionConfig));
            Wire(session, ("config", sessionConfig), ("transportConfigurator", configurator), ("identityProvider", identity));
            Wire(launcher, ("session", session), ("identity", identity));
            Wire(beacon, ("session", session), ("config", sessionConfig));
            Wire(browser, ("config", sessionConfig));
            Wire(sceneFlow, ("session", session), ("networkManager", networkManager));
            Wire(services,
                ("session", session), ("identity", identity), ("browser", browser), ("transport", configurator),
                ("sceneFlow", sceneFlow), ("launcher", launcher), ("config", sessionConfig));

            PrefabUtility.SaveAsPrefabAsset(root, NetworkManagerPrefabPath);
            Object.DestroyImmediate(root);
        }

        private const string SfxFolder = Root + "/Audio/Sfx";

        /// <summary>Assigns every Sfx that has a file in Audio/Sfx (named after the Sfx); the rest stay generated.</summary>
        private static void AssignSfxClips(SfxPlayer player)
        {
            var found = new System.Collections.Generic.List<(string name, AudioClip clip)>();
            foreach (Sfx sfx in System.Enum.GetValues(typeof(Sfx)))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{sfx}.ogg") ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{sfx}.wav") ?? AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{sfx}.mp3");
                if (clip != null)
                    found.Add((sfx.ToString(), clip));
            }

            var serialized = new SerializedObject(player);
            SerializedProperty clips = serialized.FindProperty("clips");
            clips.arraySize = found.Count;
            for (int i = 0; i < found.Count; i++)
            {
                SerializedProperty entry = clips.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("Name").stringValue = found[i].name;
                entry.FindPropertyRelative("Clip").objectReferenceValue = found[i].clip;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private const string MusicTrackPath = Root + "/Audio/Music/scrubble1.mp3";

        /// <summary>The game's one music track (supplied by the project owner), played through every scene.</summary>
        private static void AssignMusicTrack(MusicPlayer player)
        {
            var track = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicTrackPath);
            if (track == null)
            {
                Debug.LogWarning($"[Scrubble] No music at {MusicTrackPath}; the game will be silent.");
                return;
            }

            var serialized = new SerializedObject(player);
            serialized.FindProperty("track").objectReferenceValue = track;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Scenes ----------

        private static void BuildBootstrapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(NetworkManagerPrefabPath), scene);
            new GameObject("Bootstrap").AddComponent<BootstrapLoader>();
            // Session-wide audio and the player's settings (both survive scene loads).
            var audio = new GameObject("Audio & Settings");
            var sfx = audio.AddComponent<SfxPlayer>();
            AssignSfxClips(sfx);
            AssignMusicTrack(audio.AddComponent<MusicPlayer>());
            audio.AddComponent<PlayerSettingsApplier>();
            audio.AddComponent<GraphicsSettingsApplier>();
            audio.AddComponent<Scrubble.UI.FpsCounter>();
            audio.AddComponent<Scrubble.UI.PerfLog>();
            EditorSceneManager.SaveScene(scene, BootstrapScenePath);
        }

        private static void RegisterInScenePlacedNetworkObjects(Scene scene)
        {
            MethodInfo onValidate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (onValidate == null)
            {
                Debug.LogError("[Scrubble] NetworkObject.OnValidate not found; reopen Game.unity and save it to register in-scene NetworkObjects.");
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

        private const string HomeLogoPath = Root + "/Art/Textures/SketchyBusiness_Logo.png";
        private const string AppIconPath = Root + "/Art/Textures/SketchyBusiness_Icon.png";

        private static Sprite LoadHomeLogoSprite()
        {
            if (AssetImporter.GetAtPath(HomeLogoPath) is TextureImporter importer &&
                (importer.textureType != TextureImporterType.Sprite || !importer.alphaIsTransparency))
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(HomeLogoPath);
        }

        private static void ApplyProjectSettings()
        {
            // Unfocused clients (MPPM players, a second build window) must keep networking and rendering.
            UnityEditor.PlayerSettings.runInBackground = true;
            UnityEditor.PlayerSettings.productName = "Sketchy Business";
            Texture2D appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (appIcon != null)
            {
                if (AssetImporter.GetAtPath(AppIconPath) is TextureImporter iconImporter &&
                    (!iconImporter.alphaIsTransparency || iconImporter.mipmapEnabled))
                {
                    iconImporter.alphaIsTransparency = true;
                    iconImporter.mipmapEnabled = false;
                    iconImporter.SaveAndReimport();
                    appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
                }
                UnityEditor.PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { appIcon }, IconKind.Any);
            }
            EditorBuildSettings.RemoveConfigObject("com.unity.input.settings.actions");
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

        // ---------- Serialization ----------

        internal static void Wire(Object target, params (string field, Object value)[] assignments)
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

        internal static void WireArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetBool(Object target, string field, bool value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetEnum(Object target, string field, int value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).enumValueIndex = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
