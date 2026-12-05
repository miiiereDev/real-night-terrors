using RealNightTerrors.Core;
using UnityEngine;

namespace RealNightTerrors.Story
{
    public enum StoryBeatId
    {
        Suspicion,
        StreetCross,
        LocalStore,
        HomeSafeZone
    }

    /// <summary>
    /// Trigger volume for linear story progression beats along the night-street route.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class StoryTrigger : MonoBehaviour
    {
        [SerializeField] private StoryBeatId beatId;
        [SerializeField] private GameObject visualBeacon;
        [SerializeField] private bool oneShot = true;

        public StoryBeatId BeatId => beatId;
        public bool HasTriggered { get; private set; }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void SetBeaconActive(bool active)
        {
            if (visualBeacon != null)
            {
                visualBeacon.SetActive(active);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            if (oneShot && HasTriggered)
            {
                return;
            }

            if (GameManager.Instance == null || !GameManager.Instance.CanTriggerBeat(beatId))
            {
                return;
            }

            HasTriggered = true;
            SetBeaconActive(false);
            GameManager.Instance.HandleStoryTrigger(beatId);
        }
    }
}
