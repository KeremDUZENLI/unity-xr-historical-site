using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace KeremDuzenli.XrHistoricalSite.Editor
{
    public sealed class ExportImageWindow : EditorWindow
    {
        public enum ExportMode
        {
            Stereo360TopBottom = 0,
            Flat2D = 1
        }

        private Camera targetCamera;
        private ExportMode exportMode = ExportMode.Stereo360TopBottom;
        private bool saveAsJpeg = true;
        private string outputSubfolder = "Images";

        private int stereoResolution = 8192;
        private float ipdMeters = 0.064f;

        private float focalLengthMm = 24.0f;
        private int flatWidth = 3840;
        private int flatHeight = 2160;

        [MenuItem("Tools/XR Historical Site/Export/Image", false, 4001)]
        public static void ShowWindow()
        {
            GetWindow<ExportImageWindow>("Export Image");
        }

        public static float CalculateVerticalFov(float focalMm, float aspect)
        {
            float sensorHeightMm = 36.0f / aspect;
            return 2.0f * Mathf.Atan(sensorHeightMm / (2.0f * focalMm)) * Mathf.Rad2Deg;
        }

        private void OnGUI()
        {
            GUILayout.Label("Export Settings", EditorStyles.boldLabel);

            targetCamera = (Camera)EditorGUILayout.ObjectField("Target Camera", targetCamera ?? Camera.main, typeof(Camera), true);
            exportMode = (ExportMode)EditorGUILayout.EnumPopup("Export Mode", exportMode);
            saveAsJpeg = EditorGUILayout.Toggle("Save As JPEG", saveAsJpeg);
            outputSubfolder = EditorGUILayout.TextField("Assets Subfolder", outputSubfolder);

            EditorGUILayout.Space(10);

            if (exportMode == ExportMode.Stereo360TopBottom)
            {
                DrawStereoFields();
            }
            else
            {
                DrawFlatFields();
            }

            EditorGUILayout.Space(15);

            if (GUILayout.Button("Capture and Export", GUILayout.Height(30)))
            {
                ExecuteExport();
            }
        }

        private void DrawStereoFields()
        {
            stereoResolution = EditorGUILayout.IntPopup("Resolution", stereoResolution, new[] { "4096 x 4096", "8192 x 8192" }, new[] { 4096, 8192 });
            ipdMeters = EditorGUILayout.FloatField("IPD (Meters)", ipdMeters);
        }

        private void DrawFlatFields()
        {
            focalLengthMm = EditorGUILayout.FloatField("Focal Length (mm)", focalLengthMm);
            flatWidth = EditorGUILayout.IntPopup("Resolution (16:9)", flatWidth, new[] { "1920 x 1080", "3840 x 2160" }, new[] { 1920, 3840 });
            flatHeight = flatWidth == 1920 ? 1080 : 2160;
        }

        private void ExecuteExport()
        {
            if (targetCamera == null)
            {
                Debug.LogError("[ExportImage] No Target Camera assigned.");
                return;
            }

            if (exportMode == ExportMode.Stereo360TopBottom)
            {
                CaptureStereo360();
            }
            else
            {
                CaptureFlat2D();
            }
        }

        private void CaptureStereo360()
        {
            float originalSeparation = targetCamera.stereoSeparation;
            targetCamera.stereoSeparation = ipdMeters;

            const int cubemapSize = 4096;
            RenderTexture cubeLeft = new RenderTexture(cubemapSize, cubemapSize, 24, RenderTextureFormat.ARGB32) { dimension = TextureDimension.Cube };
            RenderTexture cubeRight = new RenderTexture(cubemapSize, cubemapSize, 24, RenderTextureFormat.ARGB32) { dimension = TextureDimension.Cube };
            RenderTexture equirect = new RenderTexture(stereoResolution, stereoResolution, 0, RenderTextureFormat.ARGB32);

            targetCamera.RenderToCubemap(cubeLeft, 63, Camera.MonoOrStereoscopicEye.Left);
            targetCamera.RenderToCubemap(cubeRight, 63, Camera.MonoOrStereoscopicEye.Right);

            cubeLeft.ConvertToEquirect(equirect, Camera.MonoOrStereoscopicEye.Left);
            cubeRight.ConvertToEquirect(equirect, Camera.MonoOrStereoscopicEye.Right);

            SaveRenderTexture(equirect, "Stereo_360");

            targetCamera.stereoSeparation = originalSeparation;
            DestroyImmediate(cubeLeft);
            DestroyImmediate(cubeRight);
            DestroyImmediate(equirect);
        }

        private void CaptureFlat2D()
        {
            bool originalPhysical = targetCamera.usePhysicalProperties;
            float originalFov = targetCamera.fieldOfView;
            RenderTexture originalTarget = targetCamera.targetTexture;

            targetCamera.usePhysicalProperties = false;
            float aspect = (float)flatWidth / flatHeight;
            targetCamera.fieldOfView = CalculateVerticalFov(focalLengthMm, aspect);

            RenderTexture renderTexture = new RenderTexture(flatWidth, flatHeight, 24, RenderTextureFormat.ARGB32);
            targetCamera.targetTexture = renderTexture;
            targetCamera.Render();

            SaveRenderTexture(renderTexture, "Flat_2D");

            targetCamera.targetTexture = originalTarget;
            targetCamera.usePhysicalProperties = originalPhysical;
            targetCamera.fieldOfView = originalFov;
            DestroyImmediate(renderTexture);
        }

        private void SaveRenderTexture(RenderTexture sourceTexture, string exportType)
        {
            RenderTexture.active = sourceTexture;
            Texture2D texture = new Texture2D(sourceTexture.width, sourceTexture.height, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, sourceTexture.width, sourceTexture.height), 0, 0);
            texture.Apply();
            RenderTexture.active = null;

            byte[] encodedBytes = saveAsJpeg ? texture.EncodeToJPG(100) : texture.EncodeToPNG();
            DestroyImmediate(texture);

            string folderName = string.IsNullOrWhiteSpace(outputSubfolder) ? "Images" : outputSubfolder.Trim();
            string folderPath = Path.Combine(Application.dataPath, folderName);
            Directory.CreateDirectory(folderPath);

            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string extension = saveAsJpeg ? ".jpg" : ".png";
            string safeCameraName = BuildEnvironmentConfigurator.SanitizeFileName(targetCamera.name);
            string filePath = Path.Combine(folderPath, $"{exportType}_{safeCameraName}_{timestamp}{extension}");

            File.WriteAllBytes(filePath, encodedBytes);
            AssetDatabase.Refresh();

            Debug.Log($"[ExportImage] Saved to: {filePath}");
        }
    }
}
