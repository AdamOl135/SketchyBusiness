using System.Reflection;
using Scrubble.World;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.EditorTools
{
    /// <summary>Placeholder avatar (egg body, ears, arms, feet, eyes), its materials and network registration.</summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string ArtFolder = Root + "/Art/Placeholder";
        private const string EggMeshPath = ArtFolder + "/EggBody.asset";
        private const string AvatarPrefabPath = PrefabFolder + "/PlayerAvatar.prefab";
        private const string NetworkPrefabsPath = ConfigFolder + "/NetworkPrefabs.asset";
        private const string AvatarConfigPath = ConfigFolder + "/AvatarConfig.asset";
        private const string CameraRigConfigPath = ConfigFolder + "/CameraRigConfig.asset";

        private const string EnvironmentLayerName = "Environment";
        private const string AvatarLayerName = "Avatar";

        private static readonly Color FeetColor = new(0.22f, 0.2f, 0.24f);

        /// <summary>Adds a named layer if missing and returns its index.</summary>
        private static int EnsureLayer(string layerName)
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                    return i;
            }

            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(slot.stringValue))
                    continue;
                slot.stringValue = layerName;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }

            Debug.LogError($"[Scrubble] No free layer slot for '{layerName}'.");
            return 0;
        }

        /// <summary>Creates (or updates) a Scrubble/ToonPlaceholder material with the given color.</summary>
        private static Material ToonMaterial(string name, Color color, bool useVertexColor = false)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/ToonPlaceholder"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_UseVertexColor", useVertexColor ? 1f : 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material ScreenMaterial()
        {
            const string path = MaterialFolder + "/CanvasScreen.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/CanvasScreen"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static Mesh SaveEggMesh()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Art"))
                AssetDatabase.CreateFolder(Root, "Art");
            if (!AssetDatabase.IsValidFolder(ArtFolder))
                AssetDatabase.CreateFolder(Root + "/Art", "Placeholder");

            Mesh mesh = EggMesh.Create(EggMesh.Settings.Default);
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(EggMeshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, EggMeshPath);
                return mesh;
            }

            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static void BuildAvatarPrefab()
        {
            int avatarLayer = EnsureLayer(AvatarLayerName);
            var avatarConfig = AssetDatabase.LoadAssetAtPath<AvatarConfig>(AvatarConfigPath);
            EggMesh.Settings egg = EggMesh.Settings.Default;

            Material bodyMaterial = ToonMaterial("Toon_AvatarBody", Color.white, useVertexColor: true);
            Material partMaterial = ToonMaterial("Toon_AvatarPart", Color.white);
            Material eyeMaterial = ToonMaterial("Toon_Eye", new Color(0.96f, 0.96f, 0.94f));
            Material pupilMaterial = ToonMaterial("Toon_Pupil", new Color(0.05f, 0.05f, 0.07f));
            Material feetMaterial = ToonMaterial("Toon_Feet", FeetColor);
            Mesh eggMesh = SaveEggMesh();

            var root = new GameObject("PlayerAvatar");
            root.AddComponent<NetworkObject>();
            var networkTransform = root.AddComponent<NetworkTransform>();
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            networkTransform.SyncRotAngleX = false;
            networkTransform.SyncRotAngleZ = false;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;

            var controller = root.AddComponent<CharacterController>();
            controller.height = egg.Height;
            controller.radius = egg.Radius;
            controller.center = new Vector3(0f, egg.Height * 0.5f, 0f);
            controller.stepOffset = 0.3f;
            controller.skinWidth = 0.04f;
            controller.enabled = false; // Enabled by AvatarMotor once Netcode has placed the avatar.

            var remoteCollider = root.AddComponent<CapsuleCollider>();
            remoteCollider.height = egg.Height;
            remoteCollider.radius = egg.Radius;
            remoteCollider.center = controller.center;
            remoteCollider.enabled = false;

            // Visuals: the body wobbles and squashes as a whole; feet stay planted under it.
            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);

            var eggObject = new GameObject("Egg");
            eggObject.transform.SetParent(body, false);
            eggObject.AddComponent<MeshFilter>().sharedMesh = eggMesh;
            var eggRenderer = eggObject.AddComponent<MeshRenderer>();
            eggRenderer.sharedMaterial = bodyMaterial;

            Renderer earLeft = Part("Ear L", body, new Vector3(-0.2f, 1.13f, 0f), new Vector3(0f, 0f, 20f), new Vector3(0.2f, 0.2f, 0.08f), partMaterial);
            Renderer earRight = Part("Ear R", body, new Vector3(0.2f, 1.13f, 0f), new Vector3(0f, 0f, -20f), new Vector3(0.2f, 0.2f, 0.08f), partMaterial);

            const float eyeHeight = 0.87f;
            const float eyeDepth = 0.33f;
            Part("Eye L", body, new Vector3(-0.11f, eyeHeight, eyeDepth), Vector3.zero, new Vector3(0.13f, 0.13f, 0.06f), eyeMaterial);
            Part("Eye R", body, new Vector3(0.11f, eyeHeight, eyeDepth), Vector3.zero, new Vector3(0.13f, 0.13f, 0.06f), eyeMaterial);
            Part("Pupil L", body, new Vector3(-0.11f, eyeHeight, eyeDepth + 0.03f), Vector3.zero, new Vector3(0.055f, 0.055f, 0.03f), pupilMaterial);
            Part("Pupil R", body, new Vector3(0.11f, eyeHeight, eyeDepth + 0.03f), Vector3.zero, new Vector3(0.055f, 0.055f, 0.03f), pupilMaterial);

            Transform armLeft = Pivot("Arm L", body, new Vector3(-0.41f, 0.6f, 0f));
            Renderer handLeft = Part("Hand", armLeft, new Vector3(-0.04f, -0.13f, 0f), new Vector3(0f, 0f, -12f), new Vector3(0.1f, 0.22f, 0.1f), partMaterial);
            Transform armRight = Pivot("Arm R", body, new Vector3(0.41f, 0.6f, 0f));
            Renderer handRight = Part("Hand", armRight, new Vector3(0.04f, -0.13f, 0f), new Vector3(0f, 0f, 12f), new Vector3(0.1f, 0.22f, 0.1f), partMaterial);

            Transform footLeft = Pivot("Foot L", root.transform, new Vector3(-0.15f, 0.04f, 0.06f));
            Part("Shoe", footLeft, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.08f, 0.24f), feetMaterial);
            Transform footRight = Pivot("Foot R", root.transform, new Vector3(0.15f, 0.04f, 0.06f));
            Part("Shoe", footRight, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.08f, 0.24f), feetMaterial);

            // Name tag.
            var tagObject = new GameObject("Name Tag");
            tagObject.transform.SetParent(root.transform, false);
            tagObject.transform.localPosition = new Vector3(0f, egg.Height + 0.4f, 0f);
            var label = tagObject.AddComponent<TextMeshPro>();
            label.text = "Player";
            label.fontSize = 3f;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(4f, 1f);

            // Behaviours.
            var rig = root.AddComponent<AvatarRig>();
            var avatar = root.AddComponent<PlayerAvatar>();
            var motor = root.AddComponent<AvatarMotor>();
            var appearance = root.AddComponent<AvatarAppearance>();
            var animator = root.AddComponent<AvatarAnimator>();
            var nameTag = tagObject.AddComponent<NameTag>();

            Wire(rig, ("body", body), ("leftArm", armLeft), ("rightArm", armRight), ("leftFoot", footLeft), ("rightFoot", footRight));
            WireArray(rig, "tintedRenderers", new Object[] { eggRenderer, earLeft, earRight, handLeft, handRight });
            Wire(avatar, ("motor", motor), ("animator", animator));
            Wire(motor,
                ("config", avatarConfig), ("controller", controller), ("remoteCollider", remoteCollider),
                ("networkTransform", networkTransform),
                ("moveAction", ActionReference("Player", "Move")), ("jumpAction", ActionReference("Player", "Jump")));
            Wire(appearance, ("avatar", avatar), ("rig", rig));
            Wire(animator, ("config", avatarConfig), ("rig", rig));
            Wire(nameTag, ("avatar", avatar), ("label", label));

            SetLayerRecursively(root, avatarLayer);
            PrefabUtility.SaveAsPrefabAsset(root, AvatarPrefabPath);
            Object.DestroyImmediate(root);

            // Give the prefab its network id and register it so Netcode can spawn it.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPrefabPath);
            ValidateNetworkObject(prefab.GetComponent<NetworkObject>());
            var list = LoadOrCreate<NetworkPrefabsList>(NetworkPrefabsPath);
            if (!list.Contains(prefab))
                list.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(list);
        }

        private static Transform Pivot(string name, Transform parent, Vector3 localPosition)
        {
            Transform pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        /// <summary>A sphere primitive without a collider, used for every placeholder part.</summary>
        private static Renderer Part(string name, Transform parent, Vector3 localPosition, Vector3 localEuler, Vector3 scale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localEulerAngles = localEuler;
            part.transform.localScale = scale;
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static void SetLayerRecursively(GameObject target, int layer)
        {
            target.layer = layer;
            foreach (Transform child in target.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        private static void ValidateNetworkObject(NetworkObject networkObject)
        {
            MethodInfo onValidate = typeof(NetworkObject).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            onValidate?.Invoke(networkObject, null);
            EditorUtility.SetDirty(networkObject);
        }

        private static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetVector2(Object target, string field, Vector2 value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).vector2Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayerMask(Object target, string field, int mask)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).intValue = mask;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static InputActionReference PlayerAction(string actionName) => ActionReference("Player", actionName);
    }
}
