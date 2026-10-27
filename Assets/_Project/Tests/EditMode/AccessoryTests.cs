using NUnit.Framework;
using Scrubble.Core;
using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The nine accessory choices (None plus eight), where each one sits, and the Customize preview's turn.</summary>
    public class AccessoryTests
    {
        private static readonly string[] Ids =
        {
            "party_hat", "propeller_cap", "robot_antenna", "top_hat", "glasses", "n95_mask", "watch", "bow_tie"
        };

        private static AccessoryCatalog Catalog() => AssetDatabase.LoadAssetAtPath<AccessoryCatalog>("Assets/_Project/Config/AccessoryCatalog.asset");

        [Test]
        public void TheCatalogHasEightAccessoriesInAFixedOrder()
        {
            AccessoryCatalog catalog = Catalog();
            Assume.That(catalog, Is.Not.Null, "Run Tools > Scrubble > Build Scenes first.");
            Assert.AreEqual(Ids.Length, catalog.Count, "None plus eight accessories makes nine choices.");
            for (byte i = 1; i <= Ids.Length; i++)
            {
                Assert.IsTrue(catalog.TryGet(i, out AccessoryCatalog.Entry entry));
                Assert.AreEqual(Ids[i - 1], entry.Id, $"Accessory {i}: saved appearances refer to the order, never reorder.");
                Assert.IsNotNull(entry.Prefab, entry.Id);
                Assert.IsNotEmpty(entry.Prefab.GetComponentsInChildren<Renderer>(), $"{entry.Id} has nothing to show.");
                Assert.IsEmpty(entry.Prefab.GetComponentsInChildren<Collider>(), $"{entry.Id} must not have colliders.");
            }
        }

        [Test]
        public void EachAccessorySitsWhereItBelongs()
        {
            AccessoryCatalog catalog = Catalog();
            Assume.That(catalog, Is.Not.Null);
            var expected = new[]
            {
                AccessorySocket.Head, AccessorySocket.Head, AccessorySocket.Head, AccessorySocket.Head,
                AccessorySocket.Face, AccessorySocket.Face, AccessorySocket.LeftWrist, AccessorySocket.Chest
            };
            for (byte i = 1; i <= expected.Length; i++)
            {
                catalog.TryGet(i, out AccessoryCatalog.Entry entry);
                Assert.AreEqual(expected[i - 1], entry.Socket, entry.Id);
            }
        }

        [Test]
        public void TheAvatarHasASocketForEveryPlace_TheWristOneOnTheArm()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/PlayerAvatar.prefab");
            Assume.That(prefab, Is.Not.Null);
            var rig = prefab.GetComponentInChildren<AvatarRig>(true);

            Transform head = rig.SocketFor(AccessorySocket.Head);
            Assert.IsNotNull(head);
            foreach (AccessorySocket place in new[] { AccessorySocket.Face, AccessorySocket.LeftWrist, AccessorySocket.Chest })
                Assert.AreNotSame(head, rig.SocketFor(place), $"{place} falls back to the head: the socket is missing.");

            // The watch must swing with the arm.
            Assert.IsTrue(rig.SocketFor(AccessorySocket.LeftWrist).IsChildOf(rig.LeftArm));
        }

        [Test]
        public void ARigWithoutASocketFallsBackToTheHead()
        {
            var go = new GameObject("Rig");
            try
            {
                var rig = go.AddComponent<AvatarRig>();
                var head = new GameObject("Head").transform;
                head.SetParent(go.transform, false);
                var so = new SerializedObject(rig);
                so.FindProperty("accessorySocket").objectReferenceValue = head;
                so.ApplyModifiedPropertiesWithoutUndo();
                Assert.AreSame(head, rig.SocketFor(AccessorySocket.Face));
                Assert.AreSame(head, rig.SocketFor(AccessorySocket.LeftWrist));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        // ---------- The preview's turn ----------

        [Test]
        public void ThePreviewSpinsByItselfAtFirst()
        {
            var turntable = new PreviewTurntable(25f, 30f);
            Assert.IsTrue(turntable.AutoSpin);
            turntable.Tick(1f);
            Assert.AreEqual(55f, turntable.Yaw, 1e-3f);
        }

        [Test]
        public void TurningItByHandStopsTheSpinAndItStaysPut()
        {
            var turntable = new PreviewTurntable(0f, 30f);
            turntable.Drag(100f);
            Assert.IsFalse(turntable.AutoSpin);

            float yaw = turntable.Yaw;
            turntable.Tick(5f);
            Assert.AreEqual(yaw, turntable.Yaw, 1e-4f, "It does not turn by itself any more.");
        }

        [Test]
        public void TheSpinButtonStartsItAgain()
        {
            var turntable = new PreviewTurntable(0f, 30f);
            turntable.Turn(10f);
            turntable.Spin();
            Assert.IsTrue(turntable.AutoSpin);
            float yaw = turntable.Yaw;
            turntable.Tick(1f);
            Assert.AreEqual(yaw + 30f, turntable.Yaw, 1e-3f);
        }

        [Test]
        public void DraggingAcrossThePreviewIsOneFullTurn()
        {
            var turntable = new PreviewTurntable(90f, 30f);
            turntable.Drag(400f); // The preview is 400 px wide.
            Assert.AreEqual(90f, turntable.Yaw, 1e-3f, "360 degrees brings it back.");
            turntable.Drag(100f);
            Assert.AreEqual(0f, turntable.Yaw, 1e-3f, "To the right turns the front to the right: minus 90 degrees.");
        }

        [Test]
        public void TheYawStaysBetweenZeroAndThreeSixty()
        {
            var turntable = new PreviewTurntable(10f, 30f);
            turntable.Turn(-30f);
            Assert.AreEqual(340f, turntable.Yaw, 1e-3f);
            turntable.Turn(800f);
            Assert.GreaterOrEqual(turntable.Yaw, 0f);
            Assert.Less(turntable.Yaw, 360f);
        }

        [Test]
        public void OpeningThePanelResetsTheViewAndSpins()
        {
            var turntable = new PreviewTurntable(25f, 30f);
            turntable.Turn(100f);
            turntable.Reset(25f);
            Assert.IsTrue(turntable.AutoSpin);
            Assert.AreEqual(25f, turntable.Yaw, 1e-3f);
        }
    }
}
