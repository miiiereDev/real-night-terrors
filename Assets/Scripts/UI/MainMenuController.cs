using RealNightTerrors.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RealNightTerrors.UI
{
    /// <summary>
    /// Controls the Main Menu and How to Play overlay (controls + real women's night-safety tips).
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject howToPlayPanel;

        [Header("Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button howToPlayButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button quitButton;

        [Header("Scene Navigation")]
        [SerializeField] private string gameSceneName = "SampleScene";

        private void Awake()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            ShowMainPanel();
        }

        private void OnDestroy()
        {
            if (playButton != null) playButton.onClick.RemoveListener(OnPlayClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.RemoveListener(OnHowToPlayClicked);
            if (backButton != null) backButton.onClick.RemoveListener(OnBackClicked);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);
        }

        public void OnPlayClicked()
        {
            AudioManager.Instance?.PlayClick();
            Time.timeScale = 1f;
            if (Application.CanStreamedLevelBeLoaded(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
            else if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1);
            }
            else
            {
                Debug.LogError($"[MainMenuController] Scene '{gameSceneName}' is not in Build Settings. Run 'Tools -> Real Night Terrors -> 4b - Sync Build Settings'.");
            }
        }

        public void OnHowToPlayClicked()
        {
            AudioManager.Instance?.PlayClick();
            if (mainPanel != null) mainPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        }

        public void OnBackClicked()
        {
            AudioManager.Instance?.PlayClick();
            ShowMainPanel();
        }

        public void OnQuitClicked()
        {
            AudioManager.Instance?.PlayClick();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void ShowMainPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        }
    }
}
