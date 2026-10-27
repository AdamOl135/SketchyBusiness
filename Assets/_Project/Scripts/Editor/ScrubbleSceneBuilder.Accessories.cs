using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.World;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The accessories that do not sit on the head: glasses and a mask (face socket), a watch (left wrist socket, a child of the arm so it
    /// swings with it) and a bow tie (chest socket). Positions are relative to the sockets the avatar builder puts on the placeholder egg
    /// (<see cref="FaceSocketPosition"/> and friends); a real model only needs sockets in the same places.
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        // Sockets on the placeholder avatar, in the body's space. The egg is 1.2 tall; its front surface is about z = 0.34 at the eyes (y 0.9)
        // and 0.42 at the chest (y 0.6).
        internal static readonly Vector3 FaceSocketPosition = new(0f, 0.9f, 0.34f);
        internal static readonly Vector3 ChestSocketPosition = new(0f, 0.6f, 0.42f);
        // In the left arm's space: on the lower part of the arm, tilted with it (the arm part is turned -12 degrees).
        internal static readonly Vector3 WristSocketPosition = new(-0.0525f, -0.189f, 0f);
        internal const float WristSocketTilt = -12f;

        private static List<AccessoryCatalog.Entry> BuildPlaceAccessories()
        {
            return new List<AccessoryCatalog.Entry>
            {
                SaveAccessory("glasses", "Glasses", BuildGlasses, AccessorySocket.Face),
                SaveAccessory("n95_mask", "Surgical mask", BuildMask, AccessorySocket.Face),
                SaveAccessory("watch", "Watch", BuildWatch, AccessorySocket.LeftWrist),
                SaveAccessory("bow_tie", "Bow tie", BuildBowTie, AccessorySocket.Chest)
            };
        }

        private static Transform MeshPiece(Transform parent, string name, MeshBuilder builder, Material material, string meshName)
        {
            Mesh mesh = SaveMesh(builder.ToMesh(meshName), $"{ArtFolder}/{meshName}.asset");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go.transform;
        }

        // ---------- Glasses ----------

        private static void BuildGlasses(Transform root)
        {
            Material frameMaterial = ToonMaterial("Toon_GlassesFrame", new Color(0.1f, 0.1f, 0.13f), outline: 0.006f);
            Color32 colour = Color.white;

            // Open round frames in front of the turret eyes (no lenses, so the wandering eyes stay visible), a bridge and temples running
            // back along the sides of the head.
            var frame = new MeshBuilder();
            const float z = 0.115f;
            foreach (float side in new[] { -1f, 1f })
            {
                frame.Torus(new Vector3(side * 0.158f, 0f, z), 0.1f, 0.013f, colour, 24, 7, Quaternion.Euler(90f, 0f, 0f));
                Segment(frame, new Vector3(side * 0.258f, 0.02f, z), new Vector3(side * 0.33f, 0.02f, -0.2f), 0.011f, colour);
                frame.Sphere(new Vector3(side * 0.33f, 0.02f, -0.2f), Vector3.one * 0.016f, colour, 5, 8);
            }
            Segment(frame, new Vector3(-0.06f, 0.02f, z), new Vector3(0.06f, 0.02f, z), 0.011f, colour);
            MeshPiece(root, "Frame", frame, frameMaterial, "Accessory_Glasses");
        }

        // ---------- N95-style mask ----------

        private static void BuildMask(Transform root)
        {
            Material white = ToonMaterial("Toon_MaskWhite", new Color(0.95f, 0.96f, 0.98f), outline: 0.008f);
            Material pleat = ToonMaterial("Toon_MaskPleat", new Color(0.8f, 0.84f, 0.9f), outline: 0.004f);
            Material strap = ToonMaterial("Toon_MaskStrap", new Color(0.88f, 0.89f, 0.92f), outline: 0.004f);
            Material wire = ToonMaterial("Toon_MaskWire", new Color(0.8f, 0.82f, 0.86f), outline: 0.004f);

            // The cup over where a mouth would be, a pleat line across it and the metal nose clip along its top edge.
            Piece(PrimitiveType.Sphere, root, new Vector3(0f, -0.19f, 0.04f), Vector3.zero, new Vector3(0.42f, 0.25f, 0.26f), white);
            Piece(PrimitiveType.Sphere, root, new Vector3(0f, -0.19f, 0.05f), Vector3.zero, new Vector3(0.4f, 0.016f, 0.29f), pleat);
            Piece(PrimitiveType.Sphere, root, new Vector3(0f, -0.085f, 0.115f), new Vector3(-35f, 0f, 0f), new Vector3(0.13f, 0.016f, 0.075f), wire);

            // Two elastic straps (upper and lower) from the cup's sides round the head to the back, just outside the egg.
            var straps = new MeshBuilder();
            Color32 colour = Color.white;
            AddStrap(straps, colour, y: -0.12f, radius: 0.398f);
            AddStrap(straps, colour, y: -0.28f, radius: 0.43f);
            MeshPiece(root, "Straps", straps, strap, "Accessory_MaskStraps");
        }

        // A strap round the head at the height y (relative to the face socket), from the front corner of the cup to the back.
        private static void AddStrap(MeshBuilder builder, Color32 colour, float y, float radius)
        {
            const float frontAngle = 32f;
            const int steps = 14;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 previous = default;
                for (int i = 0; i <= steps; i++)
                {
                    // Angle from the front (+Z) towards the back, on this side.
                    float angle = Mathf.Lerp(frontAngle, 180f, i / (float)steps) * Mathf.Deg2Rad;
                    // Relative to the face socket: the head's centre line is 0.34 behind it.
                    var point = new Vector3(side * Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius - FaceSocketPosition.z);
                    if (i > 0)
                        Segment(builder, previous, point, 0.011f, colour);
                    previous = point;
                }
            }
        }

        // ---------- Watch ----------

        private static void BuildWatch(Transform root)
        {
            Material band = ToonMaterial("Toon_WatchBand", new Color(0.14f, 0.16f, 0.24f), outline: 0.006f);
            Material steel = ToonMaterial("Toon_WatchSteel", new Color(0.78f, 0.8f, 0.84f), outline: 0.006f, specular: 0.4f);
            Material face = ToonMaterial("Toon_WatchFace", new Color(0.05f, 0.07f, 0.12f));
            Material hands = ToonMaterial("Toon_WatchHands", new Color(0.95f, 0.9f, 0.7f));

            // A strap round the arm (its axis is the arm's, local Y) and a round case on the outer side, face turned away from the body.
            var strap = new MeshBuilder();
            strap.Torus(Vector3.zero, 0.053f, 0.017f, Color.white, 20, 7);
            MeshPiece(root, "Strap", strap, band, "Accessory_WatchStrap");
            Piece(PrimitiveType.Cylinder, root, new Vector3(-0.062f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.1f, 0.016f, 0.1f), steel);
            Piece(PrimitiveType.Cylinder, root, new Vector3(-0.0795f, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.078f, 0.004f, 0.078f), face);
            // Hands (an hour and a minute hand) and the crown.
            Piece(PrimitiveType.Cube, root, new Vector3(-0.0825f, 0.012f, 0f), Vector3.zero, new Vector3(0.003f, 0.03f, 0.006f), hands);
            Piece(PrimitiveType.Cube, root, new Vector3(-0.0825f, 0f, 0.011f), Vector3.zero, new Vector3(0.003f, 0.006f, 0.024f), hands);
            Piece(PrimitiveType.Cylinder, root, new Vector3(-0.062f, 0.054f, 0f), Vector3.zero, new Vector3(0.016f, 0.01f, 0.016f), steel);
        }

        // ---------- Bow tie ----------

        private static void BuildBowTie(Transform root)
        {
            Material red = ToonMaterial("Toon_BowTie", new Color(0.86f, 0.14f, 0.2f), outline: 0.01f);
            Material gold = ToonMaterial("Toon_BowTieKnot", new Color(0.97f, 0.76f, 0.2f), outline: 0.008f, specular: 0.3f);
            Mesh wingCone = ConeMesh.Create(0.075f, 0.13f, 20);
            wingCone.name = "BowTieWing";
            Mesh wing = SaveMesh(wingCone, ArtFolder + "/BowTieWing.asset");

            // Two flattened cones with their tips meeting at the knot.
            foreach (float side in new[] { -1f, 1f })
            {
                Transform piece = Piece(PrimitiveType.Cube, root, new Vector3(side * 0.14f, 0f, 0f), new Vector3(0f, 0f, side * 90f), new Vector3(1f, 1f, 0.55f), red);
                piece.GetComponent<MeshFilter>().sharedMesh = wing;
            }
            Piece(PrimitiveType.Sphere, root, new Vector3(0f, 0f, 0.012f), Vector3.zero, new Vector3(0.06f, 0.07f, 0.05f), gold);
        }

        // A thin round bar between two points (cylinders along a path make the straps and temples).
        private static void Segment(MeshBuilder builder, Vector3 from, Vector3 to, float radius, Color32 colour)
        {
            Vector3 along = to - from;
            float length = along.magnitude;
            if (length < 1e-4f)
                return;
            builder.Cylinder((from + to) * 0.5f, radius, length, 6, colour, Quaternion.FromToRotation(Vector3.up, along / length));
        }
    }
}
