using RealNightTerrors.Core;
using RealNightTerrors.Player;
using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Controls top-left minimap visibility (active gameplay only) and keeps the
    /// gold objective marker synced to the current active StoryTrigger.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private Camera minimapCamera;
        [SerializeField] private GameObject minimapPanel;
        [SerializeField] private Transform objectiveMarker;

        [Header("Objective Marker")]
        [SerializeField] private float objectiveMarkerHeight = 31f;
        [SerializeField] private float objectivePulseSpeed = 4.5f;
        [SerializeField] private float objectiveBaseScale = 2.8f;

        private bool? lastVisibility;

        private void Start()
        {
            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null
                    ? GameManager.Instance
                    : FindFirstObjectByType<GameManager>();
            }

            if (followCamera == null)
            {
                followCamera = gameManager != null && gameManager.FollowCamera != null
                    ? gameManager.FollowCamera
                    : FindFirstObjectByType<FollowCamera>();
            }

            if (minimapPanel == gameObject)
            {
                Debug.LogWarning("[MinimapController] minimapPanel should be a child object so MinimapController stays active to toggle visibility.");
            }

            UpdateMinimapState();
        }

        private void LateUpdate()
        {
            UpdateMinimapState();
        }

        private void UpdateMinimapState()
        {
            bool shouldShow = ShouldDisplayMinimap();

            if (!lastVisibility.HasValue || lastVisibility.Value != shouldShow)
            {
                lastVisibility = shouldShow;
                if (minimapPanel != null)
                {
                    minimapPanel.SetActive(shouldShow);
                }

                if (minimapCamera != null)
                {
                    minimapCamera.enabled = shouldShow;
                }
            }

            UpdateObjectiveMarker(shouldShow);
        }

        private bool ShouldDisplayMinimap()
        {
            if (gameManager == null)
            {
                return false;
            }

            GameState state = gameManager.CurrentState;
            bool isWalkingPhase = state == GameState.WalkingSuspicion
                || state == GameState.StreetCrossed
                || state == GameState.SafeWalkHome;

            if (!isWalkingPhase)
            {
                return false;
            }

            if (followCamera != null && followCamera.IsInCutsceneAngle)
            {
                return false;
            }

            if (gameManager.PhoneUIController != null && gameManager.PhoneUIController.IsOpen)
            {
                return false;
            }

            if (gameManager.DialogueSystem != null && gameManager.DialogueSystem.IsActive)
            {
                return false;
            }

            return true;
        }

        private void UpdateObjectiveMarker(bool minimapVisible)
        {
            if (objectiveMarker == null)
            {
                return;
            }

            Transform activeTarget = minimapVisible && gameManager != null
                ? gameManager.GetActiveObjectiveTarget()
                : null;

            if (activeTarget == null)
            {
                if (objectiveMarker.gameObject.activeSelf)
                {
                    objectiveMarker.gameObject.SetActive(false);
                }
                return;
            }

            if (!objectiveMarker.gameObject.activeSelf)
            {
                objectiveMarker.gameObject.SetActive(true);
            }

            objectiveMarker.position = new Vector3(
                activeTarget.position.x,
                objectiveMarkerHeight,
                activeTarget.position.z);

            float pulse = 1.0f + 0.16f * Mathf.Sin(Time.unscaledTime * objectivePulseSpeed);
            float scaleXZ = objectiveBaseScale * pulse;
            objectiveMarker.localScale = new Vector3(scaleXZ, 0.08f, scaleXZ);
        }
    }
}
