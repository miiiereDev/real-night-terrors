using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Configures Unity Editor's Play Mode start scene to MainMenu.unity by default,
    /// while leaving the active edited scene untouched and providing a 1-click toggle.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromMainMenuTool
    {
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string PrefKey = "RNT_PlayFromMainMenu";
        private const string MenuPath = "Tools/Real Night Terrors/Play From MainMenu";

        private static bool IsEnabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set => EditorPrefs.SetBool(PrefKey, value);
        }

        static PlayFromMainMenuTool()
        {
            EditorApplication.delayCall += ApplyPlayModeStartScene;
        }

        [MenuItem(MenuPath, false, 100)]
        public static void TogglePlayFromMainMenu()
        {
            IsEnabled = !IsEnabled;
            ApplyPlayModeStartScene();
            Debug.Log(IsEnabled
                ? "[PlayFromMainMenu] Enabled — pressing Play in the Editor will launch MainMenu.unity."
                : "[PlayFromMainMenu] Disabled — pressing Play will launch the currently open scene.");
        }

        [MenuItem(MenuPath, true)]
        private static bool ValidateTogglePlayFromMainMenu()
        {
            Menu.SetChecked(MenuPath, IsEnabled);
            return true;
        }

        private static void ApplyPlayModeStartScene()
        {
            if (IsEnabled)
            {
                SceneAsset mainMenuAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
                if (mainMenuAsset != null)
                {
                    EditorSceneManager.playModeStartScene = mainMenuAsset;
                }
            }
            else
            {
                EditorSceneManager.playModeStartScene = null;
            }
        }
    }
}
