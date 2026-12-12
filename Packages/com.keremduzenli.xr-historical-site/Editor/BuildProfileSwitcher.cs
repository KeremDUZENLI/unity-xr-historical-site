using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KeremDuzenli.XrHistoricalSite.Editor
{
    public static class BuildProfileSwitcher
    {
        [InitializeOnLoadMethod]
        private static void RegisterReloadWatcher()
        {
            EditorApplication.delayCall += ProcessPendingConfiguration;
        }

        public static void TriggerProfileSwitch(BuildCatalogConfig catalog, BuildTargetProfile profile)
        {
            if (catalog == null || profile == null)
            {
                Debug.LogError("[BuildPipeline] BuildCatalogConfig and BuildTargetProfile must be assigned.");
                return;
            }

            string scenePath = profile.ResolvedScenePath;
            if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
            {
                Debug.LogError($"[BuildPipeline] Scene not found at: {scenePath}");
                return;
            }

            if (!EditorApplication.isPlaying && SceneManager.GetActiveScene().path != scenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogWarning("[BuildPipeline] Profile switch cancelled by user.");
                    return;
                }

                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            EditorPrefs.SetString(BuildEnvironmentConfigurator.PendingCatalogPathKey, AssetDatabase.GetAssetPath(catalog));
            EditorPrefs.SetString(BuildEnvironmentConfigurator.PendingProfileKey, profile.profileId);

            if (BuildEnvironmentConfigurator.SwitchPlatform(profile))
            {
                ProcessPendingConfiguration();
            }
        }

        private static void ProcessPendingConfiguration()
        {
            string pendingProfileId = EditorPrefs.GetString(BuildEnvironmentConfigurator.PendingProfileKey);
            string pendingCatalogPath = EditorPrefs.GetString(BuildEnvironmentConfigurator.PendingCatalogPathKey);
            if (string.IsNullOrEmpty(pendingProfileId) || string.IsNullOrEmpty(pendingCatalogPath))
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += ProcessPendingConfiguration;
                return;
            }

            BuildCatalogConfig catalog = AssetDatabase.LoadAssetAtPath<BuildCatalogConfig>(pendingCatalogPath);
            BuildTargetProfile profile = catalog != null ? catalog.FindById(pendingProfileId) : null;
            if (profile == null)
            {
                ClearPendingState();
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != profile.targetPlatform)
            {
                return;
            }

            ClearPendingState();

            string scenePath = profile.ResolvedScenePath;
            if (string.IsNullOrEmpty(scenePath) || !File.Exists(scenePath))
            {
                return;
            }

            if (!EditorApplication.isPlaying && SceneManager.GetActiveScene().path != scenePath)
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            if (BuildEnvironmentConfigurator.ApplyProjectSettings(profile, catalog.companyName))
            {
                EditorApplication.ExecuteMenuItem("File/Build Profiles");
                Debug.Log($"[BuildPipeline] Configured {profile.buildName} ({profile.targetPlatform}). Verify settings and click Build.");
            }
        }

        private static void ClearPendingState()
        {
            EditorPrefs.DeleteKey(BuildEnvironmentConfigurator.PendingProfileKey);
            EditorPrefs.DeleteKey(BuildEnvironmentConfigurator.PendingCatalogPathKey);
        }
    }

    public sealed class BuildProfileWindow : EditorWindow
    {
        private BuildCatalogConfig catalog;

        [MenuItem("Tools/XR Historical Site/Build Switcher", false, 2000)]
        public static void ShowWindow()
        {
            GetWindow<BuildProfileWindow>("XR Build Switcher");
        }

        private void OnEnable()
        {
            if (catalog == null)
            {
                string[] guids = AssetDatabase.FindAssets($"t:{nameof(BuildCatalogConfig)}");
                if (guids.Length > 0)
                {
                    catalog = AssetDatabase.LoadAssetAtPath<BuildCatalogConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }
        }

        private void OnGUI()
        {
            GUILayout.Label("Multi-Platform Build Profiles", EditorStyles.boldLabel);
            catalog = (BuildCatalogConfig)EditorGUILayout.ObjectField("Build Catalog", catalog, typeof(BuildCatalogConfig), false);

            if (catalog == null)
            {
                EditorGUILayout.HelpBox("Create a BuildCatalogConfig asset via Assets > Create > XR Historical Site > Build Catalog Config.", MessageType.Info);
                return;
            }

            string activeProfileId = EditorPrefs.GetString(BuildEnvironmentConfigurator.ActiveProfileKey, string.Empty);
            EditorGUILayout.Space(8);

            for (int i = 0; i < catalog.profiles.Count; i++)
            {
                BuildTargetProfile profile = catalog.profiles[i];
                if (profile == null) continue;

                bool isActive = profile.profileId == activeProfileId;
                string label = isActive
                    ? $"[ACTIVE] {profile.buildName} ({profile.targetPlatform})"
                    : $"Switch to {profile.buildName} ({profile.targetPlatform})";

                if (GUILayout.Button(label, GUILayout.Height(28)))
                {
                    BuildProfileSwitcher.TriggerProfileSwitch(catalog, profile);
                }
            }
        }
    }
}
