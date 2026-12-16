using System.Linq;
using KeremDuzenli.XrHistoricalSite.Runtime.Mobile;
using KeremDuzenli.XrHistoricalSite.Runtime.Paradata;
using KeremDuzenli.XrHistoricalSite.Runtime.Tour;
using KeremDuzenli.XrHistoricalSite.Runtime.UI;
using KeremDuzenli.XrHistoricalSite.Runtime.Web;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace XrHistoricalSite.HostEditor
{
    public static class WebCanvasBuilder
    {
        private const string ParadataConfigPath = "Assets/Configs/ParadataLayerConfig.asset";
        private const string InstructionConfigPath = "Assets/Configs/InstructionContentConfig.asset";
        private const string EyeOpenPath = "Assets/Images/UI_Icons/Icon_Eye_Open.png";
        private const string EyeClosedPath = "Assets/Images/UI_Icons/Icon_Eye_Closed.png";
        private const string WasdIconPath = "Assets/Images/Instructions/instruction_wasd.png";
        private const string MouseIconPath = "Assets/Images/Instructions/instruction_mouse.png";
        private const string HologramIconPath = "Assets/Images/Instructions/instruction_hologram.png";

        private static readonly Color ActiveLayerGreen = new Color(0.16f, 0.58f, 0.38f, 0.92f);
        private static readonly Color MobileButtonBg = new Color(0.18f, 0.18f, 0.18f, 0.82f);
        private static readonly Color MobilePauseBg = new Color(0.18f, 0.18f, 0.18f, 0.88f);
        private static readonly Color CrosshairGreen = new Color(0.294f, 0.673f, 0.466f, 1.0f);
        private static readonly Color ModalOverlayBg = new Color(0f, 0f, 0f, 0.784f);
        private static readonly Color PauseOverlayBg = new Color(0f, 0f, 0f, 0.706f);
        private static readonly Color DarkButtonTextColor = new Color(0.196f, 0.196f, 0.196f, 1.0f);

        [MenuItem("Tools/XR Historical Site/Setup/Build Interactive WEB Canvas (Current Scene)", false, 2002)]
        public static void BuildInCurrentScene()
        {
            GameObject siteRoot = GameObject.Find("GenericSite");
            GameObject playerObject = GameObject.Find("PlayerWeb");
            GameObject hologramsRoot = GameObject.Find("Holograms");

            if (siteRoot == null || playerObject == null)
            {
                Debug.LogError("[WebCanvasBuilder] Open Demo-Interactive-WEB first. Requires 'GenericSite' and 'PlayerWeb' in the scene.");
                return;
            }

            ParadataLayerConfig paradataConfig = AssetDatabase.LoadAssetAtPath<ParadataLayerConfig>(ParadataConfigPath);
            InstructionContentConfig instructionConfig = AssetDatabase.LoadAssetAtPath<InstructionContentConfig>(InstructionConfigPath);

            if (paradataConfig == null || instructionConfig == null)
            {
                Debug.LogError("[WebCanvasBuilder] Missing ParadataLayerConfig or InstructionContentConfig in Assets/Configs/.");
                return;
            }

            SyncInstructionConfigFormatting(instructionConfig);

            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            Sprite eyeOpenSprite = LoadSprite(EyeOpenPath);
            Sprite eyeClosedSprite = LoadSprite(EyeClosedPath);
            Sprite wasdSprite = LoadSprite(WasdIconPath);
            Sprite mouseSprite = LoadSprite(MouseIconPath);
            Sprite hologramSprite = LoadSprite(HologramIconPath);

            DestroyExistingRoot("Canvas");
            DestroyExistingRoot("WebSessionController");

            int uiLayer = LayerMask.NameToLayer("UI");
            GameObject canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            SetLayerRecursive(canvasGo, uiLayer);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = false;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1.0f;

            GameObject mobileControls = BuildMobileControls(canvasGo.transform, uiSprite, knobSprite, out Transform mobilePauseBtn);

            GameObject layerBar = BuildLayerSwitcherBar(
                canvasGo.transform,
                paradataConfig,
                uiSprite,
                eyeOpenSprite,
                out Button[] layerButtons,
                out Image[] layerBgs,
                out TMP_Text[] layerTexts,
                out Image[] eyeIcons);

            BuildCrosshair(canvasGo.transform);

            GameObject instructionScreen = BuildInstructionScreen(
                canvasGo.transform,
                bgSprite,
                uiSprite,
                eyeOpenSprite,
                wasdSprite,
                mouseSprite,
                hologramSprite,
                paradataConfig,
                instructionConfig,
                playerObject,
                out InstructionScreenController instructionController);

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
                mobileControls,
                mobilePauseBtn,
                playerObject);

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

            GameObject webControllerGo = new GameObject("WebSessionController");
            WebSessionController webController = webControllerGo.AddComponent<WebSessionController>();
            SetObjectRef(webController, "layerSwitcher", layerSwitcher);
            SetObjectRef(webController, "instructionScreen", instructionController);

            if (hologramsRoot != null && hologramsRoot.TryGetComponent(out WaypointSequenceController tourController))
            {
                SetObjectRef(tourController, "completionScreen", completionScreen);
                SetObjectRef(tourController, "restartButton", compRestartBtn);
                SetObjectRef(tourController, "freeRoamButton", compFreeRoamBtn);
                EditorUtility.SetDirty(tourController);
            }

            SetLayerRecursive(canvasGo, uiLayer);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = canvasGo;

            Debug.Log("[WebCanvasBuilder] Built and wired Demo-Interactive-WEB Canvas matching legacy layout. Press Play to test, then Ctrl+S to save.");
        }

        private static GameObject BuildMobileControls(
            Transform parent,
            Sprite uiSprite,
            Sprite knobSprite,
            out Transform mobilePauseButton)
        {
            GameObject root = CreateUiObject("MobileControls", parent);
            StretchFull(root.GetComponent<RectTransform>());

            GameObject lookZone = CreateUiObject("TouchLookZone", root.transform);
            RectTransform lookRect = lookZone.GetComponent<RectTransform>();
            lookRect.anchorMin = new Vector2(0f, 0f);
            lookRect.anchorMax = new Vector2(1f, 0.85f);
            lookRect.offsetMin = Vector2.zero;
            lookRect.offsetMax = Vector2.zero;
            Image lookImg = lookZone.AddComponent<Image>();
            lookImg.color = new Color(0f, 0f, 0f, 0f);
            lookImg.raycastTarget = true;
            MobileTouchController lookCtrl = lookZone.AddComponent<MobileTouchController>();
            SetEnumValue(lookCtrl, "controlRole", (int)MobileTouchController.ControlRole.LookZone);
            SetFloatValue(lookCtrl, "lookSensitivity", 0.12f);

            GameObject joyBase = CreateUiObject("JoystickBase", root.transform);
            RectTransform joyBaseRect = joyBase.GetComponent<RectTransform>();
            joyBaseRect.anchorMin = new Vector2(0.07f, 0.09f);
            joyBaseRect.anchorMax = new Vector2(0.07f, 0.09f);
            joyBaseRect.pivot = new Vector2(0f, 0f);
            joyBaseRect.anchoredPosition = Vector2.zero;
            joyBaseRect.sizeDelta = new Vector2(168f, 168f);
            Image joyBaseImg = joyBase.AddComponent<Image>();
            joyBaseImg.sprite = knobSprite;
            joyBaseImg.color = new Color(1f, 1f, 1f, 0.28f);
            joyBaseImg.raycastTarget = true;

            GameObject joyHandle = CreateUiObject("JoystickHandle", joyBase.transform);
            RectTransform joyHandleRect = joyHandle.GetComponent<RectTransform>();
            SetCenteredBox(joyHandleRect, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(76f, 76f));
            Image joyHandleImg = joyHandle.AddComponent<Image>();
            joyHandleImg.sprite = knobSprite;
            joyHandleImg.color = new Color(1f, 1f, 1f, 0.88f);
            joyHandleImg.raycastTarget = false;

            MobileTouchController joyCtrl = joyBase.AddComponent<MobileTouchController>();
            SetEnumValue(joyCtrl, "controlRole", (int)MobileTouchController.ControlRole.VirtualJoystick);
            SetObjectRef(joyCtrl, "baseRect", joyBaseRect);
            SetObjectRef(joyCtrl, "handleRect", joyHandleRect);
            SetFloatValue(joyCtrl, "movementRange", 66f);

            GameObject sprintGo = CreateUiObject("ButtonMobileSprint", root.transform);
            RectTransform sprintRect = sprintGo.GetComponent<RectTransform>();
            sprintRect.anchorMin = new Vector2(0.95f, 0.09f);
            sprintRect.anchorMax = new Vector2(0.95f, 0.09f);
            sprintRect.pivot = new Vector2(1f, 0f);
            sprintRect.anchoredPosition = new Vector2(-134f, 8f);
            sprintRect.sizeDelta = new Vector2(100f, 60f);
            Image sprintImg = sprintGo.AddComponent<Image>();
            sprintImg.sprite = uiSprite;
            sprintImg.type = Image.Type.Sliced;
            sprintImg.color = MobileButtonBg;
            sprintImg.raycastTarget = true;
            CreateStretchLabel(sprintGo.transform, "Label", "SPRINT", 18f, FontStyles.Bold, Color.white, false);
            MobileTouchController sprintCtrl = sprintGo.AddComponent<MobileTouchController>();
            SetEnumValue(sprintCtrl, "controlRole", (int)MobileTouchController.ControlRole.SprintToggle);
            SetObjectRef(sprintCtrl, "backgroundImage", sprintImg);

            GameObject jumpGo = CreateUiObject("ButtonMobileJump", root.transform);
            RectTransform jumpRect = jumpGo.GetComponent<RectTransform>();
            jumpRect.anchorMin = new Vector2(0.95f, 0.09f);
            jumpRect.anchorMax = new Vector2(0.95f, 0.09f);
            jumpRect.pivot = new Vector2(1f, 0f);
            jumpRect.anchoredPosition = Vector2.zero;
            jumpRect.sizeDelta = new Vector2(112f, 68f);
            Image jumpImg = jumpGo.AddComponent<Image>();
            jumpImg.sprite = uiSprite;
            jumpImg.type = Image.Type.Sliced;
            jumpImg.color = MobileButtonBg;
            jumpImg.raycastTarget = true;
            CreateStretchLabel(jumpGo.transform, "Label", "JUMP", 18f, FontStyles.Bold, Color.white, false);
            MobileTouchController jumpCtrl = jumpGo.AddComponent<MobileTouchController>();
            SetEnumValue(jumpCtrl, "controlRole", (int)MobileTouchController.ControlRole.JumpPress);
            SetObjectRef(jumpCtrl, "backgroundImage", jumpImg);

            GameObject pauseGo = CreateUiObject("ButtonMobilePause", root.transform);
            RectTransform pauseRect = pauseGo.GetComponent<RectTransform>();
            pauseRect.anchorMin = new Vector2(0.95f, 0.94f);
            pauseRect.anchorMax = new Vector2(0.95f, 0.94f);
            pauseRect.pivot = new Vector2(1f, 1f);
            pauseRect.anchoredPosition = Vector2.zero;
            pauseRect.sizeDelta = new Vector2(56f, 56f);
            Image pauseImg = pauseGo.AddComponent<Image>();
            pauseImg.sprite = uiSprite;
            pauseImg.type = Image.Type.Sliced;
            pauseImg.color = MobilePauseBg;
            pauseImg.raycastTarget = true;
            Button pauseBtn = pauseGo.AddComponent<Button>();
            pauseBtn.targetGraphic = pauseImg;
            CreateStretchLabel(pauseGo.transform, "Label", "II", 22f, FontStyles.Bold, Color.white, false);

            mobilePauseButton = pauseGo.transform;
            return root;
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
                string label = config.layers[i].displayLabel;

                CreateLayerPill(
                    bar.transform,
                    objName,
                    label,
                    uiSprite,
                    eyeOpenSprite,
                    interactive: true,
                    out Button btn,
                    out Image bg,
                    out Image eye,
                    out TMP_Text txt);

                buttons[i] = btn;
                backgrounds[i] = bg;
                eyeIcons[i] = eye;
                texts[i] = txt;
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

        private static void BuildCrosshair(Transform parent)
        {
            GameObject crosshair = CreateUiObject("Crosshair", parent);
            SetCenteredBox(crosshair.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));
            Image img = crosshair.AddComponent<Image>();
            img.color = CrosshairGreen;
            img.raycastTarget = false;
        }

        private static GameObject BuildInstructionScreen(
            Transform parent,
            Sprite bgSprite,
            Sprite uiSprite,
            Sprite eyeOpenSprite,
            Sprite wasdSprite,
            Sprite mouseSprite,
            Sprite hologramSprite,
            ParadataLayerConfig paradataConfig,
            InstructionContentConfig instructionConfig,
            GameObject playerObject,
            out InstructionScreenController controller)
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
                "\u2022 W A S D<pos=260>: Move Forward, Back, Left, Right\n" +
                "\u2022 Left Shift<pos=260>: Hold to Run / Sprint\n" +
                "\u2022 Spacebar<pos=260>: Jump\n" +
                "\u2022 Mouse<pos=260>: Look & Aim Around",
                new Vector2(0f, 110f),
                new Vector2(850f, 260f),
                28f,
                FontStyles.Bold,
                HorizontalAlignmentOptions.Left);

            GameObject wasdIcon = CreateCenteredIcon(page1.transform, "InstructionWASD", wasdSprite, new Vector2(-150f, -80f), new Vector2(220f, 200f));
            GameObject mouseIcon = CreateCenteredIcon(page1.transform, "InstructionMouse", mouseSprite, new Vector2(150f, -80f), new Vector2(220f, 120f));

            GameObject page2 = CreateUiObject("Page2Objective", screen.transform);
            StretchFull(page2.GetComponent<RectTransform>());
            CreateCenteredText(
                page2.transform,
                "InstructionText2",
                "Navigation Objective\n\n" +
                "\u2022 Follow the floating blue holograms in sequence.\n" +
                "\u2022 Walk directly into a hologram.\n" +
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
                "\u2022 1 | 2 | 3 | 4 Keys<pos=280>: Toggle Layers 1 / 2 / 3 / 4\n" +
                "\u2022 Q | E Keys<pos=280>: Hide (-1) / Show (+1) Layer\n" +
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
                "Press SPACE to Continue",
                new Vector2(0f, -182f),
                new Vector2(600f, 70f),
                24f,
                FontStyles.Normal,
                HorizontalAlignmentOptions.Center);

            controller = screen.AddComponent<InstructionScreenController>();
            SetObjectRef(controller, "contentConfig", instructionConfig);
            SetObjectArray(controller, "pages", new Object[] { page1, page2, page3 });
            SetObjectRef(controller, "layerInstructionPage", page3);
            SetObjectRef(controller, "pageIndicatorText", footer);
            SetObjectRef(controller, "controlsInstructionText", text1);
            SetObjectRef(controller, "desktopKeyboardIcon", wasdIcon);
            SetObjectRef(controller, "desktopMouseIcon", mouseIcon);
            SetObjectRef(controller, "layersInstructionText", text3);
            SetObjectRef(controller, "playerObject", playerObject);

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
            GameObject mobileControls,
            Transform mobilePauseButton,
            GameObject playerObject)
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
            SetObjectRef(controller, "mobileControlsRoot", mobileControls);
            SetObjectRef(controller, "mobilePauseButton", mobilePauseButton);
            SetObjectRef(controller, "playerObject", playerObject);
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

        private static void SyncInstructionConfigFormatting(InstructionContentConfig config)
        {
            config.siteDisplayName = "Historical Site Walkthrough";
            config.mobileControlsBody =
                "\u2022 Left Joystick<pos=260>: Move Forward, Back, Left, Right\n" +
                "\u2022 Screen Drag<pos=260>: Look & Aim Around\n" +
                "\u2022 Sprint Button<pos=260>: Toggle to Sprint\n" +
                "\u2022 Jump Button<pos=260>: Tap to Jump";
            config.mobileLayersBody =
                "Historical Reconstruction Layers\n\n" +
                "\u2022 Top Bar Buttons<pos=280>: Tap to Toggle Layers 1 / 2 / 3 / 4\n" +
                "\u2022 Layer 1 & 2<pos=280>: Extant Ruins & Documented Data\n" +
                "\u2022 Layer 3 & 4<pos=280>: Probable & Hypothetical Parts";
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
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

            CreateStretchLabel(go.transform, "Text (TMP)", label, fontSize, FontStyles.Normal, DarkButtonTextColor, false);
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

        private static void SetEnumValue(Object target, string propertyName, int enumValueIndex)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop != null)
            {
                prop.enumValueIndex = enumValueIndex;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
