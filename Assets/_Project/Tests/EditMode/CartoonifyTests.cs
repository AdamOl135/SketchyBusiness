using NUnit.Framework;
using Scrubble.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The Tools > Cartoonify Map helpers: the colour lift, the texture average and the material restyle.</summary>
    public class CartoonifyTests
    {
        private const string TempFolder = "Assets/_Project/Tests/TempStylized";

        private Shader lit;
        private readonly System.Collections.Generic.List<Object> created = new();

        [SetUp]
        public void SetUp() => lit = Shader.Find("Universal Render Pipeline/Lit");

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in created)
                Object.DestroyImmediate(item);
            created.Clear();
            if (AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.DeleteAsset(TempFolder);
        }

        private Material NewMaterial(Color color)
        {
            var material = new Material(lit) { name = "Grit" };
            material.SetColor("_BaseColor", color);
            created.Add(material);
            return material;
        }

        private Texture2D NewTexture(params Color[] pixels)
        {
            var texture = new Texture2D(pixels.Length, 1, TextureFormat.RGBA32, false, true) { filterMode = FilterMode.Point };
            texture.SetPixels(pixels);
            texture.Apply();
            created.Add(texture);
            return texture;
        }

        private static Color Shown(Color linear) => QualitySettings.activeColorSpace == ColorSpace.Linear ? linear.gamma : linear;

        [Test]
        public void StylizeRaisesSaturationAndBrightnessAndKeepsTheHue()
        {
            var look = new CartoonLook { saturation = 1.5f, brightness = 0.2f };
            Color gritty = new(0.4f, 0.3f, 0.25f);
            Color.RGBToHSV(gritty, out float h0, out float s0, out float v0);

            Color result = look.Stylize(gritty);
            Color.RGBToHSV(result, out float h1, out float s1, out float v1);

            Assert.AreEqual(h0, h1, 0.01f);
            Assert.AreEqual(s0 * 1.5f, s1, 0.01f);
            Assert.AreEqual(Mathf.Lerp(v0, 1f, 0.2f), v1, 0.01f);
        }

        [Test]
        public void StylizeNeverLeavesTheColourRangeAndKeepsAlpha()
        {
            var look = new CartoonLook { saturation = 2f, brightness = 0.5f };
            Color result = look.Stylize(new Color(0.95f, 0.1f, 0.1f, 0.4f));
            Assert.LessOrEqual(result.maxColorComponent, 1f);
            Assert.AreEqual(0.4f, result.a, 1e-4f);
        }

        [Test]
        public void NeutralSettingsLeaveAColourAlone()
        {
            var look = new CartoonLook { saturation = 1f, brightness = 0f };
            Color color = new(0.2f, 0.5f, 0.7f);
            Assert.AreEqual(color.r, look.Stylize(color).r, 0.01f);
            Assert.AreEqual(color.g, look.Stylize(color).g, 0.01f);
            Assert.AreEqual(color.b, look.Stylize(color).b, 0.01f);
        }

        [Test]
        public void TheAverageOfARedAndABluePixelIsPurple()
        {
            Texture2D texture = NewTexture(Color.red, Color.red, Color.blue, Color.blue);
            Assert.IsTrue(TextureAverage.TryAverage(texture, out Color average));

            Color expected = Shown(new Color(0.5f, 0f, 0.5f));
            Assert.AreEqual(expected.r, average.r, 0.03f);
            Assert.AreEqual(0f, average.g, 0.03f);
            Assert.AreEqual(expected.b, average.b, 0.03f);
        }

        [Test]
        public void ANullTextureHasNoAverage()
        {
            Assert.IsFalse(TextureAverage.TryAverage(null, out _));
        }

        [Test]
        public void StylizeFlattensATexturedMaterialIntoASolidMatteColour()
        {
            Material material = NewMaterial(Color.white);
            material.SetTexture("_BaseMap", NewTexture(Color.red, Color.red));
            material.SetTexture("_BumpMap", NewTexture(Color.blue));
            material.SetTexture("_OcclusionMap", NewTexture(Color.gray));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", 0.9f);
            material.SetFloat("_Smoothness", 0.8f);

            CartoonMaterials.Stylize(material, new CartoonLook { saturation = 1f, brightness = 0f, metallic = 0.15f, smoothness = 0.15f });

            Assert.IsNull(material.GetTexture("_BaseMap"));
            Assert.IsNull(material.GetTexture("_BumpMap"));
            Assert.IsNull(material.GetTexture("_OcclusionMap"));
            Assert.IsFalse(material.IsKeywordEnabled("_NORMALMAP"));
            Assert.AreEqual(0.15f, material.GetFloat("_Metallic"), 1e-4f);
            Assert.AreEqual(0.15f, material.GetFloat("_Smoothness"), 1e-4f);
            Color color = material.GetColor("_BaseColor");
            Assert.AreEqual(1f, color.r, 0.03f);
            Assert.AreEqual(0f, color.g, 0.03f);
        }

        [Test]
        public void ATintIsKeptWhenTheTextureIsAveraged()
        {
            Material material = NewMaterial(new Color(0.5f, 0.5f, 0.5f));
            material.SetTexture("_BaseMap", NewTexture(Color.white, Color.white));

            CartoonMaterials.Stylize(material, new CartoonLook { saturation = 1f, brightness = 0f });

            Assert.AreEqual(0.5f, material.GetColor("_BaseColor").r, 0.03f, "White texture times the grey tint.");
        }

        [Test]
        public void CutoutMaterialsKeepTheirTextureForTheShapeButLoseTheGrit()
        {
            Material material = NewMaterial(Color.white);
            Texture2D leaves = NewTexture(Color.green, Color.clear);
            material.SetTexture("_BaseMap", leaves);
            material.SetTexture("_BumpMap", NewTexture(Color.blue));
            material.SetFloat("_AlphaClip", 1f);

            CartoonMaterials.Stylize(material, new CartoonLook());

            Assert.AreSame(leaves, material.GetTexture("_BaseMap"));
            Assert.IsNull(material.GetTexture("_BumpMap"));
        }

        [Test]
        public void OnlyUrpLitFamilyMaterialsCanBeStylized()
        {
            Assert.IsTrue(CartoonMaterials.CanStylize(NewMaterial(Color.white)));
            Shader toon = Shader.Find("Scrubble/Toon");
            Assume.That(toon, Is.Not.Null);
            var toonMaterial = new Material(toon);
            created.Add(toonMaterial);
            Assert.IsFalse(CartoonMaterials.CanStylize(toonMaterial));
            Assert.IsFalse(CartoonMaterials.CanStylize(null));
        }

        [Test]
        public void ACloneLivesInItsOwnFolderAndTheOriginalIsUntouched()
        {
            Material source = NewMaterial(new Color(0.3f, 0.2f, 0.2f));
            source.SetFloat("_Metallic", 0.9f);
            var look = new CartoonLook();

            Material clone = CartoonMaterials.CloneAndStylize(source, TempFolder, look);

            Assert.AreNotSame(source, clone);
            Assert.IsTrue(CartoonMaterials.IsClone(clone, TempFolder));
            Assert.IsFalse(CartoonMaterials.IsClone(source, TempFolder));
            Assert.AreEqual(0.9f, source.GetFloat("_Metallic"), 1e-4f);
            Assert.AreEqual(0.15f, clone.GetFloat("_Metallic"), 1e-4f);

            string path = AssetDatabase.GetAssetPath(clone);
            Material again = CartoonMaterials.CloneAndStylize(source, TempFolder, look);
            Assert.AreEqual(path, AssetDatabase.GetAssetPath(again), "The same source refreshes its clone instead of piling up copies.");
            Assert.AreEqual(1, AssetDatabase.FindAssets("t:Material", new[] { TempFolder }).Length);
        }
    }
}
