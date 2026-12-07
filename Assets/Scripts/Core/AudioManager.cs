using RealNightTerrors.AI;
using UnityEngine;

namespace RealNightTerrors.Core
{
    /// <summary>
    /// Scene-level audio controller managing night ambience ducking, proximity/urgency
    /// heartbeat tension, police radio static, and crisp UI/story one-shot cues.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Scene References (Optional on MainMenu)")]
        [SerializeField] private GameManager gameManager;

        [Header("Audio Sources")]
        [SerializeField] private AudioSource ambienceSource;
        [SerializeField] private AudioSource heartbeatSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource policeRadioSource;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip nightAmbienceClip;
        [SerializeField] private AudioClip heartbeatClip;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip phoneNotifClip;
        [SerializeField] private AudioClip dialClip;
        [SerializeField] private AudioClip walkieTalkieClip;
        [SerializeField] private AudioClip radioStaticClip;

        [Header("Ambience Tuning")]
        [SerializeField] private float ambienceGameplayVolume = 0.42f;
        [SerializeField] private float ambienceDuckedVolume = 0.26f;
        [SerializeField] private float ambienceMenuVolume = 0.35f;

        [Header("Heartbeat Tension Tuning")]
        [SerializeField] private float heartbeatMinVolume = 0.08f;
        [SerializeField] private float heartbeatMaxVolume = 0.85f;
        [SerializeField] private float heartbeatCutsceneVolume = 0.14f;
        [SerializeField] private float heartbeatNearDistance = 4.0f;
        [SerializeField] private float heartbeatFarDistance = 26.0f;
        [SerializeField] private float heartbeatMinPitch = 0.95f;
        [SerializeField] private float heartbeatMaxPitch = 1.24f;

        [Header("One-Shot & Radio Volumes")]
        [SerializeField] private float policeRadioVolume = 0.24f;
        [SerializeField] private float clickVolume = 0.70f;
        [SerializeField] private float dialogueAdvanceVolume = 0.42f;
        [SerializeField] private float phoneNotifVolume = 0.85f;
        [SerializeField] private float dialVolume = 0.80f;
        [SerializeField] private float walkieTalkieVolume = 0.85f;
        [SerializeField] private float fadeSpeed = 2.5f;

        private bool policeRadioActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (gameManager == null)
            {
                gameManager = GameManager.Instance != null
                    ? GameManager.Instance
                    : FindFirstObjectByType<GameManager>();
            }

