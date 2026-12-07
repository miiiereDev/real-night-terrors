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

        [Header("Audio Clips (Drag & Drop Replacement Sounds Here)")]
        [Tooltip("Looping background night ambience for both Main Menu and Gameplay.")]
        [SerializeField] private AudioClip nightAmbienceClip;
        [Tooltip("Looping heartbeat sound that gets louder and faster as the Stalker gets closer.")]
        [SerializeField] private AudioClip heartbeatClip;
        [Tooltip("Short click sound played on menu buttons and dialogue advances.")]
        [SerializeField] private AudioClip clickClip;
        [Tooltip("Notification chime played when the 2D Phone opens or shares live location.")]
        [SerializeField] private AudioClip phoneNotifClip;
        [Tooltip("Phone dialing sound played when the woman at the store calls the police.")]
        [SerializeField] private AudioClip dialClip;
        [Tooltip("Police walkie-talkie chirp played when officers arrive and escort the suspect.")]
        [SerializeField] private AudioClip walkieTalkieClip;
        [Tooltip("Soft radio static bed played underneath the police arrival and escort narration.")]
        [SerializeField] private AudioClip radioStaticClip;

        [Header("Optional End-Screen Audio Clips (Leave Empty if Unused)")]
        [Tooltip("Optional sound played when reaching Home safely (Win Screen). Leave empty if not needed.")]
        [SerializeField] private AudioClip winSfxClip;
        [Tooltip("Optional sound played on the Lose Screen. Leave empty if not needed.")]
        [SerializeField] private AudioClip loseSfxClip;

        [Header("Ambience Volume Tuning")]
        [Tooltip("Night ambience volume while walking down the street.")]
        [SerializeField] private float ambienceGameplayVolume = 0.42f;
        [Tooltip("Reduced ambience volume while reading dialogue or using the phone.")]
        [SerializeField] private float ambienceDuckedVolume = 0.26f;
        [Tooltip("Night ambience volume on the Main Menu.")]
        [SerializeField] private float ambienceMenuVolume = 0.35f;

        [Header("Heartbeat Tension Tuning")]
        [Tooltip("Quietest heartbeat volume when the Stalker is far away.")]
        [SerializeField] private float heartbeatMinVolume = 0.08f;
        [Tooltip("Loudest heartbeat volume when the Stalker is very close or time is nearly up.")]
        [SerializeField] private float heartbeatMaxVolume = 0.85f;
        [Tooltip("Soft heartbeat volume kept during the Store and Phone scenes.")]
        [SerializeField] private float heartbeatCutsceneVolume = 0.14f;
        [Tooltip("Distance (meters) where heartbeat reaches maximum intensity.")]
        [SerializeField] private float heartbeatNearDistance = 4.0f;
        [Tooltip("Distance (meters) where heartbeat fades down to its quietest level.")]
        [SerializeField] private float heartbeatFarDistance = 26.0f;
        [Tooltip("Slowest heartbeat playback speed.")]
        [SerializeField] private float heartbeatMinPitch = 0.95f;
        [Tooltip("Fastest heartbeat playback speed when danger is close.")]
        [SerializeField] private float heartbeatMaxPitch = 1.24f;

        [Header("One-Shot & Radio Volumes")]
        [SerializeField] private float policeRadioVolume = 0.24f;
        [SerializeField] private float clickVolume = 0.70f;
        [SerializeField] private float dialogueAdvanceVolume = 0.42f;
        [SerializeField] private float phoneNotifVolume = 0.85f;
        [SerializeField] private float dialVolume = 0.80f;
        [SerializeField] private float walkieTalkieVolume = 0.85f;
        [SerializeField] private float endScreenSfxVolume = 0.85f;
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

        public void PlayWinSfx()
        {
            PlayOneShot(winSfxClip, endScreenSfxVolume);
        }

        public void PlayLoseSfx()
        {
            PlayOneShot(loseSfxClip, endScreenSfxVolume);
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
