using System;
using System.Collections;
using RealNightTerrors.AI;
using RealNightTerrors.Player;
using RealNightTerrors.Story;
using RealNightTerrors.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealNightTerrors.Core
{
    /// <summary>
    /// Central state machine orchestrating player, camera, stalker AI, timer,
    /// linear story progression beats, and win/lose transitions across Real Night Terrors.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core References (Do Not Unassign)")]
        [Tooltip("Main player movement controller on MAIN CHARACTER.")]
        [SerializeField] private PlayerController playerController;
        [Tooltip("Follow camera script on Main Camera.")]
        [SerializeField] private FollowCamera followCamera;
        [Tooltip("Stalker AI script on Stalker_NPC.")]
        [SerializeField] private StalkerAI stalkerAI;
        [Tooltip("Countdown timer component controlling how long the player has to reach safety.")]
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private TimerHUD timerHUD;
        [SerializeField] private ObjectiveHUD objectiveHUD;

        [Header("Story & Cutscene References")]
        [SerializeField] private DialogueSystem dialogueSystem;
        [SerializeField] private PhoneUIController phoneUIController;
        [SerializeField] private ScreenFader screenFader;
        [Tooltip("Static camera angle framing the Store Woman NPC conversation.")]
        [SerializeField] private Transform storeDialogueCamAnchor;
        [Tooltip("Static camera angle framing the Police Officer conversation.")]
        [SerializeField] private Transform policeDialogueCamAnchor;
        [SerializeField] private Transform storeWomanTransform;
        [SerializeField] private GameObject policeNpcObject;
        [Tooltip("World X coordinate marking the middle of the main road for street-crossing detection.")]
        [SerializeField] private float crosswalkCenterX = -41.0f;
        [Tooltip("Sidewalk position outside the police station where the player starts the Safe Walk Home.")]
        [SerializeField] private Vector3 safeWalkHomeSpawnPos = new Vector3(-78.5f, 0.35f, 64.0f);

        [Header("Story Triggers (In Order)")]
        [SerializeField] private StoryTrigger suspicionTrigger;
        [SerializeField] private StoryTrigger streetCrossTrigger;
        [SerializeField] private StoryTrigger localStoreTrigger;
        [SerializeField] private StoryTrigger homeSafeZoneTrigger;

        [Header("Milestone 2 Fallback Lose UI")]
        [SerializeField] private GameObject loseFallbackPanel;
        [SerializeField] private TMP_Text loseFallbackReasonText;

        [Header("Flow Mode")]
        [Tooltip("Active in Milestone 2 for direct Stalker & Timer testing; disabled once Story Dialogue is wired.")]
        [SerializeField] private bool startImmediateChase = false;

        private bool hasCompletedSuspicion;
        private bool isProcessingStreetCross;

        public GameState CurrentState { get; private set; } = GameState.Exposition;
        public string LastLoseReason { get; private set; }
        public string CurrentObjective { get; private set; }

        public PlayerController PlayerController => playerController;
        public FollowCamera FollowCamera => followCamera;
        public StalkerAI StalkerAI => stalkerAI;
        public GameTimer GameTimer => gameTimer;
        public TimerHUD TimerHUD => timerHUD;
        public DialogueSystem DialogueSystem => dialogueSystem;
        public PhoneUIController PhoneUIController => phoneUIController;

        public event Action<GameState> OnStateChanged;
        public event Action<string> OnGameLost;
        public event Action OnGameWon;
        public event Action OnStoreDialogueCompleted;
        public event Action<string> OnObjectiveChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Time.timeScale = 1f;

            ResolveMissingReferences();

            if (stalkerAI != null)
            {
                stalkerAI.OnPlayerCaught += HandlePlayerCaught;
            }

            if (gameTimer != null)
            {
                gameTimer.OnTimeExpired += HandleTimeExpired;
            }
        }

        private void Start()
        {
            screenFader?.SetAlphaImmediate(0f);

            if (loseFallbackPanel != null)
            {
                loseFallbackPanel.SetActive(false);
            }

            if (policeNpcObject != null)
            {
                policeNpcObject.SetActive(false);
            }

            if (startImmediateChase || dialogueSystem == null)
            {
                SetState(GameState.WalkingSuspicion);
                playerController?.SetMovementLocked(false);
                followCamera?.SetCursorLocked(true);
                gameTimer?.StartTimer();
                timerHUD?.SetVisible(true);
                stalkerAI?.StartFollowing();
                SetObjective("Walk home along the street");
                UpdateTriggerBeacons(suspicion: true, streetCross: false, localStore: false, home: false);
            }
            else
            {
                BeginExposition();
            }
        }

        private void OnDestroy()
        {
            if (stalkerAI != null)
            {
                stalkerAI.OnPlayerCaught -= HandlePlayerCaught;
            }

            if (gameTimer != null)
            {
                gameTimer.OnTimeExpired -= HandleTimeExpired;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetState(GameState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
        }

        public bool CanTriggerBeat(StoryBeatId beatId)
        {
            if (CurrentState == GameState.Lost || CurrentState == GameState.Won)
            {
                return false;
            }

            switch (beatId)
            {
                case StoryBeatId.Suspicion:
                    return CurrentState == GameState.WalkingSuspicion && !hasCompletedSuspicion;
                case StoryBeatId.StreetCross:
                    return CurrentState == GameState.WalkingSuspicion && !isProcessingStreetCross;
                case StoryBeatId.LocalStore:
                    return CurrentState == GameState.StreetCrossed;
                case StoryBeatId.HomeSafeZone:
                    return CurrentState == GameState.SafeWalkHome;
                default:
                    return false;
            }
        }

        public Transform GetActiveObjectiveTarget()
        {
            switch (CurrentState)
            {
                case GameState.WalkingSuspicion:
                    if (!hasCompletedSuspicion && suspicionTrigger != null)
                    {
                        return suspicionTrigger.transform;
                    }
                    return streetCrossTrigger != null ? streetCrossTrigger.transform : null;
                case GameState.StreetCrossed:
                    return localStoreTrigger != null ? localStoreTrigger.transform : null;
                case GameState.SafeWalkHome:
                    return homeSafeZoneTrigger != null ? homeSafeZoneTrigger.transform : null;
                default:
                    return null;
            }
        }

        public StoryBeatId? GetActiveObjectiveBeat()
        {
            switch (CurrentState)
            {
                case GameState.WalkingSuspicion:
                    return !hasCompletedSuspicion ? StoryBeatId.Suspicion : StoryBeatId.StreetCross;
                case GameState.StreetCrossed:
                    return StoryBeatId.LocalStore;
                case GameState.SafeWalkHome:
                    return StoryBeatId.HomeSafeZone;
                default:
                    return null;
            }
        }

        public void HandleStoryTrigger(StoryBeatId beatId)
        {
            switch (beatId)
            {
                case StoryBeatId.Suspicion:
                    HandleSuspicionBeat();
                    break;
                case StoryBeatId.StreetCross:
                    StartCoroutine(ConfirmStalkerCrossingRoutine());
                    break;
                case StoryBeatId.LocalStore:
                    HandleLocalStoreBeat();
                    break;
                case StoryBeatId.HomeSafeZone:
                    TriggerWin();
                    break;
            }
        }

        public void TriggerLose(string reason)
        {
            if (CurrentState == GameState.Lost || CurrentState == GameState.Won)
            {
                return;
            }

            LastLoseReason = reason;
            SetState(GameState.Lost);
            StopAllCoroutines();
            SetObjective(string.Empty);

            dialogueSystem?.HideImmediate();
            phoneUIController?.HideImmediate();
            screenFader?.SetAlphaImmediate(0f);
            AudioManager.Instance?.SetPoliceRadioActive(false);
            AudioManager.Instance?.PlayLoseSfx();
            playerController?.SetMovementLocked(true);
            stalkerAI?.HoldPosition();
            gameTimer?.PauseTimer();
            followCamera?.SetCursorLocked(false);

            if (loseFallbackPanel != null)
            {
                loseFallbackPanel.SetActive(true);
            }

            if (loseFallbackReasonText != null)
            {
                loseFallbackReasonText.text = reason;
            }

            Debug.Log($"[GameManager] Lose triggered: {reason}");
            OnGameLost?.Invoke(reason);
        }

        public void TriggerWin()
        {
            if (CurrentState == GameState.Won || CurrentState == GameState.Lost)
            {
                return;
            }

            SetState(GameState.Won);
            SetObjective(string.Empty);
            AudioManager.Instance?.SetPoliceRadioActive(false);
            AudioManager.Instance?.PlayWinSfx();

            playerController?.SetMovementLocked(true);
            gameTimer?.StopTimer();
            timerHUD?.SetVisible(false);
            followCamera?.SetCursorLocked(false);
            UpdateTriggerBeacons(false, false, false, false);

            Debug.Log("[GameManager] Win triggered: Arrived safely home.");
            OnGameWon?.Invoke();
        }

        public void RestartCurrentScene()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
            else if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(0);
            }
            else
            {
                Debug.LogWarning("[GameManager] MainMenu scene is not in Build Settings; reloading current scene.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        private void BeginExposition()
        {
            SetState(GameState.Exposition);
            hasCompletedSuspicion = false;
            isProcessingStreetCross = false;

            playerController?.SetMovementLocked(true);
            stalkerAI?.HoldPosition();
            gameTimer?.ResetTimer();
            timerHUD?.SetVisible(false);
            SetObjective(string.Empty);
            UpdateTriggerBeacons(false, false, false, false);

            dialogueSystem.StartDialogue(
                StoryScriptData.ExpositionLines,
                staticCameraAnchor: null,
                returnCameraOnComplete: false,
                onComplete: () =>
                {
                    if (CurrentState == GameState.Lost) return;

                    SetState(GameState.WalkingSuspicion);
                    playerController?.SetMovementLocked(false);
                    followCamera?.SetCursorLocked(true);
                    gameTimer?.StartTimer();
                    timerHUD?.SetVisible(true);
                    stalkerAI?.StartFollowing();
                    SetObjective("Walk home along the street");
                    UpdateTriggerBeacons(suspicion: true, streetCross: false, localStore: false, home: false);
                });
        }

        private void HandleSuspicionBeat()
        {
            hasCompletedSuspicion = true;
            gameTimer?.PauseTimer();
            stalkerAI?.HoldPosition();

            System.Action onComplete = () =>
            {
                if (CurrentState == GameState.Lost) return;

                playerController?.SetMovementLocked(false);
                followCamera?.SetCursorLocked(true);
                gameTimer?.ResumeTimer();
                stalkerAI?.StartFollowing();
                SetObjective("Cross the street to check if he is following");
                UpdateTriggerBeacons(suspicion: false, streetCross: true, localStore: false, home: false);
            };

            if (dialogueSystem != null)
            {
                dialogueSystem.StartDialogue(
                    StoryScriptData.SuspicionLines,
                    staticCameraAnchor: null,
                    returnCameraOnComplete: false,
                    onComplete: onComplete);
            }
            else
            {
                onComplete();
            }
        }

        private IEnumerator ConfirmStalkerCrossingRoutine()
        {
            isProcessingStreetCross = true;
            hasCompletedSuspicion = true;
            suspicionTrigger?.SetBeaconActive(false);

            float waitElapsed = 0f;
            const float maxWaitSeconds = 2.5f;
            while (waitElapsed < maxWaitSeconds)
            {
                if (CurrentState == GameState.Lost || CurrentState == GameState.Won)
                {
                    isProcessingStreetCross = false;
                    yield break;
                }

                if (stalkerAI != null && stalkerAI.HasCrossedToWestSide(crosswalkCenterX))
                {
                    break;
                }

                waitElapsed += Time.deltaTime;
                yield return null;
            }

            if (CurrentState == GameState.Lost || CurrentState == GameState.Won)
            {
                isProcessingStreetCross = false;
                yield break;
            }

            SetState(GameState.StreetCrossed);
            isProcessingStreetCross = false;

            gameTimer?.PauseTimer();
            stalkerAI?.HoldPosition();

            System.Action onComplete = () =>
            {
                if (CurrentState == GameState.Lost) return;

                playerController?.SetMovementLocked(false);
                followCamera?.SetCursorLocked(true);
                gameTimer?.ResumeTimer();
                stalkerAI?.StartFollowing();
                SetObjective("Head to the lit local store ahead and find help");
                UpdateTriggerBeacons(suspicion: false, streetCross: false, localStore: true, home: false);
            };

            if (dialogueSystem != null)
            {
                dialogueSystem.StartDialogue(
                    StoryScriptData.StreetCrossConfirmedLines,
                    staticCameraAnchor: null,
                    returnCameraOnComplete: false,
                    onComplete: onComplete);
            }
            else
            {
                onComplete();
            }
        }

        private void HandleLocalStoreBeat()
        {
            SetState(GameState.StoreCutscene);
            SetObjective("Ask the woman outside the store for help");
            gameTimer?.PauseTimer();
            stalkerAI?.HoldPosition();
            UpdateTriggerBeacons(false, false, false, false);

            if (stalkerAI != null && Vector3.Distance(stalkerAI.transform.position, new Vector3(-42.5f, 0.05f, 56.2f)) < 11f)
            {
                stalkerAI.transform.SetPositionAndRotation(new Vector3(-45.5f, 0.05f, 44.0f), Quaternion.identity);
            }

            if (playerController != null)
            {
                Vector3 stagePos = new Vector3(-42.5f, 0.05f, 56.2f);
                Quaternion facingRot = storeWomanTransform != null
                    ? Quaternion.LookRotation((storeWomanTransform.position - stagePos).WithYZero().normalized, Vector3.up)
                    : Quaternion.LookRotation(Vector3.forward, Vector3.up);
                playerController.TeleportTo(stagePos, facingRot);
            }

            if (dialogueSystem != null)
            {
                dialogueSystem.StartDialogue(
                    StoryScriptData.StoreWomanHelpLines,
                    staticCameraAnchor: storeDialogueCamAnchor,
                    returnCameraOnComplete: false,
                    onComplete: OnStoreDialogueFinished);
            }
            else
            {
                OnStoreDialogueFinished();
            }
        }

        private void OnStoreDialogueFinished()
        {
            if (CurrentState == GameState.Lost)
            {
                return;
            }

            Debug.Log("[GameManager] Store dialogue finished.");
            OnStoreDialogueCompleted?.Invoke();

            if (phoneUIController != null)
            {
                SetState(GameState.PhoneOverlay);
                SetObjective("Share your live location with your friends");
                phoneUIController.ShowPhone(HandlePhoneLocationShared);
            }
            else
            {
                HandlePhoneLocationShared();
            }
        }

        private void HandlePhoneLocationShared()
        {
            if (CurrentState == GameState.Lost)
            {
                return;
            }

            SetState(GameState.PoliceCutscene);
            SetObjective("Wait for the police to arrive");
            AudioManager.Instance?.PlayDial();

            if (dialogueSystem != null)
            {
                dialogueSystem.StartDialogue(
                    StoryScriptData.StoreWomanCallsPoliceLines,
                    staticCameraAnchor: storeDialogueCamAnchor,
                    returnCameraOnComplete: false,
                    onComplete: () =>
                    {
                        if (CurrentState != GameState.Lost)
                        {
                            StartCoroutine(PoliceArrivalAndCaptureRoutine());
                        }
                    });
            }
            else
            {
                StartCoroutine(PoliceArrivalAndCaptureRoutine());
            }
        }

        private IEnumerator PoliceArrivalAndCaptureRoutine()
        {
            playerController?.SetMovementLocked(true);
            AudioManager.Instance?.SetPoliceRadioActive(true);

            if (screenFader != null)
            {
                yield return screenFader.FadeOut(0.75f);
            }

            if (CurrentState == GameState.Lost)
            {
                yield break;
            }

            // Stage exterior police arrival outside Police_station_prefab
            Vector3 policePos = new Vector3(-73.5f, 0.05f, 52.5f);
            if (policeNpcObject != null)
            {
                policeNpcObject.SetActive(true);
                policeNpcObject.transform.SetPositionAndRotation(policePos, Quaternion.Euler(0f, 90f, 0f));
            }

            if (stalkerAI != null)
            {
                stalkerAI.Capture(new Vector3(-74.8f, 0.05f, 51.2f), Quaternion.Euler(0f, 35f, 0f));
            }

            if (playerController != null)
            {
                Vector3 mcPos = new Vector3(-71.8f, 0.05f, 53.3f);
                Vector3 lookTarget = policeNpcObject != null ? policeNpcObject.transform.position : policePos;
                Quaternion mcRot = Quaternion.LookRotation((lookTarget - mcPos).WithYZero().normalized, Vector3.up);
                playerController.TeleportTo(mcPos, mcRot);
            }

            if (policeDialogueCamAnchor != null)
            {
                followCamera?.EnterStaticAngle(policeDialogueCamAnchor);
            }

            if (screenFader != null)
            {
                yield return screenFader.FadeIn(0.75f);
            }

            AudioManager.Instance?.PlayWalkieTalkie();

            if (dialogueSystem != null)
            {
                SetObjective("Speak with the police officer");
                bool policeDialogueDone = false;
                dialogueSystem.StartDialogue(
                    StoryScriptData.PoliceArrivalLines,
                    staticCameraAnchor: policeDialogueCamAnchor,
                    returnCameraOnComplete: false,
                    onComplete: () => policeDialogueDone = true);

                yield return new WaitUntil(() => policeDialogueDone || CurrentState == GameState.Lost);
            }

            if (CurrentState == GameState.Lost)
            {
                yield break;
            }

            if (screenFader != null)
            {
                AudioManager.Instance?.PlayWalkieTalkie();
                yield return screenFader.FadeOut(0.75f);
                yield return screenFader.ShowNarration(StoryScriptData.PoliceEscortNarration, 0.6f, 6.0f);
            }

            AudioManager.Instance?.SetPoliceRadioActive(false);

            // Threat neutralized: remove captured stalker, stop/hide timer, stage MC for safe walk home
            if (stalkerAI != null)
            {
                stalkerAI.gameObject.SetActive(false);
            }

            gameTimer?.StopTimer();
            timerHUD?.SetVisible(false);

            if (playerController != null)
            {
                playerController.TeleportTo(safeWalkHomeSpawnPos, Quaternion.identity);
            }

            followCamera?.AlignBehindTarget();
            followCamera?.ReturnToFollow(true);

            if (screenFader != null)
            {
                yield return screenFader.FadeIn(0.75f);
            }

            SetState(GameState.SafeWalkHome);
            SetObjective("Walk safely home");
            playerController?.SetMovementLocked(false);
            UpdateTriggerBeacons(suspicion: false, streetCross: false, localStore: false, home: true);
        }

        private void SetObjective(string text)
        {
            CurrentObjective = text;
            objectiveHUD?.SetObjective(text);
            OnObjectiveChanged?.Invoke(text);
        }

        private void UpdateTriggerBeacons(bool suspicion, bool streetCross, bool localStore, bool home)
        {
            suspicionTrigger?.SetBeaconActive(suspicion);
            streetCrossTrigger?.SetBeaconActive(streetCross);
            localStoreTrigger?.SetBeaconActive(localStore);
            homeSafeZoneTrigger?.SetBeaconActive(home);
        }

        private void HandlePlayerCaught()
        {
            TriggerLose("The stalker caught up to you before you could reach help.");
        }

        private void HandleTimeExpired()
        {
            TriggerLose("You ran out of time before reaching safety.");
        }

        private void ResolveMissingReferences()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
            if (followCamera == null) followCamera = FindFirstObjectByType<FollowCamera>();
            if (stalkerAI == null) stalkerAI = FindFirstObjectByType<StalkerAI>();
            if (gameTimer == null) gameTimer = FindFirstObjectByType<GameTimer>();
            if (timerHUD == null) timerHUD = FindFirstObjectByType<TimerHUD>();
            if (objectiveHUD == null) objectiveHUD = FindFirstObjectByType<ObjectiveHUD>();
            if (dialogueSystem == null) dialogueSystem = FindFirstObjectByType<DialogueSystem>();
            if (phoneUIController == null) phoneUIController = FindFirstObjectByType<PhoneUIController>();
            if (screenFader == null) screenFader = FindFirstObjectByType<ScreenFader>();
        }
    }

    internal static class Vector3Extensions
    {
        public static Vector3 WithYZero(this Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
        }
    }
}
