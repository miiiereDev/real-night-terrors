using RealNightTerrors.AI;
using RealNightTerrors.Player;
using UnityEngine;
using UnityEngine.AI;

namespace RealNightTerrors.Core
{
    public enum FootstepMode
    {
        Player,
        Stalker
    }

    /// <summary>
    /// Smoothly fades looping footsteps in and out for either the Player (2D with brisk-walk
    /// pitch shift) or the Stalker (3D spatialized footsteps behind the player).
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class FootstepAudio : MonoBehaviour
    {
        [SerializeField] private FootstepMode mode = FootstepMode.Player;
        [SerializeField] private AudioClip footstepClip;
        [SerializeField] private float maxVolume = 0.50f;
        [SerializeField] private float basePitch = 1.0f;
        [SerializeField] private float briskPitch = 1.22f;
        [SerializeField] private float fadeSpeed = 10f;

        private AudioSource source;
        private PlayerController playerController;
        private StalkerAI stalkerAI;
        private NavMeshAgent navAgent;
        private bool offsetApplied;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            playerController = GetComponent<PlayerController>();
            stalkerAI = GetComponent<StalkerAI>();
            navAgent = GetComponent<NavMeshAgent>();

            if (source != null)
            {
                if (footstepClip != null)
                {
                    source.clip = footstepClip;
                }

                source.loop = true;
                source.playOnAwake = false;
                source.volume = 0f;
                source.pitch = basePitch;
            }
        }

        private void Update()
        {
            if (source == null || source.clip == null)
            {
                return;
            }

            bool isMoving = EvaluateIsMoving();
            float targetVolume = isMoving ? maxVolume : 0f;
            source.volume = Mathf.MoveTowards(source.volume, targetVolume, Time.deltaTime * fadeSpeed);

            if (isMoving)
            {
                if (!source.isPlaying)
                {
                    if (mode == FootstepMode.Stalker && !offsetApplied && source.clip.length > 0.2f)
                    {
                        source.time = Random.Range(0f, source.clip.length * 0.5f);
                        offsetApplied = true;
                    }
                    source.Play();
                }

                if (mode == FootstepMode.Player)
                {
                    bool isBrisk = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                    float targetPitch = isBrisk ? briskPitch : basePitch;
                    source.pitch = Mathf.MoveTowards(source.pitch, targetPitch, Time.deltaTime * fadeSpeed);
                }
            }
            else if (source.volume <= 0.005f && source.isPlaying)
            {
                source.Pause();
            }
        }

        private bool EvaluateIsMoving()
        {
            if (mode == FootstepMode.Player)
            {
                return playerController != null
                    && playerController.IsMoving
                    && !playerController.IsMovementLocked;
            }

            return stalkerAI != null
                && stalkerAI.CurrentState == StalkerState.Stalking
                && navAgent != null
                && navAgent.enabled
                && navAgent.isOnNavMesh
                && !navAgent.isStopped
                && navAgent.velocity.sqrMagnitude > 0.04f;
        }
    }
}
