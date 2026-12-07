using System;
using UnityEngine;

namespace RealNightTerrors.Core
{
    /// <summary>
    /// Countdown timer driving the night-safety evasion urgency.
    /// Supports pausing during dialogue/phone overlays and permanent stop once threat is neutralized.
    /// </summary>
    public class GameTimer : MonoBehaviour
    {
        [Header("Countdown Timer Settings (Safe to Tweak)")]
        [Tooltip("Total time in seconds before the player loses (180 = 3 minutes). Pauses automatically during cutscenes and phone overlay.")]
        [SerializeField] private float durationSeconds = 180f;
        [Tooltip("Leave unchecked so the timer waits until the opening Exposition dialogue finishes before starting.")]
        [SerializeField] private bool startOnAwake = false;

        public float DurationSeconds => durationSeconds;
        public float RemainingSeconds { get; private set; }
        public bool IsRunning { get; private set; }
        public bool IsExpired { get; private set; }

        public event Action<float> OnTimeUpdated;
        public event Action OnTimeExpired;

        private void Awake()
        {
            RemainingSeconds = Mathf.Max(0f, durationSeconds);
        }

        private void Start()
        {
            if (startOnAwake)
            {
                StartTimer();
            }
            else
            {
                OnTimeUpdated?.Invoke(RemainingSeconds);
            }
        }

        private void Update()
        {
            if (!IsRunning || IsExpired)
            {
                return;
            }

            RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
            OnTimeUpdated?.Invoke(RemainingSeconds);

            if (RemainingSeconds <= 0f)
            {
                IsRunning = false;
                IsExpired = true;
                OnTimeExpired?.Invoke();
            }
        }

        public void StartTimer(float customDuration = -1f)
        {
            if (customDuration > 0f)
            {
                durationSeconds = customDuration;
            }

            RemainingSeconds = Mathf.Max(0f, durationSeconds);
            IsExpired = false;
            IsRunning = true;
            OnTimeUpdated?.Invoke(RemainingSeconds);
        }

        public void PauseTimer()
        {
            IsRunning = false;
        }

        public void ResumeTimer()
        {
            if (!IsExpired && RemainingSeconds > 0f)
            {
                IsRunning = true;
            }
        }

        public void StopTimer()
        {
            IsRunning = false;
        }

        public void ResetTimer()
        {
            IsRunning = false;
            IsExpired = false;
            RemainingSeconds = Mathf.Max(0f, durationSeconds);
            OnTimeUpdated?.Invoke(RemainingSeconds);
        }
    }
}
