using System;
using UnityEngine;
using UnityEngine.AI;

namespace RealNightTerrors.AI
{
    public enum StalkerState
    {
        Dormant,
        Stalking,
        Holding,
        Captured
    }

    /// <summary>
    /// NavMesh-driven stalker AI that follows the player at a tense pace,
    /// mirrors street crossings naturally via NavMesh, drives Stand/Walk animation,
    /// and triggers a catch event on proximity or trigger collision.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class StalkerAI : MonoBehaviour
    {
        [Header("Target & Animation (Auto-Assigned)")]
        [Tooltip("The MAIN CHARACTER transform that the Stalker follows.")]
        [SerializeField] private Transform targetPlayer;
        [SerializeField] private Animator animator;
        [SerializeField] private string isWalkingBoolParam = "IsWalking";

        [Header("Stalker Speed & Catch Settings (Safe to Tweak)")]
        [Tooltip("Stalker walking speed in meters per second. Keep slightly slower than Player Walk Speed (3.2) so evasion is fair.")]
        [SerializeField] private float stalkSpeed = 2.65f;
        [Tooltip("Distance in meters at which the Stalker catches the player and triggers the Lose Screen.")]
        [SerializeField] private float catchDistance = 1.25f;
        [Tooltip("How often (in seconds) the Stalker recalculates its path toward the player.")]
        [SerializeField] private float destinationUpdateInterval = 0.2f;
        [Tooltip("How smoothly the Stalker turns toward his walking direction.")]
        [SerializeField] private float rotationSpeed = 8f;

        private NavMeshAgent agent;
        private Collider catchTriggerCollider;
        private bool hasBoolParam;
        private bool hasCaughtPlayer;
        private float destinationTimer;

        public StalkerState CurrentState { get; private set; } = StalkerState.Dormant;

        public event Action OnPlayerCaught;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            catchTriggerCollider = GetComponent<Collider>();

            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }

            if (targetPlayer == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    targetPlayer = playerObj.transform;
                }
            }

            CacheAnimatorParameters();
            UpdateAnimation(false);
        }

        private void Update()
        {
            if (CurrentState != StalkerState.Stalking || targetPlayer == null || hasCaughtPlayer)
            {
                UpdateAnimation(false);
                return;
            }

            destinationTimer -= Time.deltaTime;
            if (destinationTimer <= 0f)
            {
                destinationTimer = destinationUpdateInterval;
                if (agent.enabled && agent.isOnNavMesh)
                {
                    agent.SetDestination(targetPlayer.position);
                }
            }

            UpdateFacing();

            bool isMoving = agent.enabled
                && agent.isOnNavMesh
                && !agent.isStopped
                && agent.velocity.sqrMagnitude > 0.04f;
            UpdateAnimation(isMoving);

            Vector2 stalkerXZ = new Vector2(transform.position.x, transform.position.z);
            Vector2 playerXZ = new Vector2(targetPlayer.position.x, targetPlayer.position.z);
            float horizontalDist = Vector2.Distance(stalkerXZ, playerXZ);
            float verticalDist = Mathf.Abs(transform.position.y - targetPlayer.position.y);

            if (horizontalDist <= catchDistance && verticalDist < 2.0f)
            {
                TriggerCatch();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (CurrentState == StalkerState.Stalking && !hasCaughtPlayer && other.CompareTag("Player"))
            {
                TriggerCatch();
            }
        }

        public void SetTarget(Transform player)
        {
            targetPlayer = player;
        }

        public void StartFollowing()
        {
            CurrentState = StalkerState.Stalking;
            hasCaughtPlayer = false;
            destinationTimer = 0f;

            if (catchTriggerCollider != null)
            {
                catchTriggerCollider.enabled = true;
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            agent.enabled = true;
            if (agent.isOnNavMesh)
            {
                agent.speed = stalkSpeed;
                agent.isStopped = false;
                if (targetPlayer != null)
                {
                    agent.SetDestination(targetPlayer.position);
                }
            }
        }

        public void HoldPosition()
        {
            if (CurrentState == StalkerState.Captured)
            {
                return;
            }

            CurrentState = StalkerState.Holding;
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            UpdateAnimation(false);
        }

        public void Capture(Vector3 arrestPosition, Quaternion arrestRotation)
        {
            CurrentState = StalkerState.Captured;
            hasCaughtPlayer = false;

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            if (agent != null)
            {
                agent.enabled = false;
            }

            if (catchTriggerCollider != null)
            {
                catchTriggerCollider.enabled = false;
            }

            transform.SetPositionAndRotation(arrestPosition, arrestRotation);
            UpdateAnimation(false);
        }

        public bool HasCrossedToWestSide(float roadCenterX)
        {
            return transform.position.x < roadCenterX;
        }

        private void TriggerCatch()
        {
            if (hasCaughtPlayer)
            {
                return;
            }

            hasCaughtPlayer = true;
            HoldPosition();
            OnPlayerCaught?.Invoke();
        }

        private void UpdateFacing()
        {
            Vector3 lookDir = (agent != null && agent.enabled) ? agent.velocity : Vector3.zero;
            lookDir.y = 0f;

            if (lookDir.sqrMagnitude < 0.01f && targetPlayer != null)
            {
                lookDir = targetPlayer.position - transform.position;
                lookDir.y = 0f;
            }

            if (lookDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
            }
        }

        private void CacheAnimatorParameters()
        {
            hasBoolParam = false;
            if (animator == null)
            {
                return;
            }

            foreach (AnimatorControllerParameter param in animator.parameters)
            {
                if (param.type == AnimatorControllerParameterType.Bool && param.name == isWalkingBoolParam)
                {
                    hasBoolParam = true;
                    break;
                }
            }
        }

        private void UpdateAnimation(bool walking)
        {
            if (animator != null && hasBoolParam)
            {
                animator.SetBool(isWalkingBoolParam, walking);
            }
        }
    }
}
