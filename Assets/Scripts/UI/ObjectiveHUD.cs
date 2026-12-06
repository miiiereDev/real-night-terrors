using RealNightTerrors.Core;
using TMPro;
using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Top-left HUD badge displaying the player's current story objective
    /// with smooth fade transitions as narrative beats advance.
    /// </summary>
    public class ObjectiveHUD : MonoBehaviour
    {
        [SerializeField] private GameManager gameManager;
        [SerializeField] private GameObject objectiveContainer;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private float fadeSpeed = 6f;

        private float targetAlpha;

        private void Awake()
        {
            if (objectiveContainer == null)
            {
                objectiveContainer = gameObject;
            }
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
                gameManager.OnObjectiveChanged += SetObjective;
                SetObjective(gameManager.CurrentObjective);
            }
            else
            {
                SetVisible(false);
            }
        }

        private void OnDestroy()
        {
            if (gameManager != null)
            {
                gameManager.OnObjectiveChanged -= SetObjective;
            }
        }

        private void Update()
        {
            if (canvasGroup == null)
            {
                return;
            }

            if (!Mathf.Approximately(canvasGroup.alpha, targetAlpha))
            {
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, targetAlpha, Time.unscaledDeltaTime * fadeSpeed);
            }

            if (targetAlpha <= 0.01f && canvasGroup.alpha <= 0.01f && objectiveContainer != null && objectiveContainer.activeSelf)
            {
                objectiveContainer.SetActive(false);
            }
        }

        public void SetObjective(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                targetAlpha = 0f;
                if (canvasGroup == null)
                {
                    SetVisible(false);
                }
                return;
            }

            if (objectiveContainer != null && !objectiveContainer.activeSelf)
            {
                objectiveContainer.SetActive(true);
            }

            if (objectiveText != null)
            {
                objectiveText.text = text;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = Mathf.Min(canvasGroup.alpha, 0.35f);
                targetAlpha = 1f;
            }
        }

        public void SetVisible(bool visible)
        {
            targetAlpha = visible ? 1f : 0f;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = visible ? 1f : 0f;
            }

            if (objectiveContainer != null)
            {
                objectiveContainer.SetActive(visible);
            }
        }
    }
}
