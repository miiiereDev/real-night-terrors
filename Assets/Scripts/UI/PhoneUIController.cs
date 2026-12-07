using System;
using RealNightTerrors.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Interactive 2D smartphone overlay allowing the player to share her live GPS location
    /// with trusted friends during the local store rescue beat.
    /// </summary>
    public class PhoneUIController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject phoneOverlayRoot;
        [SerializeField] private Button shareLocationButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text statusHeaderText;
        [SerializeField] private TMP_Text statusDetailText;
        [SerializeField] private Image statusBadgeImage;
        [SerializeField] private RectTransform pulsingPinRect;

        [Header("Status Colors")]
        [SerializeField] private Color pendingBadgeColor = new Color(0.18f, 0.28f, 0.45f, 1f);
        [SerializeField] private Color sharedBadgeColor = new Color(0.14f, 0.58f, 0.34f, 1f);

        private Action onShareCompleted;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (shareLocationButton != null)
            {
                shareLocationButton.onClick.AddListener(HandleShareClicked);
            }

            if (continueButton != null)
            {
                continueButton.onClick.AddListener(HandleContinueClicked);
            }

            HideImmediate();
        }

        private void OnDestroy()
        {
            if (shareLocationButton != null)
            {
                shareLocationButton.onClick.RemoveListener(HandleShareClicked);
            }

            if (continueButton != null)
            {
                continueButton.onClick.RemoveListener(HandleContinueClicked);
            }
        }

        private void Update()
        {
            if (!IsOpen || pulsingPinRect == null)
            {
                return;
            }

            float scale = 1.0f + 0.12f * Mathf.Sin(Time.unscaledTime * 4.5f);
            pulsingPinRect.localScale = new Vector3(scale, scale, 1f);
        }

        public void ShowPhone(Action onComplete)
        {
            onShareCompleted = onComplete;
            IsOpen = true;

            if (phoneOverlayRoot != null)
            {
                phoneOverlayRoot.SetActive(true);
            }

            if (statusBadgeImage != null)
            {
                statusBadgeImage.color = pendingBadgeColor;
            }

            if (statusHeaderText != null)
            {
                statusHeaderText.text = "READY TO SHARE";
            }

            if (statusDetailText != null)
            {
                statusDetailText.text = "Tap below to send your real-time GPS pin to Claire and Hannah.";
            }

            if (shareLocationButton != null)
            {
                shareLocationButton.gameObject.SetActive(true);
                shareLocationButton.interactable = true;
            }

            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(false);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            AudioManager.Instance?.PlayPhoneNotif();
        }

        public void HideImmediate()
        {
            IsOpen = false;
            onShareCompleted = null;

            if (phoneOverlayRoot != null)
            {
                phoneOverlayRoot.SetActive(false);
            }
        }

        private void HandleShareClicked()
        {
            if (statusBadgeImage != null)
            {
                statusBadgeImage.color = sharedBadgeColor;
            }

            if (statusHeaderText != null)
            {
                statusHeaderText.text = "LIVE LOCATION SHARED";
            }

            if (statusDetailText != null)
            {
                statusDetailText.text = "Claire and Hannah can now see your live location at Oak St — Local Store.";
            }

            if (shareLocationButton != null)
            {
                shareLocationButton.interactable = false;
                shareLocationButton.gameObject.SetActive(false);
            }

            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(true);
            }

            AudioManager.Instance?.PlayPhoneNotif();
        }

        private void HandleContinueClicked()
        {
            AudioManager.Instance?.PlayClick();

            if (phoneOverlayRoot != null)
            {
                phoneOverlayRoot.SetActive(false);
            }

            IsOpen = false;
            Action callback = onShareCompleted;
            onShareCompleted = null;
            callback?.Invoke();
        }
    }
}
