using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace KeremDuzenli.XrHistoricalSite.Editor
{
    public static class PackageToolsMenu
    {
        private const string TemplateRelativePath = "WebGLTemplates~/FullWindow";
        private const string DestinationAssetPath = "Assets/WebGLTemplates/FullWindow";

        [MenuItem("Tools/XR Historical Site/Tests/Open Test Runner", false, 3000)]
        public static void OpenTestRunner()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Test Runner");
        }

        [MenuItem("Tools/XR Historical Site/Setup/Install WebGL Template", false, 2000)]
        public static void InstallWebGlTemplate()
        {
            PackageInfo packageInfo = PackageInfo.FindForAssembly(typeof(PackageToolsMenu).Assembly);
            if (packageInfo == null || string.IsNullOrEmpty(packageInfo.resolvedPath))
            {
                Debug.LogError("[PackageToolsMenu] Could not resolve package installation path.");
                return;
            }

            string sourceDirectory = Path.Combine(packageInfo.resolvedPath, TemplateRelativePath);
            if (!Directory.Exists(sourceDirectory))
            {
                Debug.LogError($"[PackageToolsMenu] WebGL template source not found at: {sourceDirectory}");
                return;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string destinationDirectory = Path.Combine(projectRoot ?? string.Empty, DestinationAssetPath);

            CopyDirectoryRecursive(sourceDirectory, destinationDirectory);
            AssetDatabase.Refresh();
            Debug.Log($"[PackageToolsMenu] Installed FullWindow WebGL template to: {DestinationAssetPath}");
        }

        private static void CopyDirectoryRecursive(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);

            string[] files = Directory.GetFiles(sourceDir);
            for (int i = 0; i < files.Length; i++)
            {
                string filePath = files[i];
                if (filePath.EndsWith(".meta")) continue;

                string destinationPath = Path.Combine(destinationDir, Path.GetFileName(filePath));
                File.Copy(filePath, destinationPath, overwrite: true);
            }

            string[] subdirectories = Directory.GetDirectories(sourceDir);
            for (int i = 0; i < subdirectories.Length; i++)
            {
                string subDir = subdirectories[i];
                string subDestination = Path.Combine(destinationDir, Path.GetFileName(subDir));
                CopyDirectoryRecursive(subDir, subDestination);
            }
        }
    }
}
