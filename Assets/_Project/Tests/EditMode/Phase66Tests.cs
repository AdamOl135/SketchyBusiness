using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.World;
using UnityEditor;
using UnityEngine;
using PlayerSettings = Scrubble.Core.PlayerSettings;

namespace Scrubble.Tests
{
    /// <summary>The FPS counter setting and the structure every map in the catalog must have.</summary>
    public sealed class FpsSettingTests
    {
        [Test]
        public void TheCounterIsOnByDefault()
        {
            Assert.IsTrue(new PlayerSettings().ShowFps);
        }

        [Test]
        public void ASettingsFileFromBeforeTheCounterKeepsItOn()
        {
            // Older files have no ShowFps field; the field initialiser must win.
            var settings = JsonUtility.FromJson<PlayerSettings>("{\"MasterVolume\":0.5,\"InvertY\":true}");
            Assert.IsTrue(settings.ShowFps);
            Assert.AreEqual(0.5f, settings.MasterVolume);
        }

        [Test]
        public void TurningItOffSurvivesSavingAndCloning()
        {
            var settings = new PlayerSettings { ShowFps = false };
            var restored = JsonUtility.FromJson<PlayerSettings>(JsonUtility.ToJson(settings));
            Assert.IsFalse(restored.ShowFps);
            Assert.IsFalse(settings.Clone().ShowFps);
        }
    }

    public sealed class UnlimitedFpsSettingTests
    {
        [Test]
        public void UnlimitedIsOffByDefault_AndAnOldFileKeepsItOff()
        {
            Assert.IsFalse(new PlayerSettings().UnlimitedFps);
            Assert.IsFalse(JsonUtility.FromJson<PlayerSettings>("{\"FrameRateLimit\":120}").UnlimitedFps);
        }

        [Test]
        public void UnlimitedSurvivesSavingAndCloning_AndLeavesTheLimitAlone()
        {
            var settings = new PlayerSettings { UnlimitedFps = true, FrameRateLimit = 144 };
            var restored = JsonUtility.FromJson<PlayerSettings>(JsonUtility.ToJson(settings));
            Assert.IsTrue(restored.UnlimitedFps);
            Assert.AreEqual(144, restored.FrameRateLimit);
            Assert.IsTrue(settings.Clone().UnlimitedFps);
        }
    }

    public sealed class MapCatalogContentTests
    {
        private const string CatalogPath = "Assets/_Project/Config/MapCatalog.asset";

        [Test]
        public void EveryMapInTheCatalogHasItsPlacesWired()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogPath);
            Assume.That(catalog, Is.Not.Null, "Run Tools > Scrubble > Build Scenes first.");
            Assert.GreaterOrEqual(catalog.Count, 1);

            for (int i = 0; i < catalog.Count; i++)
            {
                MapDefinition definition = catalog.Get(i);
                Assert.IsNotNull(definition, $"Map {i} is missing.");
                Assert.IsNotNull(definition.Prefab, $"{definition.DisplayName} has no prefab.");

                var map = definition.Prefab.GetComponent<MapRoot>();
                Assert.IsNotNull(map, $"{definition.DisplayName}: the prefab root needs a MapRoot.");
                Assert.IsNotNull(map.Screen, $"{definition.DisplayName}: screen");
                Assert.IsNotNull(map.ScreenDisplay, $"{definition.DisplayName}: screen display");
                Assert.IsNotNull(map.Podium, $"{definition.DisplayName}: podium");
                Assert.IsNotNull(map.SpawnArea, $"{definition.DisplayName}: spawn area");
                Assert.IsNotNull(map.Bounds, $"{definition.DisplayName}: bounds");
                Assert.IsNotNull(map.OverviewPose, $"{definition.DisplayName}: overview pose");
                Assert.IsNotNull(map.CeremonyPose, $"{definition.DisplayName}: ceremony pose");
                Assert.AreEqual(3, map.StagePlaces.Length, $"{definition.DisplayName}: 1st, 2nd and 3rd place spots");
                Assert.IsNotEmpty(map.PickupSurfaces, $"{definition.DisplayName}: pickups need somewhere to appear");
            }
        }

        [Test]
        public void EveryScreenIsFourByThree()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogPath);
            Assume.That(catalog, Is.Not.Null);

            for (int i = 0; i < catalog.Count; i++)
            {
                Vector3 scale = catalog.Get(i).Prefab.GetComponent<MapRoot>().Screen.localScale;
                Assert.AreEqual(4f / 3f, scale.x / scale.y, 0.001f, $"{catalog.Get(i).DisplayName}: the canvas is 4:3.");
            }
        }
    }
}
