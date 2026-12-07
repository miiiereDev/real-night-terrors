using System.Collections;
using RealNightTerrors.Core;
using TMPro;
using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Fullscreen fade overlay with centered narration card support for clean exterior
    /// transitions such as the police arrival and station escort sequence.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup fadeCanvasGroup;
        [SerializeField] private GameObject narrationContainer;
        [SerializeField] private TMP_Text narrationText;
        [SerializeField] private TMP_Text narrationContinueText;

        private void Awake()
        {
            SetAlphaImmediate(0f);
        }

        public void SetAlphaImmediate(float alpha)
        {
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = Mathf.Clamp01(alpha);
                fadeCanvasGroup.blocksRaycasts = alpha > 0.01f;
            }

            if (narrationContainer != null)
            {
                narrationContainer.SetActive(false);
            }
        }

        public IEnumerator FadeOut(float duration = 0.75f)
        {
            if (narrationContainer != null)
            {
                narrationContainer.SetActive(false);
            }

            yield return FadeTo(1f, duration);
        }

        public IEnumerator FadeIn(float duration = 0.75f)
        {
            if (narrationContainer != null)
            {
                narrationContainer.SetActive(false);
            }

            yield return FadeTo(0f, duration);
        }

        public IEnumerator ShowNarration(string message, float minWaitSeconds = 0.6f, float autoContinueSeconds = 5.5f)
        {
            if (fadeCanvasGroup != null)
            {
                fadeCanvasGroup.alpha = 1f;
                fadeCanvasGroup.blocksRaycasts = true;
            }

            if (narrationContainer != null)
            {
                narrationContainer.SetActive(true);
            }

            if (narrationText != null)
            {
                narrationText.text = message ?? string.Empty;
            }

            if (narrationContinueText != null)
            {
                narrationContinueText.text = "Click or press Space to continue";
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            float elapsed = 0f;
            while (elapsed < autoContinueSeconds)
            {
                elapsed += Time.unscaledDeltaTime;

                if (elapsed >= minWaitSeconds &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)))
                {
                    AudioManager.Instance?.PlayDialogueAdvance();
                    break;
                }

                yield return null;
            }

            if (narrationContainer != null)
            {
                narrationContainer.SetActive(false);
            }
        }

        private IEnumerator FadeTo(float targetAlpha, float duration)
        {
            if (fadeCanvasGroup == null)
            {
                yield break;
            }

            float startAlpha = fadeCanvasGroup.alpha;
            if (targetAlpha > 0.01f)
            {
                fadeCanvasGroup.blocksRaycasts = true;
            }

            if (duration <= 0.001f)
            {
                fadeCanvasGroup.alpha = targetAlpha;
                fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.01f;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                fadeCanvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                yield return null;
            }

            fadeCanvasGroup.alpha = targetAlpha;
            fadeCanvasGroup.blocksRaycasts = targetAlpha > 0.01f;
        }
    }
}
