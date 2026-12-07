using UnityEngine;

namespace RealNightTerrors.Player
{
    /// <summary>
    /// Camera-relative third-person movement controller for the main character.
    /// Drives CharacterController movement, smooth rotation, Stand/Walk Animator states,
    /// optional brisk-walk pacing, and an input lock for dialogue/phone overlays.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Player Movement (Safe to Tweak)")]
        [Tooltip("Normal walking speed in meters per second.")]
        [SerializeField] private float walkSpeed = 3.2f;
        [Tooltip("Faster walking speed while holding Left or Right Shift.")]
        [SerializeField] private float briskWalkSpeed = 4.6f;
        [Tooltip("How quickly the character turns toward the movement direction.")]
        [SerializeField] private float rotationSpeed = 12f;
        [Tooltip("Downward gravity keeping the character grounded on sidewalks and roads.")]
        [SerializeField] private float gravity = -20f;

        [Header("Animation")]
        [Tooltip("Animator controlling Stand and Walk clips.")]
        [SerializeField] private Animator animator;
        [SerializeField] private string isWalkingBoolParam = "IsWalking";
        [SerializeField] private string legacyIntParam = "femaleInteger";
        [Tooltip("Playback speed of the Walk animation during normal walking.")]
        [SerializeField] private float walkAnimSpeed = 1.0f;
        [Tooltip("Playback speed of the Walk animation while holding Shift.")]
        [SerializeField] private float briskAnimSpeed = 1.35f;

        [Header("References (Auto-Assigned)")]
        [Tooltip("Main Camera transform used for camera-relative WASD movement.")]
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private float verticalVelocity;
        private bool hasBoolParam;
        private bool hasLegacyIntParam;

        public bool IsMovementLocked { get; private set; }
        public bool IsMoving { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            CacheAnimatorParameters();
        }

        private void Update()
        {
            if (controller == null || !controller.enabled)
            {
                return;
            }

            ApplyGravityTick();

            if (IsMovementLocked)
            {
                controller.Move(new Vector3(0f, verticalVelocity, 0f) * Time.deltaTime);
                IsMoving = false;
                UpdateAnimation(false, false);
                return;
            }

            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");

            Vector3 moveDirection = ComputeCameraRelativeDirection(horizontal, vertical);
            bool hasInput = moveDirection.sqrMagnitude > 0.001f;
            bool isBrisk = hasInput && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
            float currentSpeed = isBrisk ? briskWalkSpeed : walkSpeed;

            if (hasInput)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            Vector3 velocity = moveDirection * currentSpeed;
            velocity.y = verticalVelocity;
            controller.Move(velocity * Time.deltaTime);

            IsMoving = hasInput;
            UpdateAnimation(hasInput, isBrisk);
        }

        public void SetMovementLocked(bool locked)
        {
            IsMovementLocked = locked;
            if (locked)
            {
                IsMoving = false;
                UpdateAnimation(false, false);
            }
        }

        public void SetCameraTransform(Transform cam)
        {
            cameraTransform = cam;
        }

        public void TeleportTo(Vector3 position, Quaternion rotation)
        {
            if (controller == null)
            {
                controller = GetComponent<CharacterController>();
            }

            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            verticalVelocity = 0f;
            controller.enabled = wasEnabled;
            IsMoving = false;
            UpdateAnimation(false, false);
        }

        private void ApplyGravityTick()
        {
            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
            }
        }

        private Vector3 ComputeCameraRelativeDirection(float horizontal, float vertical)
        {
            if (Mathf.Abs(horizontal) < 0.01f && Mathf.Abs(vertical) < 0.01f)
            {
                return Vector3.zero;
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;

            forward.y = 0f;
            right.y = 0f;

            if (forward.sqrMagnitude > 0.0001f)
            {
                forward.Normalize();
            }
            else
            {
                forward = Vector3.forward;
            }

            if (right.sqrMagnitude > 0.0001f)
            {
                right.Normalize();
            }
            else
            {
                right = Vector3.right;
            }

            Vector3 combined = forward * vertical + right * horizontal;
            return combined.sqrMagnitude > 1f ? combined.normalized : combined;
        }

        private void CacheAnimatorParameters()
        {
            hasBoolParam = false;
            hasLegacyIntParam = false;

            if (animator == null)
            {
                return;
            }

            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Bool && param.name == isWalkingBoolParam)
                {
                    hasBoolParam = true;
                }
                else if (param.type == AnimatorControllerParameterType.Int && param.name == legacyIntParam)
                {
                    hasLegacyIntParam = true;
                }
            }
        }

        private void UpdateAnimation(bool walking, bool brisk)
        {
            if (animator == null)
            {
                return;
            }

            if (hasBoolParam)
            {
                animator.SetBool(isWalkingBoolParam, walking);
            }

            if (hasLegacyIntParam)
            {
                animator.SetInteger(legacyIntParam, walking ? 1 : 0);
            }

            animator.speed = walking && brisk ? briskAnimSpeed : walkAnimSpeed;
        }
    }
}
