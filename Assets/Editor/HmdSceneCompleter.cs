using System;
using System.IO;
using System.Linq;
using KeremDuzenli.XrHistoricalSite.Runtime.Paradata;
using KeremDuzenli.XrHistoricalSite.Runtime.Tour;
using KeremDuzenli.XrHistoricalSite.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace XrHistoricalSite.HostEditor
{
    public static class HmdSceneCompleter
    {
        private const string ParadataConfigPath = "Assets/Configs/ParadataLayerConfig.asset";
        private const string InstructionConfigPath = "Assets/Configs/InstructionContentConfig.asset";
        private const string EyeOpenPath = "Assets/Images/UI_Icons/Icon_Eye_Open.png";
        private const string EyeClosedPath = "Assets/Images/UI_Icons/Icon_Eye_Closed.png";
        private const string QuestLeftIconPath = "Assets/Images/Instructions/instruction_metaquest_left.png";
        private const string QuestRightIconPath = "Assets/Images/Instructions/instruction_metaquest_right.png";
        private const string HologramIconPath = "Assets/Images/Instructions/instruction_hologram.png";

        private static readonly Color ActiveLayerGreen = new Color(0.16f, 0.58f, 0.38f, 0.92f);
        private static readonly Color ModalOverlayBg = new Color(0f, 0f, 0f, 0.784f);
        private static readonly Color PauseOverlayBg = new Color(0f, 0f, 0f, 0.706f);
        private static readonly Color DarkButtonTextColor = new Color(0.196f, 0.196f, 0.196f, 1.0f);

        private static readonly string[] ReservedSimulatorKeys =
        {
            "<Keyboard>/t", "<Keyboard>/g", "<Keyboard>/f", "<Keyboard>/h",
            "<Keyboard>/i", "<Keyboard>/k", "<Keyboard>/j", "<Keyboard>/l",
            "<Keyboard>/3", "<Keyboard>/4", "<Keyboard>/5", "<Keyboard>/6",
            "<Keyboard>/8", "<Keyboard>/9", "<Keyboard>/0", "<Keyboard>/minus",
            "<Keyboard>/b", "<Keyboard>/m"
        };

        [MenuItem("Tools/XR Historical Site/Setup/Complete Interactive HMD Scene (Inputs, Teleport & Canvas)", false, 2003)]
        public static void CompleteHmdScene()
        {
            GameObject siteRoot = GameObject.Find("GenericSite");
            GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            GameObject hologramsRoot = GameObject.Find("Holograms");

            if (siteRoot == null || xrOrigin == null)
            {
                Debug.LogError("[HmdSceneCompleter] Open Demo-Interactive-HMD first. Requires 'GenericSite' and 'XR Origin (XR Rig)' in the scene.");
                return;
            }

            ParadataLayerConfig paradataConfig = AssetDatabase.LoadAssetAtPath<ParadataLayerConfig>(ParadataConfigPath);
            InstructionContentConfig instructionConfig = AssetDatabase.LoadAssetAtPath<InstructionContentConfig>(InstructionConfigPath);

            if (paradataConfig == null || instructionConfig == null)
            {
                Debug.LogError("[HmdSceneCompleter] Missing ParadataLayerConfig or InstructionContentConfig in Assets/Configs/.");
                return;
            }

            string xriActionsPath = CleanInputActionsAssets();
            XRInteractionManager interactionManager = EnsureInteractionManager();
            EnsureXrEventSystem(xriActionsPath);
            FixXrRigAndTeleport(xrOrigin, siteRoot, hologramsRoot, interactionManager, out TeleportationArea groundTeleportArea);
            BuildWorldSpaceCanvas(siteRoot, xrOrigin, hologramsRoot, paradataConfig, instructionConfig, groundTeleportArea);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[HmdSceneCompleter] Completed Demo-Interactive-HMD: fixed SimulatorUI bindings, Teleport InputActionReference select, Mouse UI raycasting, and exact legacy font/button sizes. Press Play to test, then Ctrl+S to save.");
        }

        private static string CleanInputActionsAssets()
        {
            string xriDefaultPath = null;
            string[] allGuids = AssetDatabase.FindAssets("t:InputActionAsset", new[] { "Assets/Samples" });
            for (int i = 0; i < allGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(allGuids[i]);
                if (path.EndsWith("XRI Default Input Actions.inputactions", StringComparison.OrdinalIgnoreCase))
                {
                    xriDefaultPath = path;
                    PatchXriDefaultInputActions(path);
                }
                else if (path.IndexOf("Simulator", StringComparison.OrdinalIgnoreCase) >= 0 && path.EndsWith(".inputactions", StringComparison.OrdinalIgnoreCase))
                {
                    SanitizeSimulatorInputActions(path);
                }
            }

            return xriDefaultPath;
        }

        private static void PatchXriDefaultInputActions(string assetPath)
        {
            string fullPath = Path.GetFullPath(assetPath);
            if (!File.Exists(fullPath)) return;

            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(fullPath));

            InputActionMap leftInt = asset.FindActionMap("XRI Left Interaction");
            if (leftInt != null)
            {
                ReplaceKeyboardBindings(leftInt.FindAction("Select"), "<Keyboard>/3");
                ReplaceKeyboardBindings(leftInt.FindAction("Activate"), "<Keyboard>/4");
                ReplaceKeyboardBindings(leftInt.FindAction("UI Press"), "<Keyboard>/4");
                ReplaceKeyboardBindings(leftInt.FindAction("Scale Toggle"), "<Keyboard>/b");
            }

            InputActionMap leftLoco = asset.FindActionMap("XRI Left Locomotion");
            if (leftLoco != null)
            {
                ReplaceKeyboardBindings(leftLoco.FindAction("Teleport Mode"), "<Keyboard>/6");
                ReplaceKeyboardBindings(leftLoco.FindAction("Teleport Mode Cancel"), "<Keyboard>/3");
                ReplaceKeyboardBindings(leftLoco.FindAction("Jump"));
                ReplaceKeyboardBindings(leftLoco.FindAction("Grab Move"));
            }

            InputActionMap rightInt = asset.FindActionMap("XRI Right Interaction");
            if (rightInt != null)
            {
                ReplaceKeyboardBindings(rightInt.FindAction("Select"), "<Keyboard>/minus");
                ReplaceKeyboardBindings(rightInt.FindAction("Activate"), "<Keyboard>/0");
                ReplaceKeyboardBindings(rightInt.FindAction("UI Press"), "<Keyboard>/0");
                ReplaceKeyboardBindings(rightInt.FindAction("Scale Toggle"), "<Keyboard>/m");
            }

            InputActionMap rightLoco = asset.FindActionMap("XRI Right Locomotion");
            if (rightLoco != null)
            {
                ReplaceKeyboardBindings(rightLoco.FindAction("Teleport Mode"), "<Keyboard>/8");
                ReplaceKeyboardBindings(rightLoco.FindAction("Teleport Mode Cancel"), "<Keyboard>/minus");
                ReplaceKeyboardBindings(rightLoco.FindAction("Jump"));
                ReplaceKeyboardBindings(rightLoco.FindAction("Grab Move"));
            }

            File.WriteAllText(fullPath, asset.ToJson());
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }

        private static void SanitizeSimulatorInputActions(string assetPath)
        {
            string fullPath = Path.GetFullPath(assetPath);
            if (!File.Exists(fullPath)) return;

            InputActionAsset asset = InputActionAsset.FromJson(File.ReadAllText(fullPath));
            bool modified = false;

            foreach (InputActionMap map in asset.actionMaps)
            {
                foreach (InputAction action in map.actions)
                {
                    if (action.bindings.Count == 0)
                    {
                        action.AddBinding(string.Empty);
                        modified = true;
                        continue;
                    }

                    for (int i = 0; i < action.bindings.Count; i++)
                    {
                        string bindingPath = action.bindings[i].path;
                        if (string.IsNullOrEmpty(bindingPath)) continue;

                        if (bindingPath.Equals("<Keyboard>/y", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        if (bindingPath.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase))
                        {
                            bool isReserved = ReservedSimulatorKeys.Any(k => bindingPath.Equals(k, StringComparison.OrdinalIgnoreCase));
                            if (isReserved ||
                                action.name.IndexOf("Primary", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                action.name.IndexOf("Secondary", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                action.name.IndexOf("Grip", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                action.name.IndexOf("Trigger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                action.name.IndexOf("Axis", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                action.name.IndexOf("Manipulate", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                action.ChangeBinding(i).WithPath(string.Empty);
                                modified = true;
                            }
                        }
                    }
                }
            }

            if (modified)
            {
                File.WriteAllText(fullPath, asset.ToJson());
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }
        }

        private static void ReplaceKeyboardBindings(InputAction action, params string[] newKeyboardPaths)
        {
            if (action == null) return;

            for (int i = action.bindings.Count - 1; i >= 0; i--)
            {
                string path = action.bindings[i].path;
                if (!string.IsNullOrEmpty(path) && path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase))
                {
                    action.ChangeBinding(i).Erase();
                }
            }

            for (int i = 0; i < newKeyboardPaths.Length; i++)
            {
                action.AddBinding(newKeyboardPaths[i]);
            }
        }

        private static XRInteractionManager EnsureInteractionManager()
        {
            XRInteractionManager manager = Object.FindFirstObjectByType<XRInteractionManager>();
            if (manager != null) return manager;

            GameObject go = new GameObject("XR Interaction Manager");
            return go.AddComponent<XRInteractionManager>();
        }

        private static void EnsureXrEventSystem(string xriActionsPath)
        {
            EventSystem existing = Object.FindFirstObjectByType<EventSystem>();
            GameObject go = existing != null ? existing.gameObject : new GameObject("EventSystem");
            if (existing == null) go.AddComponent<EventSystem>();

            XRUIInputModule uiModule = go.GetComponent<XRUIInputModule>();
            if (uiModule == null)
            {
                foreach (BaseInputModule module in go.GetComponents<BaseInputModule>())
                {
                    Object.DestroyImmediate(module);
                }

                uiModule = go.AddComponent<XRUIInputModule>();
            }

            uiModule.enableXRInput = true;
            uiModule.enableMouseInput = true;
            uiModule.enableTouchInput = true;
            uiModule.enableBuiltinActionsAsFallback = true;

            if (!string.IsNullOrEmpty(xriActionsPath))
            {
                InputActionReference[] refs = AssetDatabase.LoadAllAssetsAtPath(xriActionsPath).OfType<InputActionReference>().ToArray();
                uiModule.pointAction = FindActionRef(refs, "XRI UI/Point");
                uiModule.leftClickAction = FindActionRef(refs, "XRI UI/Click");
                uiModule.middleClickAction = FindActionRef(refs, "XRI UI/MiddleClick");
                uiModule.rightClickAction = FindActionRef(refs, "XRI UI/RightClick");
                uiModule.scrollWheelAction = FindActionRef(refs, "XRI UI/ScrollWheel");
                uiModule.navigateAction = FindActionRef(refs, "XRI UI/Navigate");
                uiModule.submitAction = FindActionRef(refs, "XRI UI/Submit");
                uiModule.cancelAction = FindActionRef(refs, "XRI UI/Cancel");
            }

            EditorUtility.SetDirty(uiModule);
        }

        private static InputActionReference FindActionRef(InputActionReference[] references, string fullActionName)
        {
            for (int i = 0; i < references.Length; i++)
            {
                InputActionReference r = references[i];
                if (r != null && r.action != null && r.action.actionMap != null)
                {
                    string candidate = $"{r.action.actionMap.name}/{r.action.name}";
                    if (string.Equals(candidate, fullActionName, StringComparison.OrdinalIgnoreCase))
                    {
                        return r;
                    }
                }
            }

            return null;
        }

        private static void FixXrRigAndTeleport(
            GameObject xrOrigin,
            GameObject siteRoot,
            GameObject hologramsRoot,
            XRInteractionManager interactionManager,
            out TeleportationArea groundTeleportArea)
        {
            Camera mainCam = xrOrigin.GetComponentInChildren<Camera>(true);
            if (mainCam != null)
            {
                mainCam.allowHDR = false;
                mainCam.useOcclusionCulling = false;
                EditorUtility.SetDirty(mainCam);
            }

            DisableChildByPath(xrOrigin.transform, "Camera Offset/Left Controller/Poke Interactor");
            DisableChildByPath(xrOrigin.transform, "Camera Offset/Right Controller/Poke Interactor");

            DisableControllerVisualShadows(xrOrigin.transform.Find("Camera Offset/Left Controller/Left Controller Visual"));
            DisableControllerVisualShadows(xrOrigin.transform.Find("Camera Offset/Right Controller/Right Controller Visual"));

            InteractionLayerMask teleportMask = InteractionLayerMask.GetMask("Teleport");
            if (teleportMask.value == 0)
            {
                teleportMask = InteractionLayerMask.GetMask("Default");
            }

            TeleportationProvider teleportProvider = xrOrigin.GetComponentInChildren<TeleportationProvider>(true);

            FixControllerTeleportInteractor(
                xrOrigin.transform.Find("Camera Offset/Left Controller"),
                interactionManager,
                teleportMask);

            FixControllerTeleportInteractor(
                xrOrigin.transform.Find("Camera Offset/Right Controller"),
                interactionManager,
                teleportMask);

            if (hologramsRoot != null)
            {
                TeleportationAnchor[] anchors = hologramsRoot.GetComponentsInChildren<TeleportationAnchor>(true);
                for (int i = 0; i < anchors.Length; i++)
                {
                    TeleportationAnchor anchor = anchors[i];
                    anchor.interactionManager = interactionManager;
                    anchor.teleportationProvider = teleportProvider;
                    anchor.interactionLayers = teleportMask;
                    anchor.matchOrientation = MatchOrientation.WorldSpaceUp;
                    anchor.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
                    anchor.colliders.Clear();
                    Collider col = anchor.GetComponent<Collider>();
                    if (col != null) anchor.colliders.Add(col);
                    EditorUtility.SetDirty(anchor);
                }
            }

            groundTeleportArea = null;
            Transform groundMesh = siteRoot.transform.Find("G_0_Environment/ground/Mesh51");
            if (groundMesh != null)
            {
                groundTeleportArea = groundMesh.GetComponent<TeleportationArea>() ?? groundMesh.gameObject.AddComponent<TeleportationArea>();
                groundTeleportArea.interactionManager = interactionManager;
                groundTeleportArea.teleportationProvider = teleportProvider;
                groundTeleportArea.interactionLayers = teleportMask;
                groundTeleportArea.matchOrientation = MatchOrientation.WorldSpaceUp;
                groundTeleportArea.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
                groundTeleportArea.colliders.Clear();
                Collider meshCol = groundMesh.GetComponent<Collider>();
                if (meshCol != null) groundTeleportArea.colliders.Add(meshCol);
                groundTeleportArea.enabled = false;
                EditorUtility.SetDirty(groundTeleportArea);
            }
        }

        private static void FixControllerTeleportInteractor(
            Transform controllerTransform,
            XRInteractionManager interactionManager,
            InteractionLayerMask teleportMask)
        {
            if (controllerTransform == null) return;

            Transform teleportInteractorGo = controllerTransform.Find("Teleport Interactor");
            if (teleportInteractorGo == null) return;

            XRRayInteractor ray = teleportInteractorGo.GetComponent<XRRayInteractor>();
            if (ray == null) return;

            ray.interactionManager = interactionManager;
            ray.interactionLayers = teleportMask;
            ray.raycastTriggerInteraction = QueryTriggerInteraction.Collide;
            ray.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.State;

            Object teleportModeActionRef = null;
            foreach (Behaviour b in controllerTransform.GetComponents<Behaviour>())
            {
                if (b != null && b.GetType().Name == "ControllerInputActionManager")
                {
                    SerializedObject camSo = new SerializedObject(b);
                    SerializedProperty modeProp = camSo.FindProperty("m_TeleportMode");
                    if (modeProp != null)
                    {
                        teleportModeActionRef = modeProp.objectReferenceValue;
                    }
                    break;
                }
            }

            if (teleportModeActionRef != null)
            {
                SerializedObject raySo = new SerializedObject(ray);
                SerializedProperty selectInputProp = raySo.FindProperty("m_SelectInput");
                if (selectInputProp != null)
                {
                    SerializedProperty modeEnum = selectInputProp.FindPropertyRelative("m_InputSourceMode");
                    SerializedProperty performedRef = selectInputProp.FindPropertyRelative("m_InputActionReferencePerformed");
                    SerializedProperty valueRef = selectInputProp.FindPropertyRelative("m_InputActionReferenceValue");

                    if (modeEnum != null)
                    {
                        int refModeIndex = Array.IndexOf(modeEnum.enumNames, "InputActionReference");
                        modeEnum.enumValueIndex = refModeIndex >= 0 ? refModeIndex : 2;
                    }

                    if (performedRef != null) performedRef.objectReferenceValue = teleportModeActionRef;
                    if (valueRef != null) valueRef.objectReferenceValue = teleportModeActionRef;

                    raySo.ApplyModifiedPropertiesWithoutUndo();
                    Debug.Log($"[HmdSceneCompleter] Bound {controllerTransform.name}/Teleport Interactor SelectInput to {teleportModeActionRef.name} (mode={modeEnum?.enumNames[modeEnum.enumValueIndex]}).");
                }
            }

            EditorUtility.SetDirty(ray);
        }

        private static void BuildWorldSpaceCanvas(
            GameObject siteRoot,
            GameObject xrOrigin,
            GameObject hologramsRoot,
            ParadataLayerConfig paradataConfig,
            InstructionContentConfig instructionConfig,
            TeleportationArea groundTeleportArea)
        {
            DestroyExistingRoot("Canvas");

            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            Sprite eyeOpenSprite = LoadSprite(EyeOpenPath);
            Sprite eyeClosedSprite = LoadSprite(EyeClosedPath);
            Sprite questLeftSprite = LoadSprite(QuestLeftIconPath);
            Sprite questRightSprite = LoadSprite(QuestRightIconPath);
            Sprite hologramSprite = LoadSprite(HologramIconPath);

            int uiLayer = LayerMask.NameToLayer("UI");
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster));

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = xrOrigin.GetComponentInChildren<Camera>(true);

            RectTransform canvasRect = canvasGo.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1280f, 720f);
            canvasRect.localScale = new Vector3(0.0014f, 0.0014f, 0.0014f);
            canvasRect.position = xrOrigin.transform.position + (xrOrigin.transform.forward * 1.7f) + new Vector3(0f, 1.65f, 0f);
            canvasRect.rotation = xrOrigin.transform.rotation;

            HeadLockedCanvas headLocked = canvasGo.AddComponent<HeadLockedCanvas>();
            SetFloatValue(headLocked, "targetDistance", 1.7f);
            SetFloatValue(headLocked, "verticalOffset", -0.05f);

            GameObject layerBar = BuildLayerSwitcherBar(
                canvasGo.transform,
                paradataConfig,
                uiSprite,
                eyeOpenSprite,
                out Button[] layerButtons,
                out Image[] layerBgs,
                out TMP_Text[] layerTexts,
                out Image[] eyeIcons);

            GameObject instructionScreen = BuildInstructionScreen(
                canvasGo.transform,
                bgSprite,
                uiSprite,
                eyeOpenSprite,
                questLeftSprite,
                questRightSprite,
                hologramSprite,
                paradataConfig,
                instructionConfig,
                xrOrigin);

            GameObject completionScreen = BuildCompletionScreen(
                canvasGo.transform,
                bgSprite,
                uiSprite,
                out Transform compRestartBtn,
                out Transform compFreeRoamBtn);

            GameObject pauseScreen = BuildPauseScreen(
                canvasGo.transform,
                uiSprite,
                out Transform pauseResumeBtn,
                out Transform pauseRestartBtn,
                out Transform pauseQuitBtn);

            BuildPauseManager(
                canvasGo.transform,
                pauseScreen,
                pauseResumeBtn,
                pauseRestartBtn,
                pauseQuitBtn,
                instructionScreen,
                completionScreen,
                xrOrigin);

            ParadataLayerSwitcher layerSwitcher = canvasGo.AddComponent<ParadataLayerSwitcher>();
            WireLayerSwitcher(
                layerSwitcher,
                paradataConfig,
                siteRoot.transform,
                layerBar,
                layerButtons,
                layerBgs,
                layerTexts,
                eyeIcons,
                eyeOpenSprite,
                eyeClosedSprite,
                instructionScreen,
                completionScreen,
                pauseScreen);

            if (hologramsRoot != null && hologramsRoot.TryGetComponent(out WaypointSequenceController tourController))
            {
                SetObjectRef(tourController, "completionScreen", completionScreen);
                SetObjectRef(tourController, "restartButton", compRestartBtn);
                SetObjectRef(tourController, "freeRoamButton", compFreeRoamBtn);
                SetObjectRef(tourController, "playerObject", xrOrigin);
                if (groundTeleportArea != null)
                {
                    SetObjectArray(tourController, "freeRoamBehaviours", new Object[] { groundTeleportArea });
                }

                EditorUtility.SetDirty(tourController);
            }

            SetLayerRecursive(canvasGo, uiLayer);
        }

        private static GameObject BuildLayerSwitcherBar(
            Transform parent,
            ParadataLayerConfig config,
            Sprite uiSprite,
            Sprite eyeOpenSprite,
            out Button[] buttons,
            out Image[] backgrounds,
            out TMP_Text[] texts,
            out Image[] eyeIcons)
        {
            GameObject bar = CreateUiObject("LayerSwitcherBar", parent);
            RectTransform barRect = bar.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0.5f, 0.96f);
            barRect.anchorMax = new Vector2(0.5f, 0.96f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.anchoredPosition = Vector2.zero;
            barRect.sizeDelta = new Vector2(820f, 54f);

            HorizontalLayoutGroup layout = bar.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 14f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            int count = config.layers.Count;
            buttons = new Button[count];
            backgrounds = new Image[count];
            texts = new TMP_Text[count];
            eyeIcons = new Image[count];

            string[] buttonNames =
            {
                "ButtonLayer1Extant",
                "ButtonLayer2Documented",
                "ButtonLayer3Probable",
                "ButtonLayer4Hypothetical"
            };

            for (int i = 0; i < count; i++)
            {
                string objName = i < buttonNames.Length ? buttonNames[i] : $"ButtonLayer{i + 1}";
                CreateLayerPill(
                    bar.transform,
                    objName,
                    config.layers[i].displayLabel,
                    uiSprite,
                    eyeOpenSprite,
                    interactive: true,
                    out buttons[i],
                    out backgrounds[i],
                    out eyeIcons[i],
                    out texts[i]);
            }

            return bar;
        }

        private static GameObject CreateLayerPill(
            Transform parent,
            string name,
            string label,
            Sprite uiSprite,
            Sprite eyeSprite,
            bool interactive,
            out Button button,
            out Image bgImage,
            out Image eyeImage,
            out TMP_Text labelText)
        {
            GameObject pill = CreateUiObject(name, parent);
            bgImage = pill.AddComponent<Image>();
            bgImage.sprite = uiSprite;
            bgImage.type = Image.Type.Sliced;
            bgImage.color = ActiveLayerGreen;
            bgImage.raycastTarget = interactive;

            if (interactive)
            {
                button = pill.AddComponent<Button>();
                button.targetGraphic = bgImage;
            }
            else
            {
                button = null;
            }

            GameObject eyeGo = CreateUiObject("EyeIcon", pill.transform);
            RectTransform eyeRect = eyeGo.GetComponent<RectTransform>();
            eyeRect.anchorMin = new Vector2(0f, 0.5f);
            eyeRect.anchorMax = new Vector2(0f, 0.5f);
            eyeRect.pivot = new Vector2(0f, 0.5f);
            eyeRect.anchoredPosition = new Vector2(12f, 0f);
            eyeRect.sizeDelta = new Vector2(28f, 28f);
            eyeImage = eyeGo.AddComponent<Image>();
            eyeImage.sprite = eyeSprite;
            eyeImage.preserveAspect = true;
            eyeImage.color = Color.white;
            eyeImage.raycastTarget = false;

            GameObject labelGo = CreateUiObject("Label", pill.transform);
            RectTransform labelRect = labelGo.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = new Vector2(17f, 0f);
            labelRect.sizeDelta = new Vector2(-54f, -8f);

            TextMeshProUGUI tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 17f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Geometry;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            labelText = tmp;

            return pill;
        }

        private static GameObject BuildInstructionScreen(
            Transform parent,
            Sprite bgSprite,
            Sprite uiSprite,
            Sprite eyeOpenSprite,
            Sprite questLeftSprite,
            Sprite questRightSprite,
            Sprite hologramSprite,
            ParadataLayerConfig paradataConfig,
            InstructionContentConfig instructionConfig,
            GameObject xrOrigin)
        {
            GameObject screen = CreateUiObject("InstructionScreen", parent);
            RectTransform screenRect = screen.GetComponent<RectTransform>();
            screenRect.anchorMin = Vector2.zero;
            screenRect.anchorMax = Vector2.one;
            screenRect.anchoredPosition = Vector2.zero;
            screenRect.sizeDelta = new Vector2(-200f, -200f);

            Image bg = screen.AddComponent<Image>();
            bg.sprite = bgSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ModalOverlayBg;
            bg.raycastTarget = true;

            GameObject page1 = CreateUiObject("Page1Controls", screen.transform);
            StretchFull(page1.GetComponent<RectTransform>());
            TMP_Text text1 = CreateCenteredText(
                page1.transform,
                "InstructionText1",
                "Welcome to the Historical Site Walkthrough\n\n" +
                "\u2022 Left Stick<pos=260>: Move Forward, Back, Left, Right\n" +
                "\u2022 Right Stick<pos=260>: Smooth Rotate Left / Right\n" +
                "\u2022 A / X Button<pos=260>: Hold to Aim & Release to Teleport\n" +
                "\u2022 Menu / B / Y<pos=260>: Open Pause Menu",
                new Vector2(0f, 110f),
                new Vector2(850f, 260f),
                28f,
                FontStyles.Bold,
                HorizontalAlignmentOptions.Left);

            CreateCenteredIcon(page1.transform, "InstructionQuestLeft", questLeftSprite, new Vector2(-150f, -80f), new Vector2(220f, 200f));
            CreateCenteredIcon(page1.transform, "InstructionQuestRight", questRightSprite, new Vector2(150f, -80f), new Vector2(220f, 200f));

            GameObject page2 = CreateUiObject("Page2Objective", screen.transform);
            StretchFull(page2.GetComponent<RectTransform>());
            CreateCenteredText(
                page2.transform,
                "InstructionText2",
                "Navigation Objective\n\n" +
                "\u2022 Follow the floating blue holograms in sequence.\n" +
                "\u2022 Walk or teleport directly into a hologram.\n" +
                "\u2022 When collided, it reveals the next location.\n" +
                "\u2022 Do not forget to look around.",
                new Vector2(0f, 110f),
                new Vector2(850f, 260f),
                28f,
                FontStyles.Bold,
                HorizontalAlignmentOptions.Left);
            CreateCenteredIcon(page2.transform, "InstructionHologram", hologramSprite, new Vector2(0f, -80f), new Vector2(260f, 180f));

            GameObject page3 = CreateUiObject("Page3Layers", screen.transform);
            StretchFull(page3.GetComponent<RectTransform>());
            TMP_Text text3 = CreateCenteredText(
                page3.transform,
                "InstructionText3",
                "Historical Reconstruction Layers\n\n" +
                "\u2022 Left / Right Grip<pos=280>: Hide (-1) / Show (+1) Layer\n" +
                "\u2022 Point & Trigger<pos=280>: Toggle Any Layer on Top Bar\n" +
                "\u2022 Layer 1 & 2<pos=280>: Extant Ruins & Documented Data\n" +
                "\u2022 Layer 3 & 4<pos=280>: Probable & Hypothetical Parts",
                new Vector2(0f, 128f),
                new Vector2(860f, 180f),
                24f,
                FontStyles.Bold,
                HorizontalAlignmentOptions.Left);

            GameObject previewBar = CreateUiObject("InstructionLayers", page3.transform);
            RectTransform previewRect = previewBar.GetComponent<RectTransform>();
            SetCenteredBox(previewRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(880f, 54f));
            previewRect.localScale = new Vector3(0.86f, 0.86f, 1f);
            HorizontalLayoutGroup previewLayout = previewBar.AddComponent<HorizontalLayoutGroup>();
            previewLayout.childAlignment = TextAnchor.MiddleCenter;
            previewLayout.spacing = 14f;
            previewLayout.childControlWidth = true;
            previewLayout.childControlHeight = true;
            previewLayout.childForceExpandWidth = true;
            previewLayout.childForceExpandHeight = true;

            for (int i = 0; i < paradataConfig.layers.Count; i++)
            {
                CreateLayerPill(
                    previewBar.transform,
                    $"PreviewLayer{i + 1}",
                    paradataConfig.layers[i].displayLabel,
                    uiSprite,
                    eyeOpenSprite,
                    interactive: false,
                    out _,
                    out _,
                    out _,
                    out _);
            }

            page2.SetActive(false);
            page3.SetActive(false);

            TMP_Text footer = CreateCenteredText(
                screen.transform,
                "FooterPageIndicator",
                "Press A / X to Continue",
                new Vector2(0f, -182f),
                new Vector2(600f, 70f),
                24f,
                FontStyles.Normal,
                HorizontalAlignmentOptions.Center);

            InstructionScreenController controller = screen.AddComponent<InstructionScreenController>();
            SetObjectRef(controller, "contentConfig", instructionConfig);
            SetObjectArray(controller, "pages", new Object[] { page1, page2, page3 });
            SetObjectRef(controller, "layerInstructionPage", page3);
            SetObjectRef(controller, "pageIndicatorText", footer);
            SetObjectRef(controller, "controlsInstructionText", text1);
            SetObjectRef(controller, "layersInstructionText", text3);
            SetObjectRef(controller, "playerObject", xrOrigin);

            return screen;
        }

        private static GameObject BuildCompletionScreen(
            Transform parent,
            Sprite bgSprite,
            Sprite uiSprite,
            out Transform restartButton,
            out Transform freeRoamButton)
        {
            GameObject screen = CreateUiObject("CompletionScreen", parent);
            RectTransform rect = screen.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(-200f, -200f);

            Image bg = screen.AddComponent<Image>();
            bg.sprite = bgSprite;
            bg.type = Image.Type.Sliced;
            bg.color = ModalOverlayBg;
            bg.raycastTarget = true;

            GameObject page = CreateUiObject("PageCompletion", screen.transform);
            StretchFull(page.GetComponent<RectTransform>());

            CreateCenteredText(
                page.transform,
                "CompletionText",
                "Congratulations!\nYou have finished the tour!\n\n\nChoose an option below to continue:",
                new Vector2(0f, 70f),
                new Vector2(850f, 220f),
                28f,
                FontStyles.Bold,
                HorizontalAlignmentOptions.Center);

            restartButton = CreateLightActionButton(page.transform, "ButtonRestart", "Restart Tour", uiSprite, new Vector2(-140f, -90f), new Vector2(220f, 55f), 20f);
            freeRoamButton = CreateLightActionButton(page.transform, "ButtonFreeRoam", "Free Roam", uiSprite, new Vector2(140f, -90f), new Vector2(220f, 55f), 20f);

            screen.SetActive(false);
            return screen;
        }

        private static GameObject BuildPauseScreen(
            Transform parent,
            Sprite uiSprite,
            out Transform resumeButton,
            out Transform restartButton,
            out Transform quitButton)
        {
            GameObject screen = CreateUiObject("PauseScreen", parent);
            StretchFull(screen.GetComponent<RectTransform>());

            GameObject bgGo = CreateUiObject("Background", screen.transform);
            StretchFull(bgGo.GetComponent<RectTransform>());
            Image bg = bgGo.AddComponent<Image>();
            bg.color = PauseOverlayBg;
            bg.raycastTarget = true;

            CreateCenteredText(
                screen.transform,
                "Title",
                "Walkthrough Paused",
                new Vector2(0f, 110f),
                new Vector2(500f, 80f),
                32f,
                FontStyles.Normal,
                HorizontalAlignmentOptions.Center);

            resumeButton = CreateLightActionButton(screen.transform, "ButtonResume", "Resume", uiSprite, new Vector2(0f, 30f), new Vector2(220f, 50f), 24f);
            restartButton = CreateLightActionButton(screen.transform, "ButtonRestart", "Restart", uiSprite, new Vector2(0f, -35f), new Vector2(220f, 50f), 24f);
            quitButton = CreateLightActionButton(screen.transform, "ButtonQuit", "Quit", uiSprite, new Vector2(0f, -100f), new Vector2(220f, 50f), 24f);

            screen.SetActive(false);
            return screen;
        }

        private static void BuildPauseManager(
            Transform parent,
            GameObject pauseScreen,
            Transform resumeButton,
            Transform restartButton,
            Transform quitButton,
            GameObject instructionScreen,
            GameObject completionScreen,
            GameObject xrOrigin)
        {
            GameObject managerGo = CreateUiObject("PauseManager", parent);
            SetCenteredBox(managerGo.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 100f));

            PauseMenuController controller = managerGo.AddComponent<PauseMenuController>();
            SetObjectRef(controller, "pauseMenu", pauseScreen);
            SetObjectRef(controller, "resumeButton", resumeButton);
            SetObjectRef(controller, "restartButton", restartButton);
            SetObjectRef(controller, "quitButton", quitButton);
            SetObjectRef(controller, "instructionScreen", instructionScreen);
            SetObjectRef(controller, "completionScreen", completionScreen);
            SetObjectRef(controller, "playerObject", xrOrigin);
        }

        private static void WireLayerSwitcher(
            ParadataLayerSwitcher switcher,
            ParadataLayerConfig config,
            Transform siteRoot,
            GameObject layerBar,
            Button[] buttons,
            Image[] backgrounds,
            TMP_Text[] texts,
            Image[] eyeIcons,
            Sprite eyeOpen,
            Sprite eyeClosed,
            GameObject instructionScreen,
            GameObject completionScreen,
            GameObject pauseScreen)
        {
            GameObject[] resolvedGroups = new GameObject[config.layers.Count];
            for (int i = 0; i < config.layers.Count; i++)
            {
                Transform child = siteRoot.Find(config.layers[i].hierarchyNodeName);
                if (child != null) resolvedGroups[i] = child.gameObject;
            }

            SetObjectRef(switcher, "layerConfig", config);
            SetObjectRef(switcher, "layeredModelRoot", siteRoot);
            SetObjectArray(switcher, "layerGroups", resolvedGroups);
            SetObjectRef(switcher, "layerBarContainer", layerBar);
            SetObjectArray(switcher, "layerButtons", buttons);
            SetObjectArray(switcher, "layerBackgrounds", backgrounds);
            SetObjectArray(switcher, "layerTexts", texts);
            SetObjectArray(switcher, "eyeIcons", eyeIcons);
            SetObjectRef(switcher, "eyeOpenSprite", eyeOpen);
            SetObjectRef(switcher, "eyeClosedSprite", eyeClosed);
            SetObjectRef(switcher, "instructionScreen", instructionScreen);
            SetObjectRef(switcher, "completionScreen", completionScreen);
            SetObjectRef(switcher, "pauseMenu", pauseScreen);
        }

        private static void DisableChildByPath(Transform root, string path)
        {
            Transform child = root.Find(path);
            if (child != null)
            {
                child.gameObject.SetActive(false);
                EditorUtility.SetDirty(child.gameObject);
            }
        }

        private static void DisableControllerVisualShadows(Transform visualRoot)
        {
            if (visualRoot == null) return;
            foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                EditorUtility.SetDirty(r);
            }
        }

        private static Transform CreateLightActionButton(
            Transform parent,
            string name,
            string label,
            Sprite uiSprite,
            Vector2 anchoredPos,
            Vector2 size,
            float fontSize)
        {
            GameObject go = CreateUiObject(name, parent);
            SetCenteredBox(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), anchoredPos, size);
            Image img = go.AddComponent<Image>();
            img.sprite = uiSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text txt = CreateStretchLabel(go.transform, "Text (TMP)", label, fontSize, FontStyles.Normal, DarkButtonTextColor, false);
            SerializedObject txtSo = new SerializedObject(txt);
            SerializedProperty color32Prop = txtSo.FindProperty("m_fontColor32");
            if (color32Prop != null)
            {
                color32Prop.colorValue = DarkButtonTextColor;
                txtSo.ApplyModifiedPropertiesWithoutUndo();
            }

            return go.transform;
        }

        private static TMP_Text CreateCenteredText(
            Transform parent,
            string name,
            string text,
            Vector2 anchoredPos,
            Vector2 size,
            float fontSize,
            FontStyles style,
            HorizontalAlignmentOptions horizontalAlign)
        {
            GameObject go = CreateUiObject(name, parent);
            SetCenteredBox(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), anchoredPos, size);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = Color.white;
            tmp.horizontalAlignment = horizontalAlign;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateCenteredIcon(
            Transform parent,
            string name,
            Sprite sprite,
            Vector2 anchoredPos,
            Vector2 size)
        {
            GameObject go = CreateUiObject(name, parent);
            SetCenteredBox(go.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), anchoredPos, size);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return go;
        }

        private static TMP_Text CreateStretchLabel(
            Transform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            bool raycastTarget)
        {
            GameObject go = CreateUiObject(name, parent);
            StretchFull(go.GetComponent<RectTransform>());
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = raycastTarget;
            return tmp;
        }

        private static GameObject CreateUiObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void SetCenteredBox(RectTransform rect, Vector2 anchor, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
        }

        private static Sprite LoadSprite(string assetPath)
        {
            Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (direct != null) return direct;

            return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
        }

        private static void DestroyExistingRoot(string rootName)
        {
            GameObject existing = GameObject.Find(rootName);
            if (existing != null && existing.transform.parent == null)
            {
                Object.DestroyImmediate(existing);
            }
        }

        private static void SetLayerRecursive(GameObject root, int layer)
        {
            if (layer < 0) return;
            root.layer = layer;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                SetLayerRecursive(root.transform.GetChild(i).gameObject, layer);
            }
        }

        private static void SetObjectRef(Object target, string propertyName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetObjectArray(Object target, string propertyName, Object[] values)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null && prop.isArray)
            {
                prop.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetFloatValue(Object target, string propertyName, float value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.floatValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
