using NUnit.Framework;
using Scrubble.Game;
using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The winners' podium: it only stands from the game-over ceremony on, and every map's blocks are big and carry the standing spots.</summary>
    public class WinnersPodiumTests
    {
        private static readonly string[] Maps = { "Theater", "Hangar", "Ship", "Village" };

        private static MapRoot Load(string map) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Maps/{map}.prefab").GetComponent<MapRoot>();

        [Test]
        public void ThePodiumStandsOnlyAtGameOverOfAnActiveMatch()
        {
            foreach (MatchPhase phase in System.Enum.GetValues(typeof(MatchPhase)))
            {
                Assert.AreEqual(phase == MatchPhase.GameOver, StageCeremony.ShowsPodium(true, phase), phase.ToString());
                Assert.IsFalse(StageCeremony.ShowsPodium(false, phase), "No match, no podium: " + phase);
            }
        }

        [TestCaseSource(nameof(Maps))]
        public void EveryMapShipsItsPodiumSwitchedOffWithThreeBigBlocks(string map)
        {
            MapRoot root = Load(map);
            Assert.IsNotNull(root.WinnersPodium, map + " has no podium group.");
            Assert.IsFalse(root.WinnersPodium.activeSelf, "Hidden until the ceremony.");

            BoxCollider[] blocks = root.WinnersPodium.GetComponentsInChildren<BoxCollider>(true);
            Assert.AreEqual(3, blocks.Length);
            Assert.AreEqual(3, root.WinnersPodium.GetComponentsInChildren<MeshFilter>(true).Length);
            foreach (BoxCollider block in blocks)
            {
                Assert.GreaterOrEqual(block.size.x, 2.9f, "Wider than the old 2 m blocks.");
                Assert.GreaterOrEqual(block.size.y, 0.6f, "Taller than the old 0.12-0.34 m blocks.");
            }
        }

        [TestCaseSource(nameof(Maps))]
        public void TheStandingSpotsSitOnTopOfTheirBlocksFirstPlaceHighest(string map)
        {
            MapRoot root = Load(map);
            Assert.AreEqual(3, root.StagePlaces.Length);

            float previousTop = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                TeleportZone spot = root.StagePlaces[i];
                BoxCollider block = FindBlockUnder(root, spot.Position);
                Assert.IsNotNull(block, $"{map} place {i + 1} stands on nothing.");

                float top = block.transform.position.y + block.size.y * 0.5f;
                Assert.AreEqual(top, spot.Position.y, 0.1f, $"{map} place {i + 1} should stand on its block's top.");
                Assert.Less(top, previousTop, "Each place is lower than the one before.");
                previousTop = top;
            }
        }

        [Test]
        public void OnTheShipThePodiumIsAtTheBowInFrontOfTheDrawingPodium()
        {
            MapRoot ship = Load("Ship");
            // The bow points to -Z (the foremast is at z = -50).
            foreach (TeleportZone spot in ship.StagePlaces)
                Assert.Less(spot.Position.z, ship.Podium.transform.position.z - 10f);
        }

        private static BoxCollider FindBlockUnder(MapRoot root, Vector3 point)
        {
            foreach (BoxCollider block in root.WinnersPodium.GetComponentsInChildren<BoxCollider>(true))
            {
                Vector3 offset = point - block.transform.position;
                if (Mathf.Abs(offset.x) <= block.size.x * 0.5f && Mathf.Abs(offset.z) <= block.size.z * 0.5f)
                    return block;
            }
            return null;
        }
    }
}
