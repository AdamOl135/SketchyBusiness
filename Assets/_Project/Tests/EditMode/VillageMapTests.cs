using NUnit.Framework;
using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The village map (RPG Poly Pack): a closed fence, a free spawn area, a screen facing the field and solid ground.</summary>
    public sealed class VillageMapTests
    {
        private const string PrefabPath = "Assets/_Project/Maps/Village.prefab";
        private GameObject instance;
        private MapRoot map;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assume.That(prefab, Is.Not.Null, "The RPG Poly Pack is not imported, so there is no village map.");
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            map = instance.GetComponent<MapRoot>();
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            if (instance != null)
                Object.DestroyImmediate(instance);
        }

        [Test]
        public void TheVillageIsInTheMapCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<Scrubble.Game.MapCatalog>("Assets/_Project/Config/MapCatalog.asset");
            bool listed = false;
            for (int i = 0; i < catalog.Count; i++)
                listed |= catalog.Get(i).Prefab != null && catalog.Get(i).Prefab.name == "Village";
            Assert.IsTrue(listed);
        }

        [Test]
        public void TheFenceWallsEncloseTheFieldOnEverySide()
        {
            // From inside, cast towards each side at foot, waist and head height: a wall must stop it before the field's outside.
            foreach (float height in new[] { 0.3f, 1f, 2f })
            {
                for (float t = -0.9f; t <= 0.9f; t += 0.1f)
                {
                    AssertBlocked(new Vector3(t * 18f, height, -22f), Vector3.back);
                    AssertBlocked(new Vector3(t * 18f, height, 22f), Vector3.forward);
                    AssertBlocked(new Vector3(-16f, height, t * 22f), Vector3.left);
                    AssertBlocked(new Vector3(16f, height, t * 22f), Vector3.right);
                }
            }
        }

        private static void AssertBlocked(Vector3 from, Vector3 direction)
        {
            // A prop right at the start (a tree, a stall) blocks the way just as well.
            if (Physics.CheckSphere(from, 0.1f))
                return;
            Assert.IsTrue(Physics.SphereCast(from, 0.3f, direction, out _, 12f), $"Nothing stops a walker going {direction} from {from}.");
        }

        [Test]
        public void NobodySpawnsInsideAProp()
        {
            var random = new System.Random(5);
            for (int i = 0; i < 500; i++)
            {
                Vector3 point = map.SpawnArea.RandomPoint(random);
                Assert.IsFalse(Physics.CheckCapsule(point + Vector3.up * 0.45f, point + Vector3.up * 1.45f, 0.4f), $"Spawn point {point} is inside a prop.");
                Assert.IsTrue(map.Bounds.Contains(point));
            }
        }

        [Test]
        public void TheDrawerStandsOnFreeGroundFacingTheScreen()
        {
            Vector3 stand = map.Podium.transform.position;
            Assert.IsFalse(Physics.CheckCapsule(stand + Vector3.up * 0.55f, stand + Vector3.up * 1.55f, 0.4f));
            Assert.IsTrue(map.Bounds.Contains(stand));

            // The canvas quad's visible side faces -Z: it must look at the podium, across the field.
            Vector3 toPodium = stand - map.Screen.position;
            Assert.Greater(Vector3.Dot(-map.Screen.forward, toPodium.normalized), 0.9f);
        }

        [Test]
        public void EveryPickupSurfaceHasSomethingToLandOn()
        {
            foreach (PickupSpawnSurface surface in map.PickupSurfaces)
            {
                Vector3 start = surface.transform.position + Vector3.up * 0.3f;
                Assert.IsTrue(Physics.Raycast(start, Vector3.down, out RaycastHit hit, 3f), $"{surface.name} drops into the void.");
                Assert.Less(hit.point.y, start.y);
            }
        }

        [Test]
        public void TheFieldIsAboutAsBigAsTheOtherMaps()
        {
            // Theater 40 x 52 m, hangar 42 x 54 m: the fence line encloses the same area.
            Transform walls = instance.transform.Find("Fence/Fence Colliders");
            Assert.AreEqual(52f, walls.Find("North").position.z - walls.Find("South").position.z, 0.01f);
            Assert.AreEqual(40f, walls.Find("East").position.x - walls.Find("West").position.x, 0.01f);
        }

        [Test]
        public void TheVisibleFenceIsTallAndHasNoGapsAroundTheField()
        {
            var bounds = new System.Collections.Generic.List<Bounds>();
            foreach (Renderer renderer in instance.transform.Find("Fence").GetComponentsInChildren<Renderer>())
            {
                bounds.Add(renderer.bounds);
                Assert.GreaterOrEqual(renderer.bounds.max.y, 3.8f, $"{renderer.name} is not a high fence piece.");
                Assert.LessOrEqual(renderer.bounds.min.y, 0.1f, $"{renderer.name} floats above the ground.");
            }

            // Walk the fence line: a piece must cover every half metre of it, so no corner or seam lets the outside show.
            for (float t = -19.8f; t <= 19.8f; t += 0.5f)
            {
                AssertCovered(bounds, new Vector3(t, 2f, -26f));
                AssertCovered(bounds, new Vector3(t, 2f, 26f));
            }
            for (float t = -25.8f; t <= 25.8f; t += 0.5f)
            {
                AssertCovered(bounds, new Vector3(-20f, 2f, t));
                AssertCovered(bounds, new Vector3(20f, 2f, t));
            }
        }

        private static void AssertCovered(System.Collections.Generic.List<Bounds> bounds, Vector3 point)
        {
            foreach (Bounds b in bounds)
            {
                b.Expand(0.1f);
                if (b.Contains(point))
                    return;
            }
            Assert.Fail($"The fence has a gap at {point}.");
        }
    }
}
