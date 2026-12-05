using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Ensures Build Settings registers MainMenu.unity at index 0 and SampleScene.unity at index 1.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildSettingsSetupTool
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        static BuildSettingsSetupTool()
        {
            EditorApplication.delayCall += () => SyncBuildSettings(false);
        }

        [MenuItem("Tools/Real Night Terrors/4b - Sync Build Settings (MainMenu + SampleScene)")]
        public static void SyncBuildSettingsMenu()
        {
            SyncBuildSettings(true);
        }

        public static void SyncBuildSettings(bool logResult)
        {
            bool hasMainMenu = AssetDatabase.AssetPathToGUID(MainMenuPath) != string.Empty;
            bool hasSampleScene = AssetDatabase.AssetPathToGUID(SampleScenePath) != string.Empty;

            if (!hasMainMenu || !hasSampleScene)
            {
                if (logResult)
                {
                    Debug.LogWarning("[BuildSettingsSetupTool] MainMenu.unity or SampleScene.unity not found yet. Run '4 - Build Menus, Fader & End Screens' first.");
                }
                return;
            }

            EditorBuildSettingsScene[] current = EditorBuildSettings.scenes;
            if (current != null &&
                current.Length == 2 &&
                current[0].enabled && current[0].path == MainMenuPath &&
                current[1].enabled && current[1].path == SampleScenePath)
            {
                if (logResult)
                {
                    Debug.Log("[BuildSettingsSetupTool] Build Settings already synced: [0] MainMenu.unity, [1] SampleScene.unity.");
                }
                return;
            }

            var ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuPath, true),
                new EditorBuildSettingsScene(SampleScenePath, true)
            };

            EditorBuildSettings.scenes = ordered.ToArray();
            AssetDatabase.SaveAssets();

            Debug.Log("[BuildSettingsSetupTool] Build Settings updated: [0] MainMenu.unity, [1] SampleScene.unity.");
        }
    }
}
