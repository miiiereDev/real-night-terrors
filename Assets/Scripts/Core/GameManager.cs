using System;
using RealNightTerrors.AI;
using RealNightTerrors.Player;
using RealNightTerrors.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealNightTerrors.Core
{
    /// <summary>
    /// Central state machine orchestrating player, camera, stalker AI, timer,
    /// and win/lose transitions across Real Night Terrors.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Core References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private StalkerAI stalkerAI;
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private TimerHUD timerHUD;

        [Header("Milestone 2 Fallback Lose UI")]
        [SerializeField] private GameObject loseFallbackPanel;
        [SerializeField] private TMP_Text loseFallbackReasonText;

        [Header("Flow Mode")]
        [Tooltip("Active in Milestone 2 for direct Stalker & Timer testing; disabled once Milestone 3 Exposition dialogue is wired.")]
        [SerializeField] private bool startImmediateChase = true;

        public GameState CurrentState { get; private set; } = GameState.Exposition;
        public string LastLoseReason { get; private set; }

        public PlayerController PlayerController => playerController;
        public FollowCamera FollowCamera => followCamera;
        public StalkerAI StalkerAI => stalkerAI;
        public GameTimer GameTimer => gameTimer;
        public TimerHUD TimerHUD => timerHUD;

        public event Action<GameState> OnStateChanged;
        public event Action<string> OnGameLost;
        public event Action OnGameWon;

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
            if (loseFallbackPanel != null)
            {
                loseFallbackPanel.SetActive(false);
            }

            if (startImmediateChase)
            {
                SetState(GameState.WalkingSuspicion);
                playerController?.SetMovementLocked(false);
                followCamera?.SetCursorLocked(true);
                gameTimer?.StartTimer();
                timerHUD?.SetVisible(true);
                stalkerAI?.StartFollowing();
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

        public void TriggerLose(string reason)
        {
            if (CurrentState == GameState.Lost || CurrentState == GameState.Won)
            {
                return;
            }

            LastLoseReason = reason;
            SetState(GameState.Lost);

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

            playerController?.SetMovementLocked(true);
            gameTimer?.StopTimer();
            timerHUD?.SetVisible(false);
            followCamera?.SetCursorLocked(false);

            Debug.Log("[GameManager] Win triggered: Arrived safely home.");
            OnGameWon?.Invoke();
        }

        public void RestartCurrentScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(0);
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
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
        }
    }
}
