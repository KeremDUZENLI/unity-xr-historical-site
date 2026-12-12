using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace KeremDuzenli.XrHistoricalSite.Editor
{
    [Serializable]
    public sealed class BuildTargetProfile
    {
        public string profileId = "Interactive-HMD";
        public string buildName = "HistoricalSite-Interactive-HMD";
        public SceneAsset sceneAsset;
        public string scenePath = "Assets/Scenes/Demo-Interactive-HMD.unity";
        public string packageIdentifier = "com.example.xrhistoricalsite.interactive.hmd";
        public BuildTarget targetPlatform = BuildTarget.Android;
        public BuildTargetGroup targetGroup = BuildTargetGroup.Android;
        public RenderPipelineAsset renderPipelineAsset;
        public string fallbackRenderPipelinePath = "Assets/Settings/Mobile_RPAsset.asset";
        public bool requiresOpenXr = true;
        public string webGlTemplate = "PROJECT:FullWindow";

        public NamedBuildTarget NamedTarget => NamedBuildTarget.FromBuildTargetGroup(targetGroup);

        public string ResolvedScenePath =>
            sceneAsset != null ? AssetDatabase.GetAssetPath(sceneAsset) : scenePath;

        public RenderPipelineAsset ResolveRenderPipelineAsset()
        {
            if (renderPipelineAsset != null)
            {
                return renderPipelineAsset;
            }

            return string.IsNullOrEmpty(fallbackRenderPipelinePath)
                ? null
                : AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(fallbackRenderPipelinePath);
        }
    }

    [CreateAssetMenu(
        fileName = "BuildCatalogConfig",
        menuName = "XR Historical Site/Build Catalog Config",
        order = 1)]
    public sealed class BuildCatalogConfig : ScriptableObject
    {
        public string companyName = "DefaultOrganization";
        public List<BuildTargetProfile> profiles = new List<BuildTargetProfile>();

        public BuildTargetProfile FindById(string profileId)
        {
            if (string.IsNullOrEmpty(profileId)) return null;

            for (int i = 0; i < profiles.Count; i++)
            {
                BuildTargetProfile profile = profiles[i];
                if (profile != null && string.Equals(profile.profileId, profileId, StringComparison.Ordinal))
                {
                    return profile;
                }
            }

            return null;
        }

        private void OnValidate()
        {
            for (int i = 0; i < profiles.Count; i++)
            {
                BuildTargetProfile profile = profiles[i];
                if (profile != null && profile.sceneAsset != null)
                {
                    profile.scenePath = AssetDatabase.GetAssetPath(profile.sceneAsset);
                }
            }
        }
    }
}
