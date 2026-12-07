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

            int layerIndex = EnsureLayer(tagManager, "MinimapIcon", preferredIndex: 6);

            if (logResult || addedCount > 0)
            {
                Debug.Log($"[TagSetupTool] Gameplay tags synced ({addedCount} added) and MinimapIcon layer ready at index {layerIndex}. Custom tags: Stalker, NPC, SafeZone, StoryTrigger (+ built-in Player).");
            }
        }

        public static int EnsureMinimapIconLayer()
        {
            Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogError("[TagSetupTool] Could not load ProjectSettings/TagManager.asset.");
                return -1;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            return EnsureLayer(tagManager, "MinimapIcon", preferredIndex: 6);
        }

        private static int EnsureLayer(SerializedObject tagManager, string layerName, int preferredIndex)
        {
            int existingLayer = LayerMask.NameToLayer(layerName);
            if (existingLayer != -1)
            {
                return existingLayer;
            }

            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || !layersProp.isArray)
            {
                Debug.LogError("[TagSetupTool] Could not find 'layers' property on TagManager.");
                return -1;
            }

            for (int i = 0; i < layersProp.arraySize; i++)
            {
                if (layersProp.GetArrayElementAtIndex(i).stringValue == layerName)
                {
                    return i;
                }
            }

            int targetIndex = -1;
            if (preferredIndex >= 6 && preferredIndex < layersProp.arraySize &&
                string.IsNullOrEmpty(layersProp.GetArrayElementAtIndex(preferredIndex).stringValue))
            {
                targetIndex = preferredIndex;
            }
            else
            {
                for (int i = 6; i < layersProp.arraySize; i++)
                {
                    if (string.IsNullOrEmpty(layersProp.GetArrayElementAtIndex(i).stringValue))
                    {
                        targetIndex = i;
                        break;
                    }
                }
            }

            if (targetIndex == -1)
            {
                Debug.LogError($"[TagSetupTool] No free layer slots available for '{layerName}'.");
                return -1;
            }

            layersProp.GetArrayElementAtIndex(targetIndex).stringValue = layerName;
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return targetIndex;
        }
    }
}
