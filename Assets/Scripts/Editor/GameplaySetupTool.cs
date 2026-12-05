using RealNightTerrors.AI;
using RealNightTerrors.Core;
using RealNightTerrors.Player;
using RealNightTerrors.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Idempotent Editor tool that wires Stalker_NPC (NavMeshAgent + StalkerAI + catch trigger),
    /// GameManager, GameTimer, EventSystem (InputSystemUIInputModule), TimerHUD, and a
    /// Milestone 2 fallback Lose overlay in SampleScene.unity.
    /// </summary>
    public static class GameplaySetupTool
    {
        [MenuItem("Tools/Real Night Terrors/2 - Wire Stalker, Timer & GameManager")]
        public static void WireGameplaySystems()
        {
            PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
            FollowCamera followCamera = Object.FindFirstObjectByType<FollowCamera>();
            GameObject stalkerObj = GameObject.Find("Stalker_NPC");

            if (playerController == null || followCamera == null || stalkerObj == null)
            {
                Debug.LogError("[GameplaySetupTool] Missing MAIN CHARACTER (PlayerController), Main Camera (FollowCamera), or Stalker_NPC. Please run 'Tools -> Real Night Terrors -> 1 - Setup Street Level & Characters' first.");
                return;
            }

            StalkerAI stalkerAI = SetupStalker(stalkerObj, playerController.transform);
            (GameManager gameManager, GameTimer gameTimer) = SetupSystemsRoot();
            EnsureEventSystem();

            (TimerHUD timerHUD, GameObject losePanel, TMP_Text loseReasonText) = SetupHudCanvas(gameManager, gameTimer);

            SerializedObject gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("playerController").objectReferenceValue = playerController;
            gmSo.FindProperty("followCamera").objectReferenceValue = followCamera;
            gmSo.FindProperty("stalkerAI").objectReferenceValue = stalkerAI;
            gmSo.FindProperty("gameTimer").objectReferenceValue = gameTimer;
            gmSo.FindProperty("timerHUD").objectReferenceValue = timerHUD;
            gmSo.FindProperty("loseFallbackPanel").objectReferenceValue = losePanel;
            gmSo.FindProperty("loseFallbackReasonText").objectReferenceValue = loseReasonText;
            gmSo.FindProperty("startImmediateChase").boolValue = true;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[GameplaySetupTool] StalkerAI, GameTimer (180s), TimerHUD, and GameManager wired cleanly. Press Ctrl+S to save SampleScene.");
        }

        private static StalkerAI SetupStalker(GameObject stalkerObj, Transform playerTransform)
        {
            NavMeshAgent agent = stalkerObj.GetComponent<NavMeshAgent>();
            if (agent == null)
            {
                agent = stalkerObj.AddComponent<NavMeshAgent>();
            }

            agent.speed = 2.65f;
            agent.angularSpeed = 360f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.8f;
            agent.radius = 0.35f;
            agent.height = 1.75f;

            CapsuleCollider triggerCollider = stalkerObj.GetComponent<CapsuleCollider>();
            if (triggerCollider == null)
            {
                triggerCollider = stalkerObj.AddComponent<CapsuleCollider>();
            }

            triggerCollider.isTrigger = true;
            triggerCollider.radius = 0.55f;
            triggerCollider.height = 1.75f;
            triggerCollider.center = new Vector3(0f, 0.88f, 0f);

            StalkerAI stalkerAI = stalkerObj.GetComponent<StalkerAI>();
            if (stalkerAI == null)
            {
                stalkerAI = stalkerObj.AddComponent<StalkerAI>();
            }

            SerializedObject aiSo = new SerializedObject(stalkerAI);
            aiSo.FindProperty("targetPlayer").objectReferenceValue = playerTransform;
            aiSo.FindProperty("animator").objectReferenceValue = stalkerObj.GetComponent<Animator>();
            aiSo.ApplyModifiedPropertiesWithoutUndo();

            return stalkerAI;
        }

        private static (GameManager, GameTimer) SetupSystemsRoot()
        {
            GameObject systemsRoot = GameObject.Find("RNT_Systems");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("RNT_Systems");
            }

            Transform gmTransform = systemsRoot.transform.Find("GameManager");
            GameObject gmObj;
            if (gmTransform == null)
            {
                gmObj = new GameObject("GameManager");
                gmObj.transform.SetParent(systemsRoot.transform, false);
            }
            else
            {
                gmObj = gmTransform.gameObject;
            }

            GameTimer timer = gmObj.GetComponent<GameTimer>();
            if (timer == null)
            {
                timer = gmObj.AddComponent<GameTimer>();
            }

            SerializedObject timerSo = new SerializedObject(timer);
            timerSo.FindProperty("durationSeconds").floatValue = 180f;
            timerSo.FindProperty("startOnAwake").boolValue = false;
            timerSo.ApplyModifiedPropertiesWithoutUndo();

            GameManager manager = gmObj.GetComponent<GameManager>();
            if (manager == null)
            {
                manager = gmObj.AddComponent<GameManager>();
            }

            return (manager, timer);
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            GameObject esObj;
            if (eventSystem == null)
            {
                esObj = new GameObject("EventSystem");
                eventSystem = esObj.AddComponent<EventSystem>();
            }
            else
            {
                esObj = eventSystem.gameObject;
            }

            StandaloneInputModule legacyModule = esObj.GetComponent<StandaloneInputModule>();
            if (legacyModule != null)
            {
                Object.DestroyImmediate(legacyModule);
            }

            if (esObj.GetComponent<InputSystemUIInputModule>() == null)
            {
                esObj.AddComponent<InputSystemUIInputModule>();
            }
        }

        private static (TimerHUD, GameObject, TMP_Text) SetupHudCanvas(GameManager gameManager, GameTimer gameTimer)
        {
            GameObject uiRoot = GameObject.Find("RNT_UI");
            if (uiRoot == null)
            {
                uiRoot = new GameObject("RNT_UI");
            }

            Transform existingHud = uiRoot.transform.Find("HUD_Canvas");
            if (existingHud != null)
            {
                Object.DestroyImmediate(existingHud.gameObject);
            }

            GameObject canvasObj = new GameObject("HUD_Canvas");
            canvasObj.transform.SetParent(uiRoot.transform, false);
            canvasObj.layer = LayerMask.NameToLayer("UI");

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Top-right Timer Panel
            GameObject timerPanel = CreateUIObject("TimerPanel", canvasObj.transform);
            RectTransform timerRect = timerPanel.GetComponent<RectTransform>();
            timerRect.anchorMin = new Vector2(1f, 1f);
            timerRect.anchorMax = new Vector2(1f, 1f);
            timerRect.pivot = new Vector2(1f, 1f);
            timerRect.anchoredPosition = new Vector2(-28f, -24f);
            timerRect.sizeDelta = new Vector2(196f, 84f);

            Image timerBg = timerPanel.AddComponent<Image>();
            timerBg.color = new Color(0.05f, 0.07f, 0.12f, 0.84f);

            TMP_Text timerLabel = CreateTMPText("TimerLabel", timerPanel.transform, "TIME REMAINING", 13f, FontStyles.Bold, new Color(0.75f, 0.80f, 0.88f, 1f));
            RectTransform labelRect = timerLabel.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0.6f);
            labelRect.anchorMax = new Vector2(1f, 0.94f);
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;
            timerLabel.alignment = TextAlignmentOptions.Center;

            TMP_Text timerText = CreateTMPText("TimerText", timerPanel.transform, "03:00", 36f, FontStyles.Bold, Color.white);
            RectTransform valueRect = timerText.rectTransform;
            valueRect.anchorMin = new Vector2(0f, 0.06f);
            valueRect.anchorMax = new Vector2(1f, 0.65f);
            valueRect.offsetMin = Vector2.zero;
            valueRect.offsetMax = Vector2.zero;
            timerText.alignment = TextAlignmentOptions.Center;

            TimerHUD timerHUD = timerPanel.AddComponent<TimerHUD>();
            SerializedObject hudSo = new SerializedObject(timerHUD);
            hudSo.FindProperty("gameTimer").objectReferenceValue = gameTimer;
            hudSo.FindProperty("timerContainer").objectReferenceValue = timerPanel;
            hudSo.FindProperty("timerText").objectReferenceValue = timerText;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Fallback Lose Panel (used in Milestone 2; replaced/integrated with EndScreenController in Milestone 4)
            GameObject loseOverlay = CreateUIObject("LoseFallbackPanel", canvasObj.transform);
            StretchFull(loseOverlay.GetComponent<RectTransform>());
            Image overlayImg = loseOverlay.AddComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0f, 0.78f);

            GameObject card = CreateUIObject("LoseCard", loseOverlay.transform);
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(580f, 310f);
            Image cardImg = card.AddComponent<Image>();
            cardImg.color = new Color(0.08f, 0.09f, 0.14f, 0.96f);

            TMP_Text titleText = CreateTMPText("LoseTitle", card.transform, "YOU DID NOT MAKE IT TO SAFETY", 26f, FontStyles.Bold, new Color(0.95f, 0.30f, 0.28f, 1f));
            RectTransform titleRect = titleText.rectTransform;
            titleRect.anchorMin = new Vector2(0.08f, 0.66f);
            titleRect.anchorMax = new Vector2(0.92f, 0.88f);
            titleRect.offsetMin = Vector2.zero;
            titleRect.offsetMax = Vector2.zero;
            titleText.alignment = TextAlignmentOptions.Center;

            TMP_Text reasonText = CreateTMPText("LoseReasonText", card.transform, "Reason placeholder.", 19f, FontStyles.Normal, new Color(0.90f, 0.92f, 0.96f, 1f));
            RectTransform reasonRect = reasonText.rectTransform;
            reasonRect.anchorMin = new Vector2(0.10f, 0.36f);
            reasonRect.anchorMax = new Vector2(0.90f, 0.64f);
            reasonRect.offsetMin = Vector2.zero;
            reasonRect.offsetMax = Vector2.zero;
            reasonText.alignment = TextAlignmentOptions.Center;
            reasonText.textWrappingMode = TextWrappingModes.Normal;

            Button retryButton = CreateButton("RetryButton", card.transform, "Retry", new Vector2(200f, 50f), new Vector2(0f, -92f));
            UnityEventTools.AddPersistentListener(retryButton.onClick, gameManager.RestartCurrentScene);

            loseOverlay.SetActive(false);
            return (timerHUD, loseOverlay, reasonText);
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            return go;
        }

        private static void StretchFull(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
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

        private static Button CreateButton(string name, Transform parent, string label, Vector2 size, Vector2 anchoredPos)
        {
            GameObject btnObj = CreateUIObject(name, parent);
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = anchoredPos;

            Image bg = btnObj.AddComponent<Image>();
            bg.color = new Color(0.82f, 0.24f, 0.26f, 1f);

            Button button = btnObj.AddComponent<Button>();
            button.targetGraphic = bg;

            TMP_Text btnText = CreateTMPText("Label", btnObj.transform, label, 20f, FontStyles.Bold, Color.white);
            StretchFull(btnText.rectTransform);
            btnText.alignment = TextAlignmentOptions.Center;

            return button;
        }
    }
}
