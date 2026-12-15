using System.IO;
using KeremDuzenli.XrHistoricalSite.Editor;
using KeremDuzenli.XrHistoricalSite.Runtime.Core;
using KeremDuzenli.XrHistoricalSite.Runtime.Panorama;
using KeremDuzenli.XrHistoricalSite.Runtime.Paradata;
using KeremDuzenli.XrHistoricalSite.Runtime.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace XrHistoricalSite.HostEditor
{
    public static class DemoSiteBootstrapper
    {
        private const string ModelAssetPath = "Assets/Models/generic_site.fbx";
        private const string MobilePipelinePath = "Assets/Settings/Mobile_RPAsset.asset";
        private const string ConfigsFolder = "Assets/Configs";
        private const string PrefabsFolder = "Assets/Prefabs";

        [MenuItem("Tools/XR Historical Site/Setup/Bootstrap Demo Configs and Prefabs", false, 2001)]
        public static void BootstrapAll()
        {
            EnsureFolder(ConfigsFolder);
            EnsureFolder(PrefabsFolder);

            GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelAssetPath);
            if (modelAsset == null)
            {
                Debug.LogError($"[DemoSiteBootstrapper] Model asset not found at: {ModelAssetPath}");
                return;
            }

            CreateConfigs();

            GameObject tempInstance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
            try
            {
                tempInstance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                tempInstance.transform.localScale = Vector3.one;

                Bounds environmentBounds = ComputeNodeBounds(tempInstance.transform.Find("G_0_Environment/ground") ?? tempInstance.transform);
                Bounds fenceBounds = ComputeNodeBounds(tempInstance.transform.Find("G_0_Environment/fences") ?? tempInstance.transform);
                Bounds monumentBounds = ComputeMonumentBounds(tempInstance.transform, environmentBounds);

                CreateGenericSitePrefab(tempInstance);
                CreateBoundaryPrefab(fenceBounds);
                CreatePlayerWebPrefab();
                CreatePanoramaCaptureRigPrefab(environmentBounds, monumentBounds);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                Debug.Log(
                    $"[DemoSiteBootstrapper] Completed.\n" +
                    $"  Configs: {ConfigsFolder}/ (4 ScriptableObjects)\n" +
                    $"  Prefabs: {PrefabsFolder}/ (GenericSite, Boundary, PlayerWeb, PanoramaCaptureRig)\n" +
                    $"  Detected Ground Bounds: center={environmentBounds.center}, size={environmentBounds.size}\n" +
                    $"  Detected Monument Bounds: center={monumentBounds.center}, size={monumentBounds.size}");
            }
            finally
            {
                Object.DestroyImmediate(tempInstance);
            }
        }

        private static void CreateConfigs()
        {
            CreateBuildCatalogConfig();
            CreateParadataLayerConfig();
            CreateInstructionContentConfig();
            CreatePanoramaDatasetConfig();
        }

        private static void CreateBuildCatalogConfig()
        {
            string assetPath = $"{ConfigsFolder}/BuildCatalogConfig.asset";
            BuildCatalogConfig config = LoadOrCreateAsset<BuildCatalogConfig>(assetPath);
            RenderPipelineAsset mobilePipeline = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(MobilePipelinePath);

            config.companyName = "XrHistoricalSite";
            config.profiles.Clear();

            config.profiles.Add(new BuildTargetProfile
            {
                profileId = "Demo-Panorama-HMD",
                buildName = "HistoricalSite-Panorama-HMD",
                scenePath = "Assets/Scenes/Demo-Panorama-HMD.unity",
                packageIdentifier = "com.keremduzenli.xrhistoricalsite.demo.panorama.hmd",
                targetPlatform = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                renderPipelineAsset = mobilePipeline,
                fallbackRenderPipelinePath = MobilePipelinePath,
                requiresOpenXr = true
            });

            config.profiles.Add(new BuildTargetProfile
            {
                profileId = "Demo-Interactive-HMD",
                buildName = "HistoricalSite-Interactive-HMD",
                scenePath = "Assets/Scenes/Demo-Interactive-HMD.unity",
                packageIdentifier = "com.keremduzenli.xrhistoricalsite.demo.interactive.hmd",
                targetPlatform = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                renderPipelineAsset = mobilePipeline,
                fallbackRenderPipelinePath = MobilePipelinePath,
                requiresOpenXr = true
            });

            config.profiles.Add(new BuildTargetProfile
            {
                profileId = "Demo-Interactive-WEB",
                buildName = "HistoricalSite-Interactive-WEB",
                scenePath = "Assets/Scenes/Demo-Interactive-WEB.unity",
                packageIdentifier = "com.keremduzenli.xrhistoricalsite.demo.interactive.web",
                targetPlatform = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                renderPipelineAsset = mobilePipeline,
                fallbackRenderPipelinePath = MobilePipelinePath,
                requiresOpenXr = false,
                webGlTemplate = "PROJECT:FullWindow"
            });

            EditorUtility.SetDirty(config);
        }

        private static void CreateParadataLayerConfig()
        {
            string assetPath = $"{ConfigsFolder}/ParadataLayerConfig.asset";
            ParadataLayerConfig config = LoadOrCreateAsset<ParadataLayerConfig>(assetPath);

            config.allowIndividualToggle = true;
            config.layers.Clear();

            config.layers.Add(new ParadataLayerDefinition
            {
                layerId = "extant",
                hierarchyNodeName = "G_1_Extant",
                displayLabel = "1. Extant",
                defaultVisible = true
            });
            config.layers.Add(new ParadataLayerDefinition
            {
                layerId = "documented",
                hierarchyNodeName = "G_2_Documented",
                displayLabel = "2. Documented",
                defaultVisible = true
            });
            config.layers.Add(new ParadataLayerDefinition
            {
                layerId = "probable",
                hierarchyNodeName = "G_3_Probable",
                displayLabel = "3. Probable",
                defaultVisible = true
            });
            config.layers.Add(new ParadataLayerDefinition
            {
                layerId = "hypothetical",
                hierarchyNodeName = "G_4_Hypothetical",
                displayLabel = "4. Hypothetical",
                defaultVisible = true
            });

            EditorUtility.SetDirty(config);
        }

        private static void CreateInstructionContentConfig()
        {
            string assetPath = $"{ConfigsFolder}/InstructionContentConfig.asset";
            InstructionContentConfig config = LoadOrCreateAsset<InstructionContentConfig>(assetPath);

            config.siteDisplayName = "Historical Site Walkthrough";
            config.mobileControlsBody =
                "Left Joystick<pos=260>: Move Forward, Back, Left, Right\n" +
                "Screen Drag<pos=260>: Look & Aim Around\n" +
                "Sprint Button<pos=260>: Toggle to Sprint\n" +
                "Jump Button<pos=260>: Tap to Jump";
            config.mobileLayersBody =
                "Historical Reconstruction Layers\n\n" +
                "Top Bar Buttons<pos=280>: Tap to Toggle Layers 1 / 2 / 3 / 4\n" +
                "Layer 1 & 2<pos=280>: Extant Ruins & Documented Data\n" +
                "Layer 3 & 4<pos=280>: Probable & Hypothetical Parts";

            EditorUtility.SetDirty(config);
        }

        private static void CreatePanoramaDatasetConfig()
        {
            string assetPath = $"{ConfigsFolder}/PanoramaDatasetConfig.asset";
            PanoramaDatasetConfig config = LoadOrCreateAsset<PanoramaDatasetConfig>(assetPath);

            config.primaryEngineLabel = "Preset A";
            config.secondaryEngineLabel = "Preset B";
            config.slideDurationSeconds = 5.0f;
            config.longPressLockSeconds = 4.0f;

            if (config.viewpoints.Count == 0)
            {
                for (int i = 1; i <= 5; i++)
                {
                    config.viewpoints.Add(new PanoramaViewpoint
                    {
                        viewpointLabel = $"Viewpoint {i}",
                        startYaw = 0f
                    });
                }
            }

            EditorUtility.SetDirty(config);
        }

        private static void CreateGenericSitePrefab(GameObject sourceInstance)
        {
            string prefabPath = $"{PrefabsFolder}/GenericSite.prefab";
            sourceInstance.name = "GenericSite";
            PrefabUtility.SaveAsPrefabAsset(sourceInstance, prefabPath);
        }

        private static void CreateBoundaryPrefab(Bounds perimeterBounds)
        {
            const float wallInset = 0.6f;
            const float wallThickness = 1.0f;
            const float wallHeight = 20.0f;

            GameObject root = new GameObject("Boundary");
            try
            {
                float halfX = Mathf.Max(2.0f, (perimeterBounds.size.x * 0.5f) - wallInset);
                float halfZ = Mathf.Max(2.0f, (perimeterBounds.size.z * 0.5f) - wallInset);
                float baseCenterY = perimeterBounds.min.y + (wallHeight * 0.5f) - 2.0f;
                Vector3 center = perimeterBounds.center;

                CreateBoundaryWall(root.transform, "Boundary_West",
                    new Vector3(center.x - halfX - (wallThickness * 0.5f), baseCenterY, center.z),
                    new Vector3(wallThickness, wallHeight, (halfZ * 2f) + (wallThickness * 2f)));

                CreateBoundaryWall(root.transform, "Boundary_East",
                    new Vector3(center.x + halfX + (wallThickness * 0.5f), baseCenterY, center.z),
                    new Vector3(wallThickness, wallHeight, (halfZ * 2f) + (wallThickness * 2f)));

                CreateBoundaryWall(root.transform, "Boundary_South",
                    new Vector3(center.x, baseCenterY, center.z - halfZ - (wallThickness * 0.5f)),
                    new Vector3((halfX * 2f) + (wallThickness * 2f), wallHeight, wallThickness));

                CreateBoundaryWall(root.transform, "Boundary_North",
                    new Vector3(center.x, baseCenterY, center.z + halfZ + (wallThickness * 0.5f)),
                    new Vector3((halfX * 2f) + (wallThickness * 2f), wallHeight, wallThickness));

                CreateBoundaryWall(root.transform, "Boundary_Ceiling",
                    new Vector3(center.x, perimeterBounds.min.y + wallHeight - 2.0f, center.z),
                    new Vector3((halfX * 2f) + (wallThickness * 2f), wallThickness, (halfZ * 2f) + (wallThickness * 2f)));

                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/Boundary.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreateBoundaryWall(Transform parent, string wallName, Vector3 localPosition, Vector3 localScale)
        {
            GameObject wall = new GameObject(wallName);
            wall.transform.SetParent(parent, false);
            wall.transform.localPosition = localPosition;
            wall.transform.localScale = localScale;

            BoxCollider collider = wall.AddComponent<BoxCollider>();
            collider.isTrigger = false;
            collider.size = Vector3.one;
            collider.center = Vector3.zero;
        }

        private static void CreatePlayerWebPrefab()
        {
            GameObject root = new GameObject("PlayerWeb");
            try
            {
                root.tag = "Player";

                CharacterController controller = root.AddComponent<CharacterController>();
                controller.height = 1.20f;
                controller.radius = 0.20f;
                controller.slopeLimit = 45.0f;
                controller.stepOffset = 0.25f;
                controller.skinWidth = 0.02f;
                controller.minMoveDistance = 0.001f;
                controller.center = new Vector3(0f, 0.60f, 0f);

                FirstPersonLocomotionController locomotion = root.AddComponent<FirstPersonLocomotionController>();

                GameObject cameraRoot = new GameObject("CameraRoot");
                cameraRoot.transform.SetParent(root.transform, false);
                cameraRoot.transform.localPosition = new Vector3(0f, XRViewRecenterer.DefaultEyeHeightMeters, 0f);

                GameObject cameraGo = new GameObject("Main Camera");
                cameraGo.tag = "MainCamera";
                cameraGo.transform.SetParent(cameraRoot.transform, false);
                cameraGo.transform.localPosition = Vector3.zero;

                Camera cam = cameraGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.fieldOfView = 65.0f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = 150.0f;
                cam.allowHDR = false;
                cam.allowMSAA = true;
                cam.useOcclusionCulling = false;

                cameraGo.AddComponent<AudioListener>();

                UniversalAdditionalCameraData urpData = cameraGo.AddComponent<UniversalAdditionalCameraData>();
                urpData.renderShadows = true;
                urpData.renderPostProcessing = true;
                urpData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                urpData.antialiasingQuality = AntialiasingQuality.High;
                urpData.allowXRRendering = false;

                SerializedObject serializedLocomotion = new SerializedObject(locomotion);
                serializedLocomotion.FindProperty("cameraPitchTarget").objectReferenceValue = cameraRoot.transform;
                serializedLocomotion.ApplyModifiedPropertiesWithoutUndo();

                GameObject eventSystemGo = new GameObject("UI_EventSystem");
                eventSystemGo.transform.SetParent(root.transform, false);
                eventSystemGo.AddComponent<EventSystem>();
                InputSystemUIInputModule uiModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
                uiModule.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;

                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/PlayerWeb.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreatePanoramaCaptureRigPrefab(Bounds groundBounds, Bounds monumentBounds)
        {
            GameObject root = new GameObject("PanoramaCaptureRig");
            try
            {
                float eyeY = groundBounds.max.y + XRViewRecenterer.DefaultEyeHeightMeters;
                Vector3 focus = new Vector3(monumentBounds.center.x, eyeY, monumentBounds.center.z);
                float orbitRadius = Mathf.Max(monumentBounds.extents.x, monumentBounds.extents.z) + 5.5f;

                CreateCaptureCamera(root.transform, "CaptureCam_1_Front",
                    focus + new Vector3(0f, 0f, -orbitRadius), focus);
                CreateCaptureCamera(root.transform, "CaptureCam_2_SouthEast",
                    focus + new Vector3(orbitRadius * 0.78f, 0f, -orbitRadius * 0.65f), focus);
                CreateCaptureCamera(root.transform, "CaptureCam_3_Back",
                    focus + new Vector3(0f, 0f, orbitRadius), focus);
                CreateCaptureCamera(root.transform, "CaptureCam_4_NorthWest",
                    focus + new Vector3(-orbitRadius * 0.78f, 0f, orbitRadius * 0.65f), focus);
                CreateCaptureCamera(root.transform, "CaptureCam_5_Interior",
                    focus, focus + Vector3.forward);

                PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabsFolder}/PanoramaCaptureRig.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreateCaptureCamera(Transform parent, string cameraName, Vector3 worldPosition, Vector3 lookTarget)
        {
            GameObject camGo = new GameObject(cameraName);
            camGo.transform.SetParent(parent, false);
            camGo.transform.position = worldPosition;
            camGo.transform.LookAt(lookTarget, Vector3.up);

            Camera cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 60.0f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 150.0f;
            cam.stereoSeparation = 0.064f;
            cam.allowHDR = false;
            cam.allowMSAA = true;

            UniversalAdditionalCameraData urpData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpData.renderShadows = true;
            urpData.allowXRRendering = false;
        }

        private static Bounds ComputeNodeBounds(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(Vector3.zero, new Vector3(20f, 2f, 20f));
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static Bounds ComputeMonumentBounds(Transform siteRoot, Bounds fallback)
        {
            string[] strata = { "G_1_Extant", "G_2_Documented", "G_3_Probable", "G_4_Hypothetical" };
            bool initialized = false;
            Bounds combined = fallback;

            for (int i = 0; i < strata.Length; i++)
            {
                Transform child = siteRoot.Find(strata[i]);
                if (child == null) continue;

                Renderer[] renderers = child.GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (!initialized)
                    {
                        combined = renderers[r].bounds;
                        initialized = true;
                    }
                    else
                    {
                        combined.Encapsulate(renderers[r].bounds);
                    }
                }
            }

            return combined;
        }

        private static T LoadOrCreateAsset<T>(string assetPath) where T : ScriptableObject
        {
            T existing = AssetDatabase.LoadAssetAtPath<T>(assetPath);
            if (existing != null) return existing;

            T created = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(created, assetPath);
            return created;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string parent = Path.GetDirectoryName(assetFolderPath)?.Replace("\\", "/");
            string leaf = Path.GetFileName(assetFolderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(leaf))
            {
                AssetDatabase.CreateFolder(parent, leaf);
            }
        }
    }
}