using UnityEngine;
using UnityEngine.EventSystems;

namespace RealNightTerrors.Player
{
    /// <summary>
    /// Smooth third-person follow camera with mouse-look orbit, wall-clip collision clamping,
    /// cursor lock management, and static angle cuts for NPC dialogue cutscenes.
    /// </summary>
    public class FollowCamera : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.55f, 0f);

        [Header("Orbit & Collision")]
        [SerializeField] private float distance = 3.6f;
        [SerializeField] private float minDistance = 0.85f;
        [SerializeField] private float cameraRadius = 0.25f;
        [SerializeField] private float followSmoothTime = 0.06f;
        [SerializeField] private float mouseSensitivity = 2.2f;
        [SerializeField] private float minPitch = -15f;
        [SerializeField] private float maxPitch = 45f;
        [SerializeField] private LayerMask collisionMask = ~0;

        [Header("Cursor & Cutscenes")]
        [SerializeField] private bool lockCursorOnStart = true;
        [SerializeField] private float returnBlendDuration = 0.45f;

        private float yaw;
        private float pitch = 14f;
        private Vector3 followVelocity;
        private bool gameplayCursorDesired;

        private Transform activeCutsceneAnchor;
        private bool isReturningFromCutscene;
        private float returnBlendElapsed;
        private Vector3 returnStartPos;
        private Quaternion returnStartRot;

        public bool IsInCutsceneAngle { get; private set; }

        private void Start()
        {
            if (target != null)
            {
                AlignBehindTarget();
            }

            SetCursorLocked(lockCursorOnStart);
        }

        private void LateUpdate()
        {
            if (IsInCutsceneAngle)
            {
                if (activeCutsceneAnchor != null)
                {
                    transform.SetPositionAndRotation(activeCutsceneAnchor.position, activeCutsceneAnchor.rotation);
                }
                return;
            }

            HandleCursorReacquisition();

            if (target == null)
            {
                return;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += Input.GetAxis("Mouse X") * mouseSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            Vector3 pivot = target.position + targetOffset;
            Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredDirection = orbitRotation * Vector3.back;
            float resolvedDistance = ResolveCollisionDistance(pivot, desiredDirection);
            Vector3 desiredPosition = pivot + desiredDirection * resolvedDistance;

            if (isReturningFromCutscene)
            {
                returnBlendElapsed += Time.deltaTime;
                float t = returnBlendDuration > 0.001f
                    ? Mathf.Clamp01(returnBlendElapsed / returnBlendDuration)
                    : 1f;
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                Vector3 lookDir = pivot - desiredPosition;
                Quaternion desiredRotation = lookDir.sqrMagnitude > 0.001f
                    ? Quaternion.LookRotation(lookDir.normalized, Vector3.up)
                    : orbitRotation;

                transform.position = Vector3.Lerp(returnStartPos, desiredPosition, smoothT);
                transform.rotation = Quaternion.Slerp(returnStartRot, desiredRotation, smoothT);

                if (t >= 1f)
                {
                    isReturningFromCutscene = false;
                    followVelocity = Vector3.zero;
                }
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref followVelocity, followSmoothTime);
            transform.LookAt(pivot);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            if (target != null)
            {
                AlignBehindTarget();
            }
        }

        public void AlignBehindTarget()
        {
            if (target == null)
            {
                return;
            }

            yaw = target.eulerAngles.y;
            pitch = 14f;
        }

        public void SetCursorLocked(bool locked)
        {
            gameplayCursorDesired = locked;
            ApplyCursorState(locked);
        }

        public void EnterStaticAngle(Transform cameraAnchor)
        {
            if (cameraAnchor == null)
            {
                return;
            }

            IsInCutsceneAngle = true;
            isReturningFromCutscene = false;
            activeCutsceneAnchor = cameraAnchor;
            transform.SetPositionAndRotation(cameraAnchor.position, cameraAnchor.rotation);
            ApplyCursorState(false);
        }

        public void ReturnToFollow(bool relockCursor = true)
        {
            IsInCutsceneAngle = false;
            activeCutsceneAnchor = null;
            isReturningFromCutscene = true;
            returnBlendElapsed = 0f;
            returnStartPos = transform.position;
            returnStartRot = transform.rotation;

            SetCursorLocked(relockCursor);
        }

        private void HandleCursorReacquisition()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && Cursor.lockState == CursorLockMode.Locked)
            {
                ApplyCursorState(false);
                return;
            }

            if (gameplayCursorDesired && Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                {
                    return;
                }

                ApplyCursorState(true);
            }
        }

        private static void ApplyCursorState(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private float ResolveCollisionDistance(Vector3 pivot, Vector3 direction)
        {
            RaycastHit[] hits = Physics.SphereCastAll(
                pivot,
                cameraRadius,
                direction,
                distance,
                collisionMask,
                QueryTriggerInteraction.Ignore);

            float closest = distance;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTransform = hits[i].transform;
                if (target != null && (hitTransform == target || hitTransform.IsChildOf(target)))
                {
                    continue;
                }

                if (hits[i].distance < closest)
                {
                    closest = hits[i].distance;
                }
            }

            return Mathf.Clamp(closest, minDistance, distance);
        }
    }
}
