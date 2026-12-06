using RealNightTerrors.Core;
using RealNightTerrors.Player;
using RealNightTerrors.Story;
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
    /// Idempotent Editor tool that builds the 4 linear StoryTriggers, Dialogue_Canvas
    /// (including the Four-Finger Signal for Help callout), and Phone_Canvas (2D interactive
    /// live location-sharing smartphone UI), then wires everything into GameManager.
    /// </summary>
    public static class UISetupTool
    {
        private const string BeaconMatPath = "Assets/Materials/TriggerBeacon.mat";

        [MenuItem("Tools/Real Night Terrors/3 - Build Story Triggers, Dialogue & Phone UI")]
        public static void BuildStoryAndUI()
        {
            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
            FollowCamera followCamera = Object.FindFirstObjectByType<FollowCamera>();

            if (gameManager == null || playerController == null || followCamera == null)
            {
                Debug.LogError("[UISetupTool] Missing GameManager, PlayerController, or FollowCamera. Please run Setup Steps 1 and 2 first.");
                return;
            }

            TagSetupTool.EnsureTags(false);
            EnsureEventSystem();

            Material beaconMat = EnsureBeaconMaterial();
            (StoryTrigger suspicionTrigger, StoryTrigger streetCrossTrigger, StoryTrigger localStoreTrigger, StoryTrigger homeTrigger)
                = BuildStoryTriggers(beaconMat);

            DialogueSystem dialogueSystem = BuildDialogueCanvas(playerController, followCamera);
            PhoneUIController phoneUI = BuildPhoneCanvas();

            GameObject storeAnchor = GameObject.Find("CamAnchor_StoreDialogue");
            GameObject policeAnchor = GameObject.Find("CamAnchor_PoliceDialogue");
            GameObject storeWoman = GameObject.Find("StoreWoman_NPC");
            GameObject policeNpc = FindObjectIncludingInactive("Police_NPC");

            SerializedObject gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("dialogueSystem").objectReferenceValue = dialogueSystem;
            gmSo.FindProperty("phoneUIController").objectReferenceValue = phoneUI;
            gmSo.FindProperty("storeDialogueCamAnchor").objectReferenceValue = storeAnchor != null ? storeAnchor.transform : null;
            gmSo.FindProperty("policeDialogueCamAnchor").objectReferenceValue = policeAnchor != null ? policeAnchor.transform : null;
            gmSo.FindProperty("storeWomanTransform").objectReferenceValue = storeWoman != null ? storeWoman.transform : null;
            gmSo.FindProperty("policeNpcObject").objectReferenceValue = policeNpc;
            gmSo.FindProperty("suspicionTrigger").objectReferenceValue = suspicionTrigger;
            gmSo.FindProperty("streetCrossTrigger").objectReferenceValue = streetCrossTrigger;
            gmSo.FindProperty("localStoreTrigger").objectReferenceValue = localStoreTrigger;
            gmSo.FindProperty("homeSafeZoneTrigger").objectReferenceValue = homeTrigger;
            gmSo.FindProperty("startImmediateChase").boolValue = false;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            BuildObjectiveTrackerHud(gameManager);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Debug.Log("[UISetupTool] StoryTriggers, Dialogue_Canvas (with Four-Finger Signal card), Phone_Canvas, and ObjectiveHUD built and wired. Press Ctrl+S to save SampleScene.");
        }

        [MenuItem("Tools/Real Night Terrors/5 - Add Objective Tracker HUD")]
        public static void BuildObjectiveTrackerHudMenu()
        {
            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            if (gameManager == null)
            {
                Debug.LogError("[UISetupTool] Missing GameManager in active scene. Open SampleScene.unity first.");
                return;
            }

            BuildObjectiveTrackerHud(gameManager);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[UISetupTool] Objective Tracker HUD added and wired to GameManager. Press Ctrl+S to save SampleScene.");
        }

        private static ObjectiveHUD BuildObjectiveTrackerHud(GameManager gameManager)
        {
            Transform uiRoot = GetOrCreateUIRoot();
            Transform hudTr = uiRoot.Find("HUD_Canvas");
            GameObject hudObj = hudTr != null ? hudTr.gameObject : CreateCanvas("HUD_Canvas", uiRoot, sortingOrder: 10);

            Transform existingPanel = hudObj.transform.Find("ObjectivePanel");
            if (existingPanel != null)
            {
                Object.DestroyImmediate(existingPanel.gameObject);
            }

            GameObject objPanel = CreateUIObject("ObjectivePanel", hudObj.transform);
            RectTransform objRect = objPanel.GetComponent<RectTransform>();
            objRect.anchorMin = new Vector2(0f, 1f);
            objRect.anchorMax = new Vector2(0f, 1f);
            objRect.pivot = new Vector2(0f, 1f);
            objRect.anchoredPosition = new Vector2(28f, -24f);
            objRect.sizeDelta = new Vector2(480f, 88f);
            objPanel.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.84f);

            CanvasGroup cg = objPanel.AddComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;

            GameObject accent = CreateUIObject("LeftAccentBar", objPanel.transform);
            RectTransform accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.sizeDelta = new Vector2(5f, 0f);
            accent.AddComponent<Image>().color = new Color(0.95f, 0.68f, 0.25f, 1f);

            TMP_Text headerLabel = CreateTMPText("ObjectiveHeader", objPanel.transform, "CURRENT OBJECTIVE", 12f, FontStyles.Bold, new Color(1.0f, 0.78f, 0.34f, 1f));
            RectTransform hRect = headerLabel.rectTransform;
            hRect.anchorMin = new Vector2(0f, 1f);
            hRect.anchorMax = new Vector2(1f, 1f);
            hRect.pivot = new Vector2(0.5f, 1f);
            hRect.anchoredPosition = new Vector2(8f, -10f);
            hRect.sizeDelta = new Vector2(-36f, 20f);
            headerLabel.alignment = TextAlignmentOptions.MidlineLeft;

            TMP_Text objText = CreateTMPText("ObjectiveText", objPanel.transform, "Walk home along the street", 19f, FontStyles.Normal, Color.white);
            RectTransform tRect = objText.rectTransform;
            tRect.anchorMin = new Vector2(0f, 0f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.offsetMin = new Vector2(22f, 10f);
            tRect.offsetMax = new Vector2(-16f, -32f);
            objText.alignment = TextAlignmentOptions.TopLeft;
            objText.textWrappingMode = TextWrappingModes.Normal;

            ObjectiveHUD objectiveHUD = objPanel.AddComponent<ObjectiveHUD>();
            SerializedObject oSo = new SerializedObject(objectiveHUD);
            oSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            oSo.FindProperty("objectiveContainer").objectReferenceValue = objPanel;
            oSo.FindProperty("canvasGroup").objectReferenceValue = cg;
            oSo.FindProperty("objectiveText").objectReferenceValue = objText;
            oSo.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("objectiveHUD").objectReferenceValue = objectiveHUD;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            objPanel.SetActive(false);
            return objectiveHUD;
        }

        private static Material EnsureBeaconMaterial()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(BeaconMatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, BeaconMatPath);
            }

            Color glowCyan = new Color(0.25f, 0.85f, 0.95f, 0.75f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", glowCyan);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", glowCyan);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static (StoryTrigger, StoryTrigger, StoryTrigger, StoryTrigger) BuildStoryTriggers(Material beaconMat)
        {
            GameObject existing = GameObject.Find("RNT_StoryTriggers");
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }

            Transform root = new GameObject("RNT_StoryTriggers").transform;

            StoryTrigger suspicion = CreateTriggerVolume(
                root,
                "Trigger_Suspicion",
                "StoryTrigger",
                StoryBeatId.Suspicion,
                new Vector3(-34.5f, 1.0f, -14.0f),
                new Vector3(18.0f, 3.0f, 5.0f),
                new Vector3(-34.5f, 0.04f, -14.0f),
                beaconMat,
                beaconInitialActive: false);

            StoryTrigger streetCross = CreateTriggerVolume(
                root,
                "Trigger_StreetCross",
                "StoryTrigger",
                StoryBeatId.StreetCross,
                new Vector3(-46.8f, 1.0f, 15.0f),
                new Vector3(5.5f, 3.0f, 22.0f),
                new Vector3(-46.5f, 0.04f, 15.0f),
                beaconMat,
                beaconInitialActive: false);

            StoryTrigger localStore = CreateTriggerVolume(
                root,
                "Trigger_LocalStore",
                "StoryTrigger",
                StoryBeatId.LocalStore,
                new Vector3(-43.0f, 1.0f, 56.0f),
                new Vector3(8.5f, 3.0f, 7.0f),
                new Vector3(-42.5f, 0.04f, 55.8f),
                beaconMat,
                beaconInitialActive: false);

            StoryTrigger homeSafeZone = CreateTriggerVolume(
                root,
                "Trigger_HomeSafeZone",
                "SafeZone",
                StoryBeatId.HomeSafeZone,
                new Vector3(-71.8f, 1.0f, 106.0f),
                new Vector3(14.0f, 3.0f, 6.0f),
                new Vector3(-71.8f, 0.04f, 106.0f),
                beaconMat,
                beaconInitialActive: false);

            return (suspicion, streetCross, localStore, homeSafeZone);
        }

        private static StoryTrigger CreateTriggerVolume(
            Transform parent,
            string triggerName,
            string tagName,
            StoryBeatId beatId,
            Vector3 centerPos,
            Vector3 boxSize,
            Vector3 beaconPos,
            Material beaconMat,
            bool beaconInitialActive)
        {
            GameObject go = new GameObject(triggerName);
            go.transform.SetParent(parent, false);
            go.transform.position = centerPos;
            go.tag = tagName;

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = boxSize;

            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "GroundBeacon";
            beacon.transform.SetParent(go.transform, false);
            beacon.transform.position = beaconPos;
            beacon.transform.localScale = new Vector3(2.2f, 0.025f, 2.2f);
            Object.DestroyImmediate(beacon.GetComponent<Collider>());
            beacon.GetComponent<Renderer>().sharedMaterial = beaconMat;
            beacon.SetActive(beaconInitialActive);

            StoryTrigger trigger = go.AddComponent<StoryTrigger>();
            SerializedObject stSo = new SerializedObject(trigger);
            stSo.FindProperty("beatId").enumValueIndex = (int)beatId;
            stSo.FindProperty("visualBeacon").objectReferenceValue = beacon;
            stSo.FindProperty("oneShot").boolValue = true;
            stSo.ApplyModifiedPropertiesWithoutUndo();

            return trigger;
        }

        private static DialogueSystem BuildDialogueCanvas(PlayerController playerController, FollowCamera followCamera)
        {
            Transform uiRoot = GetOrCreateUIRoot();
            Transform existing = uiRoot.Find("Dialogue_Canvas");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject canvasObj = CreateCanvas("Dialogue_Canvas", uiRoot, sortingOrder: 20);

            // Bottom Dialogue Panel
            GameObject panel = CreateUIObject("DialoguePanel", canvasObj.transform);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.pivot = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 34f);
            panelRect.sizeDelta = new Vector2(1260f, 220f);
            Image panelBg = panel.AddComponent<Image>();
            panelBg.color = new Color(0.04f, 0.06f, 0.10f, 0.93f);

            // Top accent line
            GameObject accentLine = CreateUIObject("AccentLine", panel.transform);
            RectTransform accentRect = accentLine.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 1f);
            accentRect.anchorMax = new Vector2(1f, 1f);
            accentRect.pivot = new Vector2(0.5f, 1f);
            accentRect.sizeDelta = new Vector2(0f, 4f);
            accentLine.AddComponent<Image>().color = new Color(0.95f, 0.68f, 0.25f, 1f);

            // Speaker badge
            GameObject speakerBadge = CreateUIObject("SpeakerBadge", panel.transform);
            RectTransform badgeRect = speakerBadge.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 1f);
            badgeRect.anchorMax = new Vector2(0f, 1f);
            badgeRect.pivot = new Vector2(0f, 1f);
            badgeRect.anchoredPosition = new Vector2(34f, -20f);
            badgeRect.sizeDelta = new Vector2(340f, 38f);
            speakerBadge.AddComponent<Image>().color = new Color(0.12f, 0.16f, 0.25f, 1f);

            TMP_Text speakerText = CreateTMPText("SpeakerNameText", speakerBadge.transform, "Maya (You)", 20f, FontStyles.Bold, new Color(1.0f, 0.78f, 0.35f, 1f));
            StretchWithPadding(speakerText.rectTransform, 14f, 0f, 10f, 0f);
            speakerText.alignment = TextAlignmentOptions.MidlineLeft;

            // Body text
            TMP_Text bodyText = CreateTMPText("BodyText", panel.transform, string.Empty, 24f, FontStyles.Normal, new Color(0.95f, 0.96f, 0.98f, 1f));
            RectTransform bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(36f, 44f);
            bodyRect.offsetMax = new Vector2(-36f, -68f);
            bodyText.textWrappingMode = TextWrappingModes.Normal;
            bodyText.alignment = TextAlignmentOptions.TopLeft;

            // Continue prompt
            TMP_Text promptText = CreateTMPText("ContinuePromptText", panel.transform, "Click or press Space to continue", 15f, FontStyles.Italic, new Color(0.72f, 0.78f, 0.88f, 1f));
            RectTransform promptRect = promptText.rectTransform;
            promptRect.anchorMin = new Vector2(1f, 0f);
            promptRect.anchorMax = new Vector2(1f, 0f);
            promptRect.pivot = new Vector2(1f, 0f);
            promptRect.anchoredPosition = new Vector2(-32f, 14f);
            promptRect.sizeDelta = new Vector2(400f, 26f);
            promptText.alignment = TextAlignmentOptions.MidlineRight;

            // Four-Finger Hand Signal Callout Panel
            GameObject callout = BuildFourFingerCallout(canvasObj.transform);

            panel.SetActive(false);
            callout.SetActive(false);

            DialogueSystem dialogueSystem = canvasObj.AddComponent<DialogueSystem>();
            SerializedObject dsSo = new SerializedObject(dialogueSystem);
            dsSo.FindProperty("dialoguePanel").objectReferenceValue = panel;
            dsSo.FindProperty("speakerNameText").objectReferenceValue = speakerText;
            dsSo.FindProperty("bodyText").objectReferenceValue = bodyText;
            dsSo.FindProperty("continuePromptText").objectReferenceValue = promptText;
            dsSo.FindProperty("fourFingerCalloutPanel").objectReferenceValue = callout;
            dsSo.FindProperty("playerController").objectReferenceValue = playerController;
            dsSo.FindProperty("followCamera").objectReferenceValue = followCamera;
            dsSo.ApplyModifiedPropertiesWithoutUndo();

            return dialogueSystem;
        }

        private static GameObject BuildFourFingerCallout(Transform parent)
        {
            GameObject callout = CreateUIObject("FourFingerCalloutPanel", parent);
            RectTransform rect = callout.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -95f);
            rect.sizeDelta = new Vector2(820f, 270f);
            callout.AddComponent<Image>().color = new Color(0.06f, 0.08f, 0.14f, 0.95f);

            GameObject headerBar = CreateUIObject("HeaderBar", callout.transform);
            RectTransform headerRect = headerBar.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.sizeDelta = new Vector2(0f, 46f);
            headerBar.AddComponent<Image>().color = new Color(0.88f, 0.54f, 0.16f, 1f);

            TMP_Text headerText = CreateTMPText("HeaderText", headerBar.transform, "SIGNAL FOR HELP  —  FOUR-FINGER HAND SIGNAL", 19f, FontStyles.Bold, Color.white);
            StretchWithPadding(headerText.rectTransform, 0f, 0f, 0f, 0f);
            headerText.alignment = TextAlignmentOptions.Center;

            CreateSignalStepCard(callout.transform, new Vector2(-250f, -10f), "STEP 1", "Palm Facing Out", "Hold one hand up with your palm facing the person you want to alert.");
            CreateSignalStepCard(callout.transform, new Vector2(0f, -10f), "STEP 2", "Tuck Thumb In", "Fold your thumb across your open palm.");
            CreateSignalStepCard(callout.transform, new Vector2(250f, -10f), "STEP 3", "4 Fingers Down", "Trap your thumb by closing all four fingers down over it.");

            TMP_Text footer = CreateTMPText(
                "FooterText",
                callout.transform,
                "Internationally recognized silent signal indicating you need help without alerting someone nearby.",
                15f,
                FontStyles.Normal,
                new Color(0.84f, 0.88f, 0.94f, 1f));
            RectTransform footerRect = footer.rectTransform;
            footerRect.anchorMin = new Vector2(0.04f, 0f);
            footerRect.anchorMax = new Vector2(0.96f, 0f);
            footerRect.pivot = new Vector2(0.5f, 0f);
            footerRect.anchoredPosition = new Vector2(0f, 12f);
            footerRect.sizeDelta = new Vector2(0f, 36f);
            footer.alignment = TextAlignmentOptions.Center;
            footer.textWrappingMode = TextWrappingModes.Normal;

            return callout;
        }

        private static void CreateSignalStepCard(Transform parent, Vector2 anchoredPos, string stepLabel, string title, string desc)
        {
            GameObject card = CreateUIObject(stepLabel.Replace(" ", ""), parent);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = anchoredPos;
            cardRect.sizeDelta = new Vector2(232f, 142f);
            card.AddComponent<Image>().color = new Color(0.11f, 0.15f, 0.24f, 1f);

            TMP_Text stepText = CreateTMPText("StepNum", card.transform, stepLabel, 14f, FontStyles.Bold, new Color(1.0f, 0.74f, 0.32f, 1f));
            RectTransform sRect = stepText.rectTransform;
            sRect.anchorMin = new Vector2(0f, 1f);
            sRect.anchorMax = new Vector2(1f, 1f);
            sRect.pivot = new Vector2(0.5f, 1f);
            sRect.anchoredPosition = new Vector2(0f, -10f);
            sRect.sizeDelta = new Vector2(-20f, 22f);
            stepText.alignment = TextAlignmentOptions.Center;

            TMP_Text titleText = CreateTMPText("StepTitle", card.transform, title, 18f, FontStyles.Bold, Color.white);
            RectTransform tRect = titleText.rectTransform;
            tRect.anchorMin = new Vector2(0f, 1f);
            tRect.anchorMax = new Vector2(1f, 1f);
            tRect.pivot = new Vector2(0.5f, 1f);
            tRect.anchoredPosition = new Vector2(0f, -34f);
            tRect.sizeDelta = new Vector2(-18f, 26f);
            titleText.alignment = TextAlignmentOptions.Center;

            TMP_Text descText = CreateTMPText("StepDesc", card.transform, desc, 14f, FontStyles.Normal, new Color(0.84f, 0.88f, 0.94f, 1f));
            RectTransform dRect = descText.rectTransform;
            dRect.anchorMin = new Vector2(0f, 0f);
            dRect.anchorMax = new Vector2(1f, 1f);
            dRect.offsetMin = new Vector2(12f, 10f);
            dRect.offsetMax = new Vector2(-12f, -64f);
            descText.alignment = TextAlignmentOptions.Top;
            descText.textWrappingMode = TextWrappingModes.Normal;
        }

        private static PhoneUIController BuildPhoneCanvas()
        {
            Transform uiRoot = GetOrCreateUIRoot();
            Transform existing = uiRoot.Find("Phone_Canvas");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject canvasObj = CreateCanvas("Phone_Canvas", uiRoot, sortingOrder: 30);

            GameObject overlayRoot = CreateUIObject("PhoneOverlayRoot", canvasObj.transform);
            StretchWithPadding(overlayRoot.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            overlayRoot.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            // Outer bezel
            GameObject chassis = CreateUIObject("PhoneChassis", overlayRoot.transform);
            RectTransform chassisRect = chassis.GetComponent<RectTransform>();
            chassisRect.anchorMin = new Vector2(0.5f, 0.5f);
            chassisRect.anchorMax = new Vector2(0.5f, 0.5f);
            chassisRect.sizeDelta = new Vector2(436f, 770f);
            chassis.AddComponent<Image>().color = new Color(0.08f, 0.10f, 0.15f, 1f);

            // Inner screen
            GameObject screen = CreateUIObject("PhoneScreen", chassis.transform);
            RectTransform screenRect = screen.GetComponent<RectTransform>();
            screenRect.anchorMin = Vector2.zero;
            screenRect.anchorMax = Vector2.one;
            screenRect.offsetMin = new Vector2(16f, 22f);
            screenRect.offsetMax = new Vector2(-16f, -22f);
            screen.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.11f, 1f);

            // Status bar
            TMP_Text timeBar = CreateTMPText("TimeText", screen.transform, "11:42 PM", 15f, FontStyles.Bold, new Color(0.85f, 0.89f, 0.95f, 1f));
            RectTransform timeRect = timeBar.rectTransform;
            timeRect.anchorMin = new Vector2(0f, 1f);
            timeRect.anchorMax = new Vector2(0.5f, 1f);
            timeRect.pivot = new Vector2(0f, 1f);
            timeRect.anchoredPosition = new Vector2(18f, -10f);
            timeRect.sizeDelta = new Vector2(140f, 24f);

            TMP_Text signalBar = CreateTMPText("SignalText", screen.transform, "5G   84%", 14f, FontStyles.Normal, new Color(0.75f, 0.82f, 0.90f, 1f));
            RectTransform sigRect = signalBar.rectTransform;
            sigRect.anchorMin = new Vector2(0.5f, 1f);
            sigRect.anchorMax = new Vector2(1f, 1f);
            sigRect.pivot = new Vector2(1f, 1f);
            sigRect.anchoredPosition = new Vector2(-18f, -10f);
            sigRect.sizeDelta = new Vector2(140f, 24f);
            signalBar.alignment = TextAlignmentOptions.MidlineRight;

            // App header
            GameObject appHeader = CreateUIObject("AppHeader", screen.transform);
            RectTransform appRect = appHeader.GetComponent<RectTransform>();
            appRect.anchorMin = new Vector2(0f, 1f);
            appRect.anchorMax = new Vector2(1f, 1f);
            appRect.pivot = new Vector2(0.5f, 1f);
            appRect.anchoredPosition = new Vector2(0f, -40f);
            appRect.sizeDelta = new Vector2(0f, 54f);
            appHeader.AddComponent<Image>().color = new Color(0.10f, 0.25f, 0.34f, 1f);

            TMP_Text appTitle = CreateTMPText("AppTitle", appHeader.transform, "SafeCircle  •  Live Location", 20f, FontStyles.Bold, Color.white);
            StretchWithPadding(appTitle.rectTransform, 18f, 0f, 18f, 0f);
            appTitle.alignment = TextAlignmentOptions.Center;

            // Stylized MiniMap
            GameObject mapBox = CreateUIObject("MiniMapBox", screen.transform);
            RectTransform mapRect = mapBox.GetComponent<RectTransform>();
            mapRect.anchorMin = new Vector2(0.5f, 1f);
            mapRect.anchorMax = new Vector2(0.5f, 1f);
            mapRect.pivot = new Vector2(0.5f, 1f);
            mapRect.anchoredPosition = new Vector2(0f, -112f);
            mapRect.sizeDelta = new Vector2(364f, 226f);
            mapBox.AddComponent<Image>().color = new Color(0.10f, 0.14f, 0.20f, 1f);

            // Stylized street lines
            CreateMapBar(mapBox.transform, new Vector2(0f, 15f), new Vector2(364f, 18f), new Color(0.20f, 0.25f, 0.34f, 1f));
            CreateMapBar(mapBox.transform, new Vector2(54f, 0f), new Vector2(20f, 226f), new Color(0.20f, 0.25f, 0.34f, 1f));
            CreateMapBar(mapBox.transform, new Vector2(-46f, 52f), new Vector2(84f, 52f), new Color(0.18f, 0.32f, 0.42f, 1f));

            TMP_Text storeMapLabel = CreateTMPText("StoreMapLabel", mapBox.transform, "LOCAL STORE", 12f, FontStyles.Bold, new Color(0.75f, 0.88f, 0.96f, 1f));
            RectTransform storeLabelRect = storeMapLabel.rectTransform;
            storeLabelRect.anchoredPosition = new Vector2(-46f, 52f);
            storeLabelRect.sizeDelta = new Vector2(90f, 24f);
            storeMapLabel.alignment = TextAlignmentOptions.Center;

            // Pulsing GPS pin
            GameObject pinObj = CreateUIObject("PinMarker", mapBox.transform);
            RectTransform pinRect = pinObj.GetComponent<RectTransform>();
            pinRect.anchoredPosition = new Vector2(18f, 14f);
            pinRect.sizeDelta = new Vector2(28f, 28f);
            pinObj.AddComponent<Image>().color = new Color(0.20f, 0.85f, 0.96f, 1f);

            TMP_Text mapLocationLabel = CreateTMPText("MapLocationLabel", mapBox.transform, "Oak St — Outside Local Store", 14f, FontStyles.Bold, Color.white);
            RectTransform mapLblRect = mapLocationLabel.rectTransform;
            mapLblRect.anchorMin = new Vector2(0f, 0f);
            mapLblRect.anchorMax = new Vector2(1f, 0f);
            mapLblRect.pivot = new Vector2(0.5f, 0f);
            mapLblRect.anchoredPosition = new Vector2(0f, 8f);
            mapLblRect.sizeDelta = new Vector2(-16f, 24f);
            mapLocationLabel.alignment = TextAlignmentOptions.Center;

            // Recipients bar
            GameObject contactsBox = CreateUIObject("TrustedContactsBox", screen.transform);
            RectTransform contactsRect = contactsBox.GetComponent<RectTransform>();
            contactsRect.anchorMin = new Vector2(0.5f, 1f);
            contactsRect.anchorMax = new Vector2(0.5f, 1f);
            contactsRect.pivot = new Vector2(0.5f, 1f);
            contactsRect.anchoredPosition = new Vector2(0f, -354f);
            contactsRect.sizeDelta = new Vector2(364f, 52f);
            contactsBox.AddComponent<Image>().color = new Color(0.09f, 0.12f, 0.18f, 1f);

            TMP_Text contactsText = CreateTMPText("ContactsText", contactsBox.transform, "Recipients:  Claire, Hannah (Trusted Circle)", 16f, FontStyles.Normal, new Color(0.86f, 0.90f, 0.96f, 1f));
            StretchWithPadding(contactsText.rectTransform, 12f, 0f, 12f, 0f);
            contactsText.alignment = TextAlignmentOptions.Center;

            // Status Badge
            GameObject statusBadge = CreateUIObject("StatusBadge", screen.transform);
            RectTransform statusRect = statusBadge.GetComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0.5f, 1f);
            statusRect.anchorMax = new Vector2(0.5f, 1f);
            statusRect.pivot = new Vector2(0.5f, 1f);
            statusRect.anchoredPosition = new Vector2(0f, -422f);
            statusRect.sizeDelta = new Vector2(364f, 128f);
            Image statusImage = statusBadge.AddComponent<Image>();
            statusImage.color = new Color(0.18f, 0.28f, 0.45f, 1f);

            TMP_Text statusHeader = CreateTMPText("StatusHeaderText", statusBadge.transform, "READY TO SHARE", 19f, FontStyles.Bold, Color.white);
            RectTransform shRect = statusHeader.rectTransform;
            shRect.anchorMin = new Vector2(0f, 1f);
            shRect.anchorMax = new Vector2(1f, 1f);
            shRect.pivot = new Vector2(0.5f, 1f);
            shRect.anchoredPosition = new Vector2(0f, -14f);
            shRect.sizeDelta = new Vector2(-24f, 30f);
            statusHeader.alignment = TextAlignmentOptions.Center;

            TMP_Text statusDetail = CreateTMPText("StatusDetailText", statusBadge.transform, "Tap below to send your real-time GPS pin to Claire and Hannah.", 16f, FontStyles.Normal, new Color(0.92f, 0.95f, 1.0f, 1f));
            RectTransform sdRect = statusDetail.rectTransform;
            sdRect.anchorMin = new Vector2(0f, 0f);
            sdRect.anchorMax = new Vector2(1f, 1f);
            sdRect.offsetMin = new Vector2(16f, 12f);
            sdRect.offsetMax = new Vector2(-16f, -48f);
            statusDetail.alignment = TextAlignmentOptions.Center;
            statusDetail.textWrappingMode = TextWrappingModes.Normal;

            // Buttons at bottom of phone screen
            Button shareButton = CreateUIButton(
                "ShareLocationButton",
                screen.transform,
                "Share Live Location with Friends",
                new Vector2(364f, 64f),
                new Vector2(0f, 94f),
                new Color(0.12f, 0.48f, 0.56f, 1f),
                18f);

            Button continueButton = CreateUIButton(
                "ContinueButton",
                screen.transform,
                "Continue",
                new Vector2(364f, 64f),
                new Vector2(0f, 94f),
                new Color(0.14f, 0.58f, 0.34f, 1f),
                20f);
            continueButton.gameObject.SetActive(false);

            overlayRoot.SetActive(false);

            PhoneUIController controller = canvasObj.AddComponent<PhoneUIController>();
            SerializedObject phoneSo = new SerializedObject(controller);
            phoneSo.FindProperty("phoneOverlayRoot").objectReferenceValue = overlayRoot;
            phoneSo.FindProperty("shareLocationButton").objectReferenceValue = shareButton;
            phoneSo.FindProperty("continueButton").objectReferenceValue = continueButton;
            phoneSo.FindProperty("statusHeaderText").objectReferenceValue = statusHeader;
            phoneSo.FindProperty("statusDetailText").objectReferenceValue = statusDetail;
            phoneSo.FindProperty("statusBadgeImage").objectReferenceValue = statusImage;
            phoneSo.FindProperty("pulsingPinRect").objectReferenceValue = pinRect;
            phoneSo.ApplyModifiedPropertiesWithoutUndo();

            return controller;
        }

        private static void CreateMapBar(Transform parent, Vector2 anchoredPos, Vector2 size, Color color)
        {
            GameObject bar = CreateUIObject("MapShape", parent);
            RectTransform rect = bar.GetComponent<RectTransform>();
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            bar.AddComponent<Image>().color = color;
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            GameObject esObj;
            if (eventSystem == null)
            {
                esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
            }
            else
            {
                esObj = eventSystem.gameObject;
            }

            StandaloneInputModule legacy = esObj.GetComponent<StandaloneInputModule>();
            if (legacy != null)
            {
                Object.DestroyImmediate(legacy);
            }

            if (esObj.GetComponent<InputSystemUIInputModule>() == null)
            {
                esObj.AddComponent<InputSystemUIInputModule>();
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
            canvasObj.transform.SetParent(parent, false);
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

        private static void StretchWithPadding(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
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

        private static Button CreateUIButton(
            string name,
            Transform parent,
            string label,
            Vector2 size,
            Vector2 anchoredBottomOffset,
            Color bgColor,
            float fontSize)
        {
            GameObject btnObj = CreateUIObject(name, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredBottomOffset;

            Image bg = btnObj.AddComponent<Image>();
            bg.color = bgColor;

            Button button = btnObj.AddComponent<Button>();
            button.targetGraphic = bg;

            TMP_Text btnText = CreateTMPText("Label", btnObj.transform, label, fontSize, FontStyles.Bold, Color.white);
            StretchWithPadding(btnText.rectTransform, 8f, 0f, 8f, 0f);
            btnText.alignment = TextAlignmentOptions.Center;

            return button;
        }

        private static GameObject FindObjectIncludingInactive(string targetName)
        {
            Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform t in transforms)
            {
                if (t.name == targetName)
                {
                    return t.gameObject;
                }
            }
            return null;
        }
    }
}
