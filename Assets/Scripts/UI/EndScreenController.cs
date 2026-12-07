using RealNightTerrors.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Manages the Win Screen (with safety tips recap) and Lose Screen overlays
    /// in SampleScene, wiring Play Again / Retry and Main Menu navigation.
    /// </summary>
    public class EndScreenController : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;

        [Header("Win Screen")]
        [SerializeField] private GameObject winPanel;
        [SerializeField] private Button winPlayAgainButton;
        [SerializeField] private Button winMainMenuButton;

        [Header("Lose Screen")]
        [SerializeField] private GameObject losePanel;
        [SerializeField] private TMP_Text loseReasonText;
        [SerializeField] private Button loseRetryButton;
        [SerializeField] private Button loseMainMenuButton;

        private void Awake()
        {
            if (winPlayAgainButton != null) winPlayAgainButton.onClick.AddListener(HandlePlayAgain);
            if (winMainMenuButton != null) winMainMenuButton.onClick.AddListener(HandleMainMenu);
            if (loseRetryButton != null) loseRetryButton.onClick.AddListener(HandlePlayAgain);
            if (loseMainMenuButton != null) loseMainMenuButton.onClick.AddListener(HandleMainMenu);

            if (winPanel != null) winPanel.SetActive(false);
            if (losePanel != null) losePanel.SetActive(false);
        }

        private void Start()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null
                    ? GameManager.Instance
                    : FindFirstObjectByType<GameManager>();
            }

            if (gameManager != null)
            {
                gameManager.OnGameWon += HandleGameWon;
                gameManager.OnGameLost += HandleGameLost;
            }
        }

        private void OnDestroy()
        {
            if (winPlayAgainButton != null) winPlayAgainButton.onClick.RemoveListener(HandlePlayAgain);
            if (winMainMenuButton != null) winMainMenuButton.onClick.RemoveListener(HandleMainMenu);
            if (loseRetryButton != null) loseRetryButton.onClick.RemoveListener(HandlePlayAgain);
            if (loseMainMenuButton != null) loseMainMenuButton.onClick.RemoveListener(HandleMainMenu);

            if (gameManager != null)
            {
                gameManager.OnGameWon -= HandleGameWon;
                gameManager.OnGameLost -= HandleGameLost;
            }
        }

        private void HandleGameWon()
        {
            if (losePanel != null) losePanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandleGameLost(string reason)
        {
            if (winPanel != null) winPanel.SetActive(false);
            if (losePanel != null) losePanel.SetActive(true);

            if (loseReasonText != null)
            {
                loseReasonText.text = string.IsNullOrEmpty(reason)
                    ? "You did not make it to safety in time."
                    : reason;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void HandlePlayAgain()
        {
            AudioManager.Instance?.PlayClick();
            if (gameManager != null)
            {
                gameManager.RestartCurrentScene();
            }
        }

        private void HandleMainMenu()
        {
            AudioManager.Instance?.PlayClick();
            if (gameManager != null)
            {
                gameManager.ReturnToMainMenu();
            }
        }
    }
}
