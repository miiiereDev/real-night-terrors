using RealNightTerrors.Core;
using RealNightTerrors.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Idempotent Editor tool that builds ScreenFader_Canvas and EndScreen_Canvas (Win + Lose)
    /// inside SampleScene, and generates Assets/Scenes/MainMenu.unity with Play and How to Play.
    /// </summary>
    public static class MenuSetupTool
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string NightSkyboxPath = "Assets/AllSkyFree/Night MoonBurst/AllSky_Night_MoonBurst Equirect.mat";

        [MenuItem("Tools/Real Night Terrors/4 - Build Menus, Fader & End Screens")]
        public static void BuildMenusAndEndScreens()
        {
            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            if (gameManager == null)
            {
                Debug.LogError("[MenuSetupTool] Open SampleScene.unity (with GameManager) before running this tool.");
                return;
            }

            Scene sampleScene = SceneManager.GetActiveScene();

            ScreenFader screenFader = BuildScreenFaderCanvas();
            BuildEndScreenCanvas(gameManager);
            CleanupFallbackLosePanel();

            SerializedObject gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("screenFader").objectReferenceValue = screenFader;
            gmSo.FindProperty("loseFallbackPanel").objectReferenceValue = null;
            gmSo.FindProperty("loseFallbackReasonText").objectReferenceValue = null;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            BuildMainMenuScene(sampleScene);
            BuildSettingsSetupTool.SyncBuildSettings(true);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(sampleScene);

            Debug.Log("[MenuSetupTool] ScreenFader, EndScreen_Canvas (Win/Lose), and Assets/Scenes/MainMenu.unity built. Press Ctrl+S to save SampleScene.");
        }

        [MenuItem("Tools/Real Night Terrors/9 - Add MainMenu Background Slot")]
        public static void AddMainMenuBackgroundSlotMenu()
        {
            if (AssetDatabase.AssetPathToGUID(MainMenuScenePath) == string.Empty)
            {
                Debug.LogError("[MenuSetupTool] Assets/Scenes/MainMenu.unity not found. Run '4 - Build Menus, Fader & End Screens' first.");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            bool alreadyInMainMenu = activeScene.path == MainMenuScenePath;
            Scene menuScene = alreadyInMainMenu
                ? activeScene
                : EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);

            GameObject canvasObj = null;
            foreach (GameObject root in menuScene.GetRootGameObjects())
            {
                if (root.name == "MainMenu_Canvas")
                {
                    canvasObj = root;
                    break;
                }
            }

            if (canvasObj == null)
            {
                Debug.LogError("[MenuSetupTool] Could not find MainMenu_Canvas in MainMenu.unity.");
                if (!alreadyInMainMenu)
                {
                    EditorSceneManager.CloseScene(menuScene, true);
                    SceneManager.SetActiveScene(activeScene);
                }
                return;
            }

            EnsureMainMenuBackgroundImage(canvasObj.transform);

            if (alreadyInMainMenu)
            {
                EditorSceneManager.MarkSceneDirty(menuScene);
                Debug.Log("[MenuSetupTool] Added MainMenu_BackgroundImage inside MainMenu_Canvas. Select it and drop any Sprite (2D and UI) into Image -> Source Image, then Ctrl+S.");
            }
            else
            {
                EditorSceneManager.SaveScene(menuScene);
                EditorSceneManager.CloseScene(menuScene, true);
                SceneManager.SetActiveScene(activeScene);
                Debug.Log("[MenuSetupTool] Added and saved MainMenu_BackgroundImage in MainMenu.unity. Open MainMenu.unity -> MainMenu_Canvas/MainMenu_BackgroundImage to drop in a custom Sprite.");
            }
        }

        private static ScreenFader BuildScreenFaderCanvas()
        {
            Transform uiRoot = GetOrCreateUIRoot();
            Transform existing = uiRoot.Find("ScreenFader_Canvas");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject canvasObj = CreateCanvas("ScreenFader_Canvas", uiRoot, sortingOrder: 50);

            GameObject fadeImgObj = CreateUIObject("FadeOverlay", canvasObj.transform);
            Stretch(fadeImgObj.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            fadeImgObj.AddComponent<Image>().color = Color.black;
            CanvasGroup cg = fadeImgObj.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;

            GameObject narrationBox = CreateUIObject("NarrationContainer", fadeImgObj.transform);
            RectTransform narRect = narrationBox.GetComponent<RectTransform>();
            narRect.anchorMin = new Vector2(0.5f, 0.5f);
            narRect.anchorMax = new Vector2(0.5f, 0.5f);
            narRect.sizeDelta = new Vector2(1060f, 260f);

            TMP_Text narrationText = CreateTMPText("NarrationText", narrationBox.transform, string.Empty, 28f, FontStyles.Normal, Color.white);
            Stretch(narrationText.rectTransform, 30f, 60f, 30f, 20f);
            narrationText.alignment = TextAlignmentOptions.Center;
            narrationText.textWrappingMode = TextWrappingModes.Normal;

            TMP_Text continueText = CreateTMPText("NarrationContinueText", narrationBox.transform, "Click or press Space to continue", 16f, FontStyles.Italic, new Color(0.72f, 0.78f, 0.86f, 1f));
            RectTransform contRect = continueText.rectTransform;
            contRect.anchorMin = new Vector2(0.5f, 0f);
            contRect.anchorMax = new Vector2(0.5f, 0f);
            contRect.pivot = new Vector2(0.5f, 0f);
            contRect.anchoredPosition = new Vector2(0f, 12f);
            contRect.sizeDelta = new Vector2(520f, 32f);
            continueText.alignment = TextAlignmentOptions.Center;

            narrationBox.SetActive(false);

            ScreenFader fader = canvasObj.AddComponent<ScreenFader>();
            SerializedObject fSo = new SerializedObject(fader);
            fSo.FindProperty("fadeCanvasGroup").objectReferenceValue = cg;
            fSo.FindProperty("narrationContainer").objectReferenceValue = narrationBox;
            fSo.FindProperty("narrationText").objectReferenceValue = narrationText;
            fSo.FindProperty("narrationContinueText").objectReferenceValue = continueText;
            fSo.ApplyModifiedPropertiesWithoutUndo();

            return fader;
        }

        private static void BuildEndScreenCanvas(GameManager gameManager)
        {
            Transform uiRoot = GetOrCreateUIRoot();
            Transform existing = uiRoot.Find("EndScreen_Canvas");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject canvasObj = CreateCanvas("EndScreen_Canvas", uiRoot, sortingOrder: 40);

            // WIN PANEL
            GameObject winPanel = CreateUIObject("WinPanel", canvasObj.transform);
            Stretch(winPanel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            winPanel.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.90f);

            GameObject winCard = CreateCard("WinCard", winPanel.transform, new Vector2(860f, 640f), new Color(0.07f, 0.10f, 0.16f, 0.98f));

            TMP_Text winTitle = CreateTMPText("WinTitle", winCard.transform, "YOU MADE IT HOME SAFELY", 34f, FontStyles.Bold, new Color(0.28f, 0.86f, 0.56f, 1f));
            SetTopAnchored(winTitle.rectTransform, -32f, 760f, 46f);
            winTitle.alignment = TextAlignmentOptions.Center;

            TMP_Text winSub = CreateTMPText(
                "WinSubtitle",
                winCard.transform,
                "You trusted your instincts, sought help in a well-lit public place, and reached safety.",
                19f,
                FontStyles.Normal,
                new Color(0.88f, 0.92f, 0.96f, 1f));
            SetTopAnchored(winSub.rectTransform, -88f, 760f, 52f);
            winSub.alignment = TextAlignmentOptions.Center;
            winSub.textWrappingMode = TextWrappingModes.Normal;

            GameObject tipsBox = CreateUIObject("SafetyTipsBox", winCard.transform);
            RectTransform tipsRect = tipsBox.GetComponent<RectTransform>();
            tipsRect.anchorMin = new Vector2(0.5f, 1f);
            tipsRect.anchorMax = new Vector2(0.5f, 1f);
            tipsRect.pivot = new Vector2(0.5f, 1f);
            tipsRect.anchoredPosition = new Vector2(0f, -156f);
            tipsRect.sizeDelta = new Vector2(760f, 340f);
            tipsBox.AddComponent<Image>().color = new Color(0.10f, 0.14f, 0.22f, 1f);

            TMP_Text tipsHeader = CreateTMPText("TipsHeader", tipsBox.transform, "WOMEN'S NIGHT-SAFETY TAKEAWAYS", 18f, FontStyles.Bold, new Color(1.0f, 0.78f, 0.34f, 1f));
            SetTopAnchored(tipsHeader.rectTransform, -18f, 700f, 28f);
            tipsHeader.alignment = TextAlignmentOptions.MidlineLeft;

            const string winTipsCopy =
                "• <b>Trust your instincts:</b> If someone's pace mirrors yours, test by crossing the street.\n\n" +
                "• <b>Do not lead a follower home:</b> Head toward a well-lit, populated public business instead.\n\n" +
                "• <b>Use the Signal for Help:</b> Palm out, tuck thumb in, close four fingers over thumb.\n\n" +
                "• <b>Share your live location:</b> Keep trusted friends updated with your real-time route.\n\n" +
                "• <b>Contact emergency services:</b> Ask bystanders or staff to stay with you until police arrive.";

            TMP_Text tipsBody = CreateTMPText("TipsBody", tipsBox.transform, winTipsCopy, 17f, FontStyles.Normal, new Color(0.92f, 0.94f, 0.98f, 1f));
            Stretch(tipsBody.rectTransform, 28f, 20f, 28f, 56f);
            tipsBody.alignment = TextAlignmentOptions.TopLeft;
            tipsBody.textWrappingMode = TextWrappingModes.Normal;

            Button winPlayAgain = CreateCenteredButton("WinPlayAgainButton", winCard.transform, "Play Again", new Vector2(230f, 56f), new Vector2(-135f, -248f), new Color(0.14f, 0.58f, 0.38f, 1f), 20f);
            Button winMainMenu = CreateCenteredButton("WinMainMenuButton", winCard.transform, "Main Menu", new Vector2(230f, 56f), new Vector2(135f, -248f), new Color(0.22f, 0.28f, 0.40f, 1f), 20f);

            // LOSE PANEL
            GameObject losePanel = CreateUIObject("LosePanel", canvasObj.transform);
            Stretch(losePanel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            losePanel.AddComponent<Image>().color = new Color(0.06f, 0.02f, 0.03f, 0.90f);

            GameObject loseCard = CreateCard("LoseCard", losePanel.transform, new Vector2(680f, 430f), new Color(0.09f, 0.09f, 0.14f, 0.98f));

            TMP_Text loseTitle = CreateTMPText("LoseTitle", loseCard.transform, "YOU DID NOT MAKE IT TO SAFETY", 30f, FontStyles.Bold, new Color(0.95f, 0.30f, 0.28f, 1f));
            SetTopAnchored(loseTitle.rectTransform, -36f, 620f, 44f);
            loseTitle.alignment = TextAlignmentOptions.Center;

            TMP_Text loseReason = CreateTMPText("LoseReasonText", loseCard.transform, "Reason placeholder.", 21f, FontStyles.Normal, Color.white);
            SetTopAnchored(loseReason.rectTransform, -104f, 580f, 92f);
            loseReason.alignment = TextAlignmentOptions.Center;
            loseReason.textWrappingMode = TextWrappingModes.Normal;

            TMP_Text loseAdvice = CreateTMPText(
                "LoseAdviceText",
                loseCard.transform,
                "Keep moving briskly (hold Shift), cross the street when suspicious, and reach the lit local store for help.",
                17f,
                FontStyles.Italic,
                new Color(0.78f, 0.84f, 0.92f, 1f));
            SetTopAnchored(loseAdvice.rectTransform, -214f, 580f, 64f);
            loseAdvice.alignment = TextAlignmentOptions.Center;
            loseAdvice.textWrappingMode = TextWrappingModes.Normal;

            Button loseRetry = CreateCenteredButton("LoseRetryButton", loseCard.transform, "Retry", new Vector2(210f, 56f), new Vector2(-125f, -142f), new Color(0.80f, 0.24f, 0.26f, 1f), 20f);
            Button loseMainMenu = CreateCenteredButton("LoseMainMenuButton", loseCard.transform, "Main Menu", new Vector2(210f, 56f), new Vector2(125f, -142f), new Color(0.22f, 0.28f, 0.40f, 1f), 20f);

            winPanel.SetActive(false);
            losePanel.SetActive(false);

            EndScreenController esc = canvasObj.AddComponent<EndScreenController>();
            SerializedObject eSo = new SerializedObject(esc);
            eSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            eSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            eSo.FindProperty("winPlayAgainButton").objectReferenceValue = winPlayAgain;
            eSo.FindProperty("winMainMenuButton").objectReferenceValue = winMainMenu;
            eSo.FindProperty("losePanel").objectReferenceValue = losePanel;
            eSo.FindProperty("loseReasonText").objectReferenceValue = loseReason;
            eSo.FindProperty("loseRetryButton").objectReferenceValue = loseRetry;
            eSo.FindProperty("loseMainMenuButton").objectReferenceValue = loseMainMenu;
            eSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CleanupFallbackLosePanel()
        {
            GameObject hud = GameObject.Find("HUD_Canvas");
            if (hud != null)
            {
                Transform oldFallback = hud.transform.Find("LoseFallbackPanel");
                if (oldFallback != null)
                {
                    Object.DestroyImmediate(oldFallback.gameObject);
                }
            }
        }

        private static void BuildMainMenuScene(Scene returnScene)
        {
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(menuScene);

            Material nightSkybox = AssetDatabase.LoadAssetAtPath<Material>(NightSkyboxPath);
            if (nightSkybox != null)
            {
                RenderSettings.skybox = nightSkybox;
            }
            RenderSettings.ambientLight = new Color(0.10f, 0.12f, 0.18f, 1f);

            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            Camera cam = camObj.AddComponent<Camera>();
            cam.clearFlags = nightSkybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.08f, 1f);
            camObj.AddComponent<AudioListener>();
            camObj.transform.rotation = Quaternion.Euler(-12f, 25f, 0f);

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            esObj.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObj = CreateCanvas("MainMenu_Canvas", null, sortingOrder: 0);
            EnsureMainMenuBackgroundImage(canvasObj.transform);

            // MAIN PANEL
            GameObject mainPanel = CreateUIObject("MainPanel", canvasObj.transform);
            Stretch(mainPanel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            mainPanel.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.62f);

            GameObject menuCard = CreateCard("MenuCard", mainPanel.transform, new Vector2(680f, 520f), new Color(0.06f, 0.08f, 0.14f, 0.94f));

            TMP_Text title = CreateTMPText("TitleText", menuCard.transform, "REAL NIGHT TERRORS", 46f, FontStyles.Bold, Color.white);
            SetTopAnchored(title.rectTransform, -48f, 620f, 60f);
            title.alignment = TextAlignmentOptions.Center;

            TMP_Text subtitle = CreateTMPText("SubtitleText", menuCard.transform, "A Women's Safety Educational Experience", 21f, FontStyles.Bold, new Color(0.95f, 0.68f, 0.28f, 1f));
            SetTopAnchored(subtitle.rectTransform, -112f, 580f, 32f);
            subtitle.alignment = TextAlignmentOptions.Center;

            TMP_Text tagline = CreateTMPText(
                "TaglineText",
                menuCard.transform,
                "Navigate a late-night walk home, recognize warning signs, and use practical personal safety strategies to reach help.",
                17f,
                FontStyles.Normal,
                new Color(0.84f, 0.88f, 0.94f, 1f));
            SetTopAnchored(tagline.rectTransform, -158f, 560f, 56f);
            tagline.alignment = TextAlignmentOptions.Center;
            tagline.textWrappingMode = TextWrappingModes.Normal;

            Button playBtn = CreateCenteredButton("PlayButton", menuCard.transform, "Play", new Vector2(300f, 58f), new Vector2(0f, -20f), new Color(0.14f, 0.56f, 0.42f, 1f), 22f);
            Button howToBtn = CreateCenteredButton("HowToPlayButton", menuCard.transform, "How to Play & Safety Tips", new Vector2(300f, 54f), new Vector2(0f, -92f), new Color(0.18f, 0.30f, 0.48f, 1f), 19f);
            Button quitBtn = CreateCenteredButton("QuitButton", menuCard.transform, "Quit", new Vector2(300f, 50f), new Vector2(0f, -162f), new Color(0.24f, 0.26f, 0.34f, 1f), 19f);

            // HOW TO PLAY PANEL
            GameObject howToPanel = CreateUIObject("HowToPlayPanel", canvasObj.transform);
            Stretch(howToPanel.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            howToPanel.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.80f);

            GameObject howToCard = CreateCard("HowToPlayCard", howToPanel.transform, new Vector2(1020f, 700f), new Color(0.06f, 0.08f, 0.14f, 0.97f));

            TMP_Text htpHeader = CreateTMPText("HeaderText", howToCard.transform, "HOW TO PLAY & NIGHT-SAFETY GUIDE", 30f, FontStyles.Bold, new Color(0.95f, 0.68f, 0.28f, 1f));
            SetTopAnchored(htpHeader.rectTransform, -30f, 940f, 44f);
            htpHeader.alignment = TextAlignmentOptions.Center;

            // Left column: Controls
            GameObject controlsCol = CreateUIObject("ControlsColumn", howToCard.transform);
            RectTransform ctrlRect = controlsCol.GetComponent<RectTransform>();
            ctrlRect.anchorMin = new Vector2(0f, 0.5f);
            ctrlRect.anchorMax = new Vector2(0f, 0.5f);
            ctrlRect.pivot = new Vector2(0f, 0.5f);
            ctrlRect.anchoredPosition = new Vector2(40f, -6f);
            ctrlRect.sizeDelta = new Vector2(400f, 460f);
            controlsCol.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.21f, 1f);

            TMP_Text ctrlTitle = CreateTMPText("ControlsTitle", controlsCol.transform, "CONTROLS", 20f, FontStyles.Bold, new Color(0.32f, 0.85f, 0.96f, 1f));
            SetTopAnchored(ctrlTitle.rectTransform, -18f, 360f, 30f);
            ctrlTitle.alignment = TextAlignmentOptions.MidlineLeft;

            const string controlsBodyCopy =
                "<b>W A S D / Arrows</b>\nMove along the street\n\n" +
                "<b>Hold Shift</b>\nWalk briskly to keep distance\n\n" +
                "<b>Mouse</b>\nLook around and watch behind you\n\n" +
                "<b>Space / Left Click</b>\nAdvance dialogue & narration\n\n" +
                "<b>Escape</b>\nUnlock cursor anytime";

            TMP_Text ctrlBody = CreateTMPText("ControlsBody", controlsCol.transform, controlsBodyCopy, 17f, FontStyles.Normal, new Color(0.92f, 0.94f, 0.98f, 1f));
            Stretch(ctrlBody.rectTransform, 24f, 20f, 24f, 62f);
            ctrlBody.alignment = TextAlignmentOptions.TopLeft;
            ctrlBody.textWrappingMode = TextWrappingModes.Normal;

            // Right column: Safety Tips
            GameObject tipsCol = CreateUIObject("SafetyTipsColumn", howToCard.transform);
            RectTransform tipsColRect = tipsCol.GetComponent<RectTransform>();
            tipsColRect.anchorMin = new Vector2(1f, 0.5f);
            tipsColRect.anchorMax = new Vector2(1f, 0.5f);
            tipsColRect.pivot = new Vector2(1f, 0.5f);
            tipsColRect.anchoredPosition = new Vector2(-40f, -6f);
            tipsColRect.sizeDelta = new Vector2(510f, 460f);
            tipsCol.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.21f, 1f);

            TMP_Text tipsColTitle = CreateTMPText("TipsTitle", tipsCol.transform, "WOMEN'S NIGHT-SAFETY TIPS", 20f, FontStyles.Bold, new Color(0.28f, 0.86f, 0.56f, 1f));
            SetTopAnchored(tipsColTitle.rectTransform, -18f, 460f, 30f);
            tipsColTitle.alignment = TextAlignmentOptions.MidlineLeft;

            const string htpTipsCopy =
                "• <b>Trust your instincts:</b> If footsteps match yours, cross the street to confirm.\n\n" +
                "• <b>Never walk straight home:</b> Avoid revealing where you live if followed.\n\n" +
                "• <b>Seek lit, populated places:</b> Approach open stores, bystanders, or security.\n\n" +
                "• <b>Four-Finger Signal for Help:</b> Palm out, thumb tucked across palm, close four fingers down.\n\n" +
                "• <b>Share live location & call 911:</b> Alert trusted friends and local police immediately.";

            TMP_Text htpTipsBody = CreateTMPText("TipsBody", tipsCol.transform, htpTipsCopy, 17f, FontStyles.Normal, new Color(0.92f, 0.94f, 0.98f, 1f));
            Stretch(htpTipsBody.rectTransform, 24f, 20f, 24f, 62f);
            htpTipsBody.alignment = TextAlignmentOptions.TopLeft;
            htpTipsBody.textWrappingMode = TextWrappingModes.Normal;

            Button backBtn = CreateCenteredButton("BackButton", howToCard.transform, "Back to Menu", new Vector2(240f, 54f), new Vector2(0f, -296f), new Color(0.22f, 0.28f, 0.40f, 1f), 20f);

            howToPanel.SetActive(false);

            MainMenuController mmc = canvasObj.AddComponent<MainMenuController>();
            SerializedObject mSo = new SerializedObject(mmc);
            mSo.FindProperty("mainPanel").objectReferenceValue = mainPanel;
            mSo.FindProperty("howToPlayPanel").objectReferenceValue = howToPanel;
            mSo.FindProperty("playButton").objectReferenceValue = playBtn;
            mSo.FindProperty("howToPlayButton").objectReferenceValue = howToBtn;
            mSo.FindProperty("backButton").objectReferenceValue = backBtn;
            mSo.FindProperty("quitButton").objectReferenceValue = quitBtn;
            mSo.FindProperty("gameSceneName").stringValue = "SampleScene";
            mSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
            EditorSceneManager.CloseScene(menuScene, true);
            SceneManager.SetActiveScene(returnScene);
        }

        private static void EnsureMainMenuBackgroundImage(Transform canvasTransform)
        {
            Transform existing = canvasTransform.Find("MainMenu_BackgroundImage");
            GameObject bgObj = existing != null ? existing.gameObject : CreateUIObject("MainMenu_BackgroundImage", canvasTransform);
            bgObj.transform.SetAsFirstSibling();

            RectTransform rect = bgObj.GetComponent<RectTransform>();
            Stretch(rect, 0f, 0f, 0f, 0f);

            Image img = bgObj.GetComponent<Image>() ?? bgObj.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = false;
            if (img.sprite == null)
            {
                img.color = new Color(1f, 1f, 1f, 0f);
            }

            if (bgObj.GetComponent<MenuBackgroundImage>() == null)
            {
                bgObj.AddComponent<MenuBackgroundImage>();
            }
        }

        private static Transform GetOrCreateUIRoot()
        {
            GameObject uiRoot = GameObject.Find("RNT_UI");
            if (uiRoot == null)
            {
                uiRoot = new GameObject("RNT_UI");
            }
            return uiRoot.transform;
        }

        private static GameObject CreateCanvas(string canvasName, Transform parent, int sortingOrder)
        {
            GameObject canvasObj = new GameObject(canvasName);
            if (parent != null)
            {
                canvasObj.transform.SetParent(parent, false);
            }
            canvasObj.layer = LayerMask.NameToLayer("UI");

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            return go;
        }

        private static GameObject CreateCard(string name, Transform parent, Vector2 size, Color bgColor)
        {
            GameObject card = CreateUIObject(name, parent);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            card.AddComponent<Image>().color = bgColor;
            return card;
        }

        private static void Stretch(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static void SetTopAnchored(RectTransform rect, float yOffset, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, yOffset);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static TMP_Text CreateTMPText(string name, Transform parent, string text, float fontSize, FontStyles style, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateCenteredButton(
            string name,
            Transform parent,
            string label,
            Vector2 size,
            Vector2 anchoredPos,
            Color bgColor,
            float fontSize)
        {
            GameObject btnObj = CreateUIObject(name, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;

            Image bg = btnObj.AddComponent<Image>();
            bg.color = bgColor;

            Button button = btnObj.AddComponent<Button>();
            button.targetGraphic = bg;

            TMP_Text btnText = CreateTMPText("Label", btnObj.transform, label, fontSize, FontStyles.Bold, Color.white);
            Stretch(btnText.rectTransform, 8f, 0f, 8f, 0f);
            btnText.alignment = TextAlignmentOptions.Center;

            return button;
        }
    }
}
