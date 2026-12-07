using RealNightTerrors.Core;
using RealNightTerrors.Player;
using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Displays an animated glowing ground ring and bobbing/rotating floating chevron-diamond
    /// marker at the active story objective during gameplay walking phases.
    /// </summary>
    public class ObjectiveBeacon : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private GameObject beaconVisualRoot;
        [SerializeField] private Transform groundRingTransform;
        [SerializeField] private Transform floatingMarkerTransform;

        [Header("Animation")]
        [SerializeField] private float groundRingY = 0.08f;
        [SerializeField] private float floatingBaseHeight = 2.15f;
        [SerializeField] private float bobAmplitude = 0.22f;
        [SerializeField] private float bobSpeed = 2.6f;
        [SerializeField] private float rotateSpeed = 55f;
        [SerializeField] private float ringBaseScale = 3.0f;
        [SerializeField] private float ringPulseAmplitude = 0.10f;
        [SerializeField] private float ringPulseSpeed = 2.4f;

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

            if (beaconVisualRoot != null)
            {
                beaconVisualRoot.SetActive(false);
            }
        }

        private void LateUpdate()
        {
            if (beaconVisualRoot == null)
            {
                return;
            }

            Transform target = ShouldDisplayBeacon()
                ? gameManager.GetActiveObjectiveTarget()
                : null;

            if (target == null)
            {
                if (beaconVisualRoot.activeSelf)
                {
                    beaconVisualRoot.SetActive(false);
                }
                return;
            }

            if (!beaconVisualRoot.activeSelf)
            {
                beaconVisualRoot.SetActive(true);
            }

            transform.position = new Vector3(target.position.x, 0f, target.position.z);

            if (groundRingTransform != null)
            {
                groundRingTransform.localPosition = new Vector3(0f, groundRingY, 0f);
                float ringScale = ringBaseScale * (1f + ringPulseAmplitude * Mathf.Sin(Time.unscaledTime * ringPulseSpeed));
                groundRingTransform.localScale = new Vector3(ringScale, ringScale, 1f);
            }

            if (floatingMarkerTransform != null)
            {
                float y = floatingBaseHeight + bobAmplitude * Mathf.Sin(Time.unscaledTime * bobSpeed);
                floatingMarkerTransform.localPosition = new Vector3(0f, y, 0f);
                floatingMarkerTransform.Rotate(0f, rotateSpeed * Time.deltaTime, 0f, Space.Self);
            }
        }

        private bool ShouldDisplayBeacon()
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
    }
}
