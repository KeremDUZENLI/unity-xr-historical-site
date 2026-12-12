using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Profile;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

namespace KeremDuzenli.XrHistoricalSite.Editor
{
    public static class BuildEnvironmentConfigurator
    {
        public const string ActiveProfileKey = "XrHistoricalSite_ActiveBuildProfile";
        public const string PendingProfileKey = "XrHistoricalSite_PendingBuildProfile";
        public const string PendingCatalogPathKey = "XrHistoricalSite_PendingCatalogPath";

        public static bool SwitchPlatform(BuildTargetProfile profile)
        {
            EditorUserBuildSettings.selectedBuildTargetGroup = profile.targetGroup;

            if (BuildProfile.GetActiveBuildProfile() != null)
            {
                BuildProfile.SetActiveBuildProfile(null);
            }

            if (EditorUserBuildSettings.activeBuildTarget != profile.targetPlatform)
            {
                return EditorUserBuildSettings.SwitchActiveBuildTarget(profile.targetGroup, profile.targetPlatform);
            }

            return true;
        }

        public static bool ApplyProjectSettings(BuildTargetProfile profile, string companyName)
        {
            if (profile.targetPlatform == BuildTarget.WebGL)
            {
                PlayerSettings.WebGL.template = string.IsNullOrEmpty(profile.webGlTemplate)
                    ? "PROJECT:FullWindow"
                    : profile.webGlTemplate;
                PlayerSettings.WebGL.dataCaching = true;
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.SetManagedStrippingLevel(profile.NamedTarget, ManagedStrippingLevel.High);
            }

            EditorUserBuildSettings.selectedBuildTargetGroup = profile.targetGroup;
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(profile.ResolvedScenePath, true) };

            PlayerSettings.companyName = companyName;
            PlayerSettings.productName = profile.buildName;
            PlayerSettings.bundleVersion = DateTime.UtcNow.ToString("yyyyMMdd.HHmm");
            PlayerSettings.SetApplicationIdentifier(profile.NamedTarget, profile.packageIdentifier);

            RenderPipelineAsset pipelineAsset = profile.ResolveRenderPipelineAsset();
            if (pipelineAsset == null)
            {
                Debug.LogError($"[BuildPipeline] RenderPipelineAsset missing for profile: {profile.profileId}");
                return false;
            }

            GraphicsSettings.defaultRenderPipeline = pipelineAsset;
            QualitySettings.renderPipeline = pipelineAsset;

            ApplyXrSettings(profile.targetGroup, profile.requiresOpenXr);
            AssetDatabase.SaveAssets();

            EditorPrefs.SetString(ActiveProfileKey, profile.profileId);
            return true;
        }

        public static string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "Untitled";

            char[] invalidChars = Path.GetInvalidFileNameChars();
            string sanitized = fileName;
            for (int i = 0; i < invalidChars.Length; i++)
            {
                sanitized = sanitized.Replace(invalidChars[i].ToString(), string.Empty);
            }

            return string.IsNullOrWhiteSpace(sanitized) ? "Untitled" : sanitized;
        }

        private static void ApplyXrSettings(BuildTargetGroup targetGroup, bool enableXr)
        {
            if (!EditorBuildSettings.TryGetConfigObject(
                    XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget buildTargetSettings))
            {
                return;
            }

            XRGeneralSettings settings = buildTargetSettings.SettingsForBuildTarget(targetGroup);
            if (settings == null) return;

            settings.InitManagerOnStart = enableXr;
            EditorUtility.SetDirty(settings);
        }
    }
}
