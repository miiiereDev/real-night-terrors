using RealNightTerrors.Core;
using TMPro;
using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Displays the GameTimer countdown formatted as MM:SS in the HUD
    /// with a pulsing warning color when time drops below the threshold.
    /// </summary>
    public class TimerHUD : MonoBehaviour
    {
        [SerializeField] private GameTimer gameTimer;
        [SerializeField] private GameObject timerContainer;
        [SerializeField] private TMP_Text timerText;

        [Header("Styling")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color warningColor = new Color(1f, 0.28f, 0.24f, 1f);
        [SerializeField] private float warningThresholdSeconds = 30f;

        private readonly Color warningPulseAccent = new Color(1f, 0.65f, 0.25f, 1f);

        private void Awake()
        {
            if (timerContainer == null)
            {
                timerContainer = gameObject;
            }

            if (gameTimer == null)
            {
                gameTimer = FindFirstObjectByType<GameTimer>();
            }
        }

        private void OnEnable()
        {
            if (gameTimer == null)
            {
                gameTimer = FindFirstObjectByType<GameTimer>();
            }

            if (gameTimer != null)
            {
                gameTimer.OnTimeUpdated += HandleTimeUpdated;
                HandleTimeUpdated(gameTimer.RemainingSeconds);
            }
        }

        private void OnDisable()
        {
            if (gameTimer != null)
            {
                gameTimer.OnTimeUpdated -= HandleTimeUpdated;
            }
        }

        private void Update()
        {
            if (timerText == null || gameTimer == null)
            {
                return;
            }

            if (timerContainer != null && !timerContainer.activeInHierarchy)
            {
                return;
            }

            if (gameTimer.IsExpired || gameTimer.RemainingSeconds <= 0f)
            {
                timerText.color = warningColor;
                return;
            }

            if (gameTimer.IsRunning && gameTimer.RemainingSeconds <= warningThresholdSeconds)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
                timerText.color = Color.Lerp(warningColor, warningPulseAccent, pulse);
            }
            else
            {
                timerText.color = normalColor;
            }
        }

        public void SetVisible(bool visible)
        {
            if (timerContainer != null)
            {
                timerContainer.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        private void HandleTimeUpdated(float remainingSeconds)
        {
            if (timerText == null)
            {
                return;
            }

            int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            timerText.text = $"{minutes:00}:{seconds:00}";
        }
    }
}
