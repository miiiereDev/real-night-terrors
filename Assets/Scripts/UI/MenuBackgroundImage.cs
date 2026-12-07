using UnityEngine;
using UnityEngine.UI;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Keeps the Main Menu background Image transparent while no custom Sprite is assigned
    /// (showing the 3D night skybox), and automatically reveals it at full opacity as soon
    /// as a custom Sprite (2D and UI) is dropped into the Image's Source Image slot.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class MenuBackgroundImage : MonoBehaviour
    {
        [Tooltip("Tint color applied when a custom background image (Sprite) is assigned to the Source Image slot below.")]
        [SerializeField] private Color assignedTint = Color.white;

        private Image targetImage;

        private void OnEnable()
        {
            targetImage = GetComponent<Image>();
            SyncVisibility();
        }

        private void Update()
        {
            SyncVisibility();
        }

        private void SyncVisibility()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            if (targetImage == null)
            {
                return;
            }

            Color desired = targetImage.sprite != null
                ? assignedTint
                : new Color(assignedTint.r, assignedTint.g, assignedTint.b, 0f);

            if (targetImage.color != desired)
            {
                targetImage.color = desired;
            }
        }
    }
}
