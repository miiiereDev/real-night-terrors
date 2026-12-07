using System;
using RealNightTerrors.Core;
using RealNightTerrors.Player;
using TMPro;
using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Reusable linear dialogue controller with typewriter reveal, Space/Enter/Click advance,
    /// optional static camera cut support, player movement lock, and the Four-Finger Signal callout.
    /// </summary>
    public class DialogueSystem : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject dialoguePanel;
        [SerializeField] private TMP_Text speakerNameText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private TMP_Text continuePromptText;
        [SerializeField] private GameObject fourFingerCalloutPanel;

        [Header("Gameplay References")]
        [SerializeField] private PlayerController playerController;
        [SerializeField] private FollowCamera followCamera;

        [Header("Playback")]
        [SerializeField] private float charactersPerSecond = 50f;

        private DialogueLine[] currentLines;
        private int currentIndex;
        private float revealProgress;
        private int totalCharacters;
        private bool isTyping;
        private float inputBlockTimer;
        private bool usedStaticCamera;
        private bool returnCameraWhenFinished;
        private Action onDialogueComplete;

        public bool IsActive { get; private set; }

        private void Awake()
        {
            if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
            if (followCamera == null) followCamera = FindFirstObjectByType<FollowCamera>();

            HideImmediate();
        }

        private void Update()
        {
            if (!IsActive || currentLines == null || currentLines.Length == 0)
            {
                return;
            }

            if (inputBlockTimer > 0f)
            {
                inputBlockTimer -= Time.unscaledDeltaTime;
            }

            if (isTyping && bodyText != null)
            {
                revealProgress += Time.unscaledDeltaTime * charactersPerSecond;
                int visibleCount = Mathf.Clamp(Mathf.FloorToInt(revealProgress), 0, totalCharacters);
                bodyText.maxVisibleCharacters = visibleCount;

                if (visibleCount >= totalCharacters)
                {
                    isTyping = false;
                    UpdatePromptText(false);
                }
            }

            if (inputBlockTimer <= 0f &&
                (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0)))
            {
                AudioManager.Instance?.PlayDialogueAdvance();
                if (isTyping)
                {
                    CompleteCurrentLine();
                }
                else
                {
                    AdvanceLine();
                }
            }
        }

        public void StartDialogue(
            DialogueLine[] lines,
            Transform staticCameraAnchor = null,
            bool returnCameraOnComplete = true,
            Action onComplete = null)
        {
            if (lines == null || lines.Length == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (playerController == null) playerController = FindFirstObjectByType<PlayerController>();
            if (followCamera == null) followCamera = FindFirstObjectByType<FollowCamera>();

            currentLines = lines;
            currentIndex = 0;
            onDialogueComplete = onComplete;
            returnCameraWhenFinished = returnCameraOnComplete;
            usedStaticCamera = staticCameraAnchor != null;
            IsActive = true;
            inputBlockTimer = 0.18f;

            playerController?.SetMovementLocked(true);

            if (staticCameraAnchor != null)
            {
                followCamera?.EnterStaticAngle(staticCameraAnchor);
            }
            else
            {
                followCamera?.SetCursorLocked(false);
            }

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(true);
            }

            DisplayLine(0);
        }

        public void HideImmediate()
        {
            IsActive = false;
            isTyping = false;
            currentLines = null;
            onDialogueComplete = null;

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            if (fourFingerCalloutPanel != null)
            {
                fourFingerCalloutPanel.SetActive(false);
            }
        }

        private void DisplayLine(int index)
        {
            DialogueLine line = currentLines[index];

            if (speakerNameText != null)
            {
                speakerNameText.text = string.IsNullOrEmpty(line.speakerName) ? "Narration" : line.speakerName;
            }

            if (fourFingerCalloutPanel != null)
            {
                fourFingerCalloutPanel.SetActive(line.showFourFingerCallout);
            }

            if (bodyText != null)
            {
                bodyText.text = line.text ?? string.Empty;
                bodyText.ForceMeshUpdate();
                totalCharacters = (bodyText.textInfo != null && bodyText.textInfo.characterCount > 0)
                    ? bodyText.textInfo.characterCount
                    : bodyText.text.Length;
                revealProgress = 0f;
                bodyText.maxVisibleCharacters = 0;
                isTyping = totalCharacters > 0;
            }
            else
            {
                totalCharacters = 0;
                isTyping = false;
            }

            UpdatePromptText(isTyping);
        }

        private void CompleteCurrentLine()
        {
            isTyping = false;
            if (bodyText != null)
            {
                bodyText.maxVisibleCharacters = totalCharacters;
            }

            UpdatePromptText(false);
        }

        private void AdvanceLine()
        {
            currentIndex++;
            if (currentIndex < currentLines.Length)
            {
                DisplayLine(currentIndex);
                return;
            }

            FinishDialogue();
        }

        private void FinishDialogue()
        {
            IsActive = false;
            isTyping = false;
            currentLines = null;

            if (dialoguePanel != null)
            {
                dialoguePanel.SetActive(false);
            }

            if (fourFingerCalloutPanel != null)
            {
                fourFingerCalloutPanel.SetActive(false);
            }

            if (usedStaticCamera && returnCameraWhenFinished)
            {
                followCamera?.ReturnToFollow(true);
            }

            Action callback = onDialogueComplete;
            onDialogueComplete = null;
            callback?.Invoke();
        }

        private void UpdatePromptText(bool typing)
        {
            if (continuePromptText != null)
            {
                continuePromptText.text = typing
                    ? "Click or press Space to skip"
                    : "Click or press Space to continue";
            }
        }
    }
}