            ConfigureLoopSource(ambienceSource, nightAmbienceClip, 0f);
            ConfigureLoopSource(heartbeatSource, heartbeatClip, 0f);
            ConfigureLoopSource(policeRadioSource, radioStaticClip, 0f);
        }

        private void Start()
        {
            if (ambienceSource != null && nightAmbienceClip != null)
            {
                ambienceSource.volume = gameManager == null ? ambienceMenuVolume : ambienceDuckedVolume;
                if (!ambienceSource.isPlaying)
                {
                    ambienceSource.Play();
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime * fadeSpeed;
            UpdateAmbience(dt);
            UpdateHeartbeat(dt);
            UpdatePoliceRadio(dt);
        }

        public void PlayClick()
        {
            PlayOneShot(clickClip, clickVolume);
        }

        public void PlayDialogueAdvance()
        {
            PlayOneShot(clickClip, dialogueAdvanceVolume);
        }

        public void PlayPhoneNotif()
        {
            PlayOneShot(phoneNotifClip, phoneNotifVolume);
        }

        public void PlayDial()
        {
            PlayOneShot(dialClip, dialVolume);
        }

        public void PlayWalkieTalkie()
        {
            PlayOneShot(walkieTalkieClip, walkieTalkieVolume);
        }

        public void SetPoliceRadioActive(bool active)
        {
            policeRadioActive = active;
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private void UpdateAmbience(float dt)
        {
            if (ambienceSource == null || nightAmbienceClip == null)
            {
                return;
            }

            float targetVol;
            if (gameManager == null)
            {
                targetVol = ambienceMenuVolume;
            }
            else if (IsActiveWalkingGameplay())
            {
                targetVol = ambienceGameplayVolume;
            }
            else
            {
                targetVol = ambienceDuckedVolume;
            }

            ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, targetVol, dt);
        }

        private void UpdateHeartbeat(float dt)
        {
            if (heartbeatSource == null || heartbeatClip == null)
            {
                return;
            }

            float targetVol = 0f;
            float targetPitch = heartbeatMinPitch;

            if (gameManager != null)
            {
                GameState state = gameManager.CurrentState;
                if (state == GameState.StoreCutscene || state == GameState.PhoneOverlay)
                {
                    targetVol = heartbeatCutsceneVolume;
                    targetPitch = 1.0f;
                }
                else if (state == GameState.WalkingSuspicion || state == GameState.StreetCrossed)
                {
                    float tension = ComputeChaseTension();
                    targetVol = Mathf.Lerp(heartbeatMinVolume, heartbeatMaxVolume, tension);
                    targetPitch = Mathf.Lerp(heartbeatMinPitch, heartbeatMaxPitch, tension);
                }
            }

            heartbeatSource.volume = Mathf.MoveTowards(heartbeatSource.volume, targetVol, dt);
            heartbeatSource.pitch = Mathf.MoveTowards(heartbeatSource.pitch, targetPitch, dt);

            if (targetVol > 0.01f)
            {
                if (!heartbeatSource.isPlaying)
                {
                    heartbeatSource.Play();
                }
            }
            else if (heartbeatSource.volume <= 0.005f && heartbeatSource.isPlaying)
            {
                heartbeatSource.Pause();
            }
        }

        private void UpdatePoliceRadio(float dt)
        {
            if (policeRadioSource == null || radioStaticClip == null)
            {
                return;
            }

            float targetVol = policeRadioActive ? policeRadioVolume : 0f;
            policeRadioSource.volume = Mathf.MoveTowards(policeRadioSource.volume, targetVol, dt);

            if (policeRadioActive)
            {
                if (!policeRadioSource.isPlaying)
                {
                    policeRadioSource.Play();
                }
            }
            else if (policeRadioSource.volume <= 0.005f && policeRadioSource.isPlaying)
            {
                policeRadioSource.Pause();
            }
        }

        private float ComputeChaseTension()
        {
            float proximityTension = 0f;
            if (gameManager.PlayerController != null &&
                gameManager.StalkerAI != null &&
                gameManager.StalkerAI.CurrentState == StalkerState.Stalking)
            {
                Vector3 p = gameManager.PlayerController.transform.position;
                Vector3 s = gameManager.StalkerAI.transform.position;
                float horizDist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(s.x, s.z));
                proximityTension = 1f - Mathf.InverseLerp(heartbeatNearDistance, heartbeatFarDistance, horizDist);
            }

            float timerTension = 0f;
            if (gameManager.GameTimer != null &&
                gameManager.GameTimer.IsRunning &&
                gameManager.GameTimer.RemainingSeconds <= 30f)
            {
                float ratio = Mathf.Clamp01(1f - gameManager.GameTimer.RemainingSeconds / 30f);
                timerTension = Mathf.Lerp(0.35f, 1.0f, ratio);
            }

            return Mathf.Clamp01(Mathf.Max(proximityTension, timerTension));
        }

        private bool IsActiveWalkingGameplay()
        {
            if (gameManager == null)
            {
                return false;
            }

            GameState state = gameManager.CurrentState;
            bool walkingState = state == GameState.WalkingSuspicion
                || state == GameState.StreetCrossed
                || state == GameState.SafeWalkHome;

            if (!walkingState)
            {
                return false;
            }

            if (gameManager.FollowCamera != null && gameManager.FollowCamera.IsInCutsceneAngle)
            {
                return false;
            }

            if (gameManager.DialogueSystem != null && gameManager.DialogueSystem.IsActive)
            {
                return false;
            }

            if (gameManager.PhoneUIController != null && gameManager.PhoneUIController.IsOpen)
            {
                return false;
            }

            return true;
        }

        private static void ConfigureLoopSource(AudioSource source, AudioClip clip, float initialVolume)
        {
            if (source == null)
            {
                return;
            }

            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = initialVolume;
        }
    }
}
