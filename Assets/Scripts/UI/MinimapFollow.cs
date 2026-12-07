using UnityEngine;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Smoothly tracks the player's X/Z position from a fixed overhead Y height
    /// with a locked north-up (Rotation X = 90) orientation for the minimap camera.
    /// </summary>
    public class MinimapFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float height = 60f;
        [SerializeField] private float followSmoothSpeed = 12f;
        [SerializeField] private bool snapOnStart = true;

        private void Start()
        {
            if (target == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null)
                {
                    target = playerObj.transform;
                }
            }

            if (snapOnStart && target != null)
            {
                transform.SetPositionAndRotation(
                    new Vector3(target.position.x, height, target.position.z),
                    Quaternion.Euler(90f, 0f, 0f));
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPos = new Vector3(target.position.x, height, target.position.z);
            float t = 1f - Mathf.Exp(-followSmoothSpeed * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPos, t);
            transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        }
    }
}
