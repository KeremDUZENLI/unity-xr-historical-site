using KeremDuzenli.XrHistoricalSite.Editor;
using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using NUnit.Framework;
using UnityEngine;

namespace KeremDuzenli.XrHistoricalSite.Tests
{
    public sealed class EditorAndCoreUtilitiesTests
    {
        [TearDown]
        public void TearDown()
        {
            MobilePlatformContext.ClearOverride();
        }

        [Test]
        public void CalculateVerticalFov_FullFrame24mmAt16By9_MatchesOpticalFormula()
        {
            float aspect = 16.0f / 9.0f;
            float fov = ExportImageWindow.CalculateVerticalFov(24.0f, aspect);

            Assert.That(fov, Is.EqualTo(45.75f).Within(0.1f));
        }

        [Test]
        public void SanitizeFileName_EmptyOrInvalidCharacters_ReturnsSafeName()
        {
            Assert.AreEqual("Untitled", BuildEnvironmentConfigurator.SanitizeFileName(string.Empty));
            Assert.AreEqual("Untitled", BuildEnvironmentConfigurator.SanitizeFileName("   "));
            Assert.AreEqual("Demo_Camera", BuildEnvironmentConfigurator.SanitizeFileName("Demo_Camera"));
        }

        [Test]
        public void IsSimulatedXrDevice_DetectsSimulatorIdentifiersCaseInsensitively()
        {
            Assert.IsTrue(XRSimulatorContext.IsSimulatedXrDevice("XRSimulatedHMD"));
            Assert.IsTrue(XRSimulatorContext.IsSimulatedXrDevice("xrsimulatedcontroller"));
            Assert.IsFalse(XRSimulatorContext.IsSimulatedXrDevice("OculusTouchController"));
            Assert.IsFalse(XRSimulatorContext.IsSimulatedXrDevice(string.Empty));
        }

        [Test]
        public void MobilePlatformContext_SetAndClearOverride_AppliesDeterministically()
        {
            MobilePlatformContext.SetOverride(true);
            Assert.IsTrue(MobilePlatformContext.IsMobile);

            MobilePlatformContext.SetOverride(false);
            Assert.IsFalse(MobilePlatformContext.IsMobile);

            MobilePlatformContext.ClearOverride();
            Assert.AreEqual(Application.isMobilePlatform, MobilePlatformContext.IsMobile);
        }

        [Test]
        public void BuildCatalogConfig_FindById_ReturnsMatchingProfileOrNull()
        {
            BuildCatalogConfig catalog = ScriptableObject.CreateInstance<BuildCatalogConfig>();
            try
            {
                catalog.profiles.Add(new BuildTargetProfile { profileId = "Demo-WEB", buildName = "Demo-WEB" });

                BuildTargetProfile matched = catalog.FindById("Demo-WEB");
                BuildTargetProfile missing = catalog.FindById("NonExistent");

                Assert.IsNotNull(matched);
                Assert.AreEqual("Demo-WEB", matched.buildName);
                Assert.IsNull(missing);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }
    }
}
