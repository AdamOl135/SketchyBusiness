using System.Collections.Generic;
using System.Reflection;
using Scrubble.Core;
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

        internal const string EnvironmentLayerName = "Environment";
        private const string AvatarLayerName = "Avatar";

        private static readonly Color FeetColor = new(0.22f, 0.2f, 0.24f);

        /// <summary>Adds a named layer if missing and returns its index.</summary>
        internal static int EnsureLayer(string layerName)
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

        /// <summary>Creates (or updates) a Scrubble/Toon material with the given colour and options (anything not given is reset to its default).</summary>
        internal static Material ToonMaterial(string name, Color color, bool useVertexColor = false, Texture2D map = null, Vector2? tiling = null,
            float outline = 0f, bool doubleSided = false, float specular = 0f, Color? emission = null, float rim = 0.15f, float ambient = 0.45f)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Scrubble/Toon"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_UseVertexColor", useVertexColor ? 1f : 0f);
            material.SetTexture("_BaseMap", map);
            material.SetTextureScale("_BaseMap", tiling ?? Vector2.one);
            material.SetFloat("_OutlineWidth", outline);
            material.SetFloat("_Cull", doubleSided ? 0f : 2f);
            material.SetFloat("_SpecStrength", specular);
            material.SetColor("_EmissionColor", emission ?? Color.black);
            material.SetFloat("_RimStrength", rim);
            material.SetFloat("_AmbientStrength", ambient);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material ScreenMaterial()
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

            return SaveMesh(EggMesh.Create(EggMesh.Settings.Default), EggMeshPath);
        }

        /// <summary>Saves a generated mesh as an asset, updating the existing one in place so references survive.</summary>
        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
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

            AccessoryCatalog accessories = BuildAccessories();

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

            AvatarRig rig = BuildAvatarVisuals(root, avatarConfig);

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
            var avatar = root.AddComponent<PlayerAvatar>();
            var motor = root.AddComponent<AvatarMotor>();
            var appearance = root.AddComponent<AvatarAppearance>();
            var animator = root.GetComponent<AvatarAnimator>();
            var nameTag = tagObject.AddComponent<NameTag>();

            Wire(avatar, ("motor", motor), ("animator", animator));
            Wire(motor,
                ("config", avatarConfig), ("controller", controller), ("remoteCollider", remoteCollider),
                ("networkTransform", networkTransform),
                ("moveAction", ActionReference("Player", "Move")), ("jumpAction", ActionReference("Player", "Jump")),
                ("sprintAction", ActionReference("Player", "Sprint")));
            Wire(appearance, ("avatar", avatar), ("rig", rig), ("catalog", accessories));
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

        /// <summary>
        /// The placeholder mecha-chameleon on <paramref name="root"/>: egg body with panel seams, round ears, turret
        /// eyes, a fin crest, little arms and clawed feet, plus an accessory socket. Adds and wires the
        /// rig, procedural animator and wandering eyes. Shared by the networked avatar and the Customize preview.
        /// </summary>
        private static AvatarRig BuildAvatarVisuals(GameObject root, AvatarConfig config)
        {
            Material bodyMaterial = ToonMaterial("Toon_AvatarBody", Color.white, useVertexColor: true, outline: 0.018f);
            Material partMaterial = ToonMaterial("Toon_AvatarPart", Color.white, outline: 0.018f);
            Material eyeMaterial = ToonMaterial("Toon_Eye", new Color(0.96f, 0.96f, 0.94f));
            Material pupilMaterial = ToonMaterial("Toon_Pupil", new Color(0.05f, 0.05f, 0.07f));
            Material feetMaterial = ToonMaterial("Toon_Feet", FeetColor, outline: 0.018f);
            Material clawMaterial = ToonMaterial("Toon_Claw", new Color(0.9f, 0.88f, 0.8f), outline: 0.018f);
            Mesh eggMesh = SaveEggMesh();
            var tinted = new List<Object>();
            var accents = new List<Object>();

            // The body wobbles and squashes as a whole; feet stay planted under it.
            Transform body = Pivot("Body", root.transform, Vector3.zero);
            var eggObject = new GameObject("Egg");
            eggObject.transform.SetParent(body, false);
            eggObject.AddComponent<MeshFilter>().sharedMesh = eggMesh;
            var eggRenderer = eggObject.AddComponent<MeshRenderer>();
            eggRenderer.sharedMaterial = bodyMaterial;
            tinted.Add(eggRenderer);

            tinted.Add(Part("Ear L", body, new Vector3(-0.2f, 1.13f, 0f), new Vector3(0f, 0f, 20f), new Vector3(0.2f, 0.2f, 0.08f), partMaterial));
            tinted.Add(Part("Ear R", body, new Vector3(0.2f, 1.13f, 0f), new Vector3(0f, 0f, -20f), new Vector3(0.2f, 0.2f, 0.08f), partMaterial));

            // Turret eyes: an accent socket around each eyeball, turning as one on its own pivot.
            Transform eyeLeft = TurretEye("Eye L", body, -1f, partMaterial, eyeMaterial, pupilMaterial, accents);
            Transform eyeRight = TurretEye("Eye R", body, 1f, partMaterial, eyeMaterial, pupilMaterial, accents);

            // Fin crest down the back of the head.
            accents.Add(Part("Crest 1", body, new Vector3(0f, 1.13f, -0.17f), new Vector3(-20f, 0f, 0f), new Vector3(0.05f, 0.17f, 0.15f), partMaterial));
            accents.Add(Part("Crest 2", body, new Vector3(0f, 1.03f, -0.29f), new Vector3(-40f, 0f, 0f), new Vector3(0.05f, 0.14f, 0.13f), partMaterial));
            accents.Add(Part("Crest 3", body, new Vector3(0f, 0.9f, -0.37f), new Vector3(-60f, 0f, 0f), new Vector3(0.045f, 0.11f, 0.11f), partMaterial));

            Transform armLeft = Pivot("Arm L", body, new Vector3(-0.41f, 0.6f, 0f));
            tinted.Add(Part("Hand", armLeft, new Vector3(-0.04f, -0.13f, 0f), new Vector3(0f, 0f, -12f), new Vector3(0.1f, 0.22f, 0.1f), partMaterial));
            Transform armRight = Pivot("Arm R", body, new Vector3(0.41f, 0.6f, 0f));
            tinted.Add(Part("Hand", armRight, new Vector3(0.04f, -0.13f, 0f), new Vector3(0f, 0f, 12f), new Vector3(0.1f, 0.22f, 0.1f), partMaterial));

            Transform footLeft = Foot("Foot L", root.transform, -1f, feetMaterial, clawMaterial);
            Transform footRight = Foot("Foot R", root.transform, 1f, feetMaterial, clawMaterial);
            Transform socket = Pivot("Accessory Socket", body, new Vector3(0f, 1.17f, 0.03f));
            // Sockets for the accessories that are not hats: the face (glasses, a mask), the left wrist (a watch; a child of the arm so it
            // swings with it) and the chest (a bow tie).
            Transform faceSocket = Pivot("Face Socket", body, FaceSocketPosition);
            Transform chestSocket = Pivot("Chest Socket", body, ChestSocketPosition);
            Transform wristSocket = Pivot("Wrist Socket", armLeft, WristSocketPosition);
            wristSocket.localRotation = Quaternion.Euler(0f, 0f, WristSocketTilt);

            var rig = root.AddComponent<AvatarRig>();
            var animator = root.AddComponent<AvatarAnimator>();
            var eyes = root.AddComponent<ChameleonEyes>();
            Wire(rig, ("body", body), ("leftArm", armLeft), ("rightArm", armRight), ("leftFoot", footLeft), ("rightFoot", footRight),
                ("accessorySocket", socket), ("faceSocket", faceSocket), ("leftWristSocket", wristSocket), ("chestSocket", chestSocket));
            WireArray(rig, "tintedRenderers", tinted.ToArray());
            WireArray(rig, "accentRenderers", accents.ToArray());
            Wire(animator, ("config", config), ("rig", rig));
            Wire(eyes, ("leftEye", eyeLeft), ("rightEye", eyeRight));
            return rig;
        }

        private static Transform TurretEye(string name, Transform body, float side, Material socketMaterial, Material eyeMaterial,
            Material pupilMaterial, List<Object> accents)
        {
            Transform pivot = Pivot(name, body, new Vector3(side * 0.15f, 0.9f, 0.28f));
            pivot.localRotation = Quaternion.Euler(0f, side * 18f, 0f);
            accents.Add(Part("Socket", pivot, Vector3.zero, Vector3.zero, new Vector3(0.2f, 0.2f, 0.18f), socketMaterial));
            Part("Eyeball", pivot, new Vector3(0f, 0f, 0.06f), Vector3.zero, Vector3.one * 0.15f, eyeMaterial);
            Part("Pupil", pivot, new Vector3(0f, 0f, 0.13f), Vector3.zero, new Vector3(0.06f, 0.06f, 0.03f), pupilMaterial);
            return pivot;
        }

        private static Transform Foot(string name, Transform root, float side, Material shoeMaterial, Material clawMaterial)
        {
            Transform foot = Pivot(name, root, new Vector3(side * 0.15f, 0.04f, 0.06f));
            Part("Shoe", foot, Vector3.zero, Vector3.zero, new Vector3(0.17f, 0.08f, 0.24f), shoeMaterial);
            for (int i = -1; i <= 1; i++)
                Part("Claw", foot, new Vector3(i * 0.05f, -0.01f, i == 0 ? 0.135f : 0.125f), Vector3.zero, new Vector3(0.045f, 0.035f, 0.06f), clawMaterial);
            return foot;
        }

        internal static Transform Pivot(string name, Transform parent, Vector3 localPosition)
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

        internal static void SetLayerRecursively(GameObject target, int layer)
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

        internal static void SetFloat(Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetVector3(Object target, string field, Vector3 value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).vector3Value = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetVector2(Object target, string field, Vector2 value)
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
