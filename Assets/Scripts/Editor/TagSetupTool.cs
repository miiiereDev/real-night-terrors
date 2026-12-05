using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Ensures required custom gameplay tags exist in Unity's live TagManager memory
    /// (since Unity caches ProjectSettings/TagManager.asset while the Editor is open).
    /// Note: "Player" is already a built-in Unity tag.
    /// </summary>
    [InitializeOnLoad]
    public static class TagSetupTool
    {
        private static readonly string[] RequiredCustomTags =
        {
            "Stalker",
            "NPC",
            "SafeZone",
            "StoryTrigger"
        };

        static TagSetupTool()
        {
            EditorApplication.delayCall += () => EnsureTags(false);
        }

        [MenuItem("Tools/Real Night Terrors/0 - Ensure Gameplay Tags")]
        public static void EnsureTagsMenu()
        {
            EnsureTags(true);
        }

        public static void EnsureTags(bool logResult)
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                if (logResult)
                {
                    Debug.LogError("[TagSetupTool] Could not load ProjectSettings/TagManager.asset.");
                }
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            if (tagsProp == null || !tagsProp.isArray)
            {
                if (logResult)
                {
                    Debug.LogError("[TagSetupTool] Could not find 'tags' property on TagManager.");
                }
                return;
            }

            var existing = new HashSet<string>();
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                existing.Add(tagsProp.GetArrayElementAtIndex(i).stringValue);
            }

            int addedCount = 0;
            foreach (string requiredTag in RequiredCustomTags)
            {
                if (existing.Contains(requiredTag))
                {
                    continue;
                }

                int insertIndex = tagsProp.arraySize;
                tagsProp.InsertArrayElementAtIndex(insertIndex);
                tagsProp.GetArrayElementAtIndex(insertIndex).stringValue = requiredTag;
                existing.Add(requiredTag);
                addedCount++;
            }

            if (addedCount > 0)
            {
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }

            if (logResult || addedCount > 0)
            {
                Debug.Log($"[TagSetupTool] Gameplay tags synced ({addedCount} added). Custom tags: Stalker, NPC, SafeZone, StoryTrigger (+ built-in Player).");
            }
        }
    }
}
