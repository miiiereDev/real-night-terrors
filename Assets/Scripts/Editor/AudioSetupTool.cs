using System.Collections.Generic;
using RealNightTerrors.AI;
using RealNightTerrors.Core;
using RealNightTerrors.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Idempotent Editor tool that wires all 8 audio assets in Assets/Audio/ into
    /// SampleScene.unity (AudioManager + 2D Player & 3D Stalker FootstepAudio) and
    /// MainMenu.unity (menu ambience + click SFX), leaving placements and NavMesh untouched.
    /// </summary>
    public static class AudioSetupTool
    {
        private const string AmbiencePath = "Assets/Audio/bgm_night_ambience.mp3";
        private const string HeartbeatPath = "Assets/Audio/bgm_heartbeat.mp3";
        private const string FootstepPath = "Assets/Audio/step_sefx.mp3";
        private const string ClickPath = "Assets/Audio/click_sfx.mp3";
        private const string PhoneNotifPath = "Assets/Audio/phone_notif_sfx.mp3";
        private const string DialPath = "Assets/Audio/dial_sfx.mp3";
        private const string WalkieTalkiePath = "Assets/Audio/walkie_talkie.mp3";
        private const string RadioStaticPath = "Assets/Audio/radio_static_sfx.mp3";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";

        [MenuItem("Tools/Real Night Terrors/8 - Setup Audio System")]
        public static void SetupAudioSystem()
        {
            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
            StalkerAI stalkerAI = Object.FindFirstObjectByType<StalkerAI>();

            if (gameManager == null || playerController == null)
            {
                Debug.LogError("[AudioSetupTool] Open SampleScene.unity (with GameManager and MAIN CHARACTER) before running this tool.");
                return;
            }

            AudioClip ambienceClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);
            AudioClip heartbeatClip = AssetDatabase.LoadAssetAtPath<AudioClip>(HeartbeatPath);
            AudioClip footstepClip = AssetDatabase.LoadAssetAtPath<AudioClip>(FootstepPath);
            AudioClip clickClip = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath);
            AudioClip phoneNotifClip = AssetDatabase.LoadAssetAtPath<AudioClip>(PhoneNotifPath);
            AudioClip dialClip = AssetDatabase.LoadAssetAtPath<AudioClip>(DialPath);
            AudioClip walkieClip = AssetDatabase.LoadAssetAtPath<AudioClip>(WalkieTalkiePath);
            AudioClip radioStaticClip = AssetDatabase.LoadAssetAtPath<AudioClip>(RadioStaticPath);

            WarnIfMissing(ambienceClip, AmbiencePath);
            WarnIfMissing(heartbeatClip, HeartbeatPath);
            WarnIfMissing(footstepClip, FootstepPath);
            WarnIfMissing(clickClip, ClickPath);
            WarnIfMissing(phoneNotifClip, PhoneNotifPath);
            WarnIfMissing(dialClip, DialPath);
            WarnIfMissing(walkieClip, WalkieTalkiePath);
            WarnIfMissing(radioStaticClip, RadioStaticPath);

            Scene sampleScene = SceneManager.GetActiveScene();

            BuildSampleSceneAudioManager(
                gameManager,
                ambienceClip,
                heartbeatClip,
                clickClip,
                phoneNotifClip,
                dialClip,
                walkieClip,
                radioStaticClip);

            ConfigureFootstepAudio(
                playerController.gameObject,
                FootstepMode.Player,
                footstepClip,
                is3D: false,
                maxVolume: 0.46f,
                basePitch: 1.0f,
                briskPitch: 1.22f);

            if (stalkerAI != null)
            {
                ConfigureFootstepAudio(
                    stalkerAI.gameObject,
                    FootstepMode.Stalker,
                    footstepClip,
                    is3D: true,
                    maxVolume: 0.68f,
                    basePitch: 0.86f,
                    briskPitch: 0.86f);
            }
            else
            {
                Debug.LogWarning("[AudioSetupTool] StalkerAI not found; skipped Stalker spatial footsteps.");
            }

            WireMainMenuAudio(sampleScene, ambienceClip, clickClip);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(sampleScene);

            Debug.Log("[AudioSetupTool] AudioManager (SampleScene + MainMenu) and Player/Stalker FootstepAudio configured cleanly. Press Ctrl+S to save SampleScene.");
        }

        private static void BuildSampleSceneAudioManager(
            GameManager gameManager,
            AudioClip ambienceClip,
            AudioClip heartbeatClip,
            AudioClip clickClip,
            AudioClip phoneNotifClip,
            AudioClip dialClip,
            AudioClip walkieClip,
            AudioClip radioStaticClip)
        {
            GameObject systemsRoot = GameObject.Find("RNT_Systems") ?? new GameObject("RNT_Systems");

            Transform existing = systemsRoot.transform.Find("AudioManager");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            GameObject audioObj = new GameObject("AudioManager");
            audioObj.transform.SetParent(systemsRoot.transform, false);

            AudioSource ambienceSrc = CreateChildSource(audioObj.transform, "AmbienceSource", loop: true);
            AudioSource heartbeatSrc = CreateChildSource(audioObj.transform, "HeartbeatSource", loop: true);
            AudioSource sfxSrc = CreateChildSource(audioObj.transform, "SfxSource", loop: false);
            AudioSource radioSrc = CreateChildSource(audioObj.transform, "PoliceRadioSource", loop: true);

            AudioManager manager = audioObj.AddComponent<AudioManager>();
            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("gameManager").objectReferenceValue = gameManager;
            so.FindProperty("ambienceSource").objectReferenceValue = ambienceSrc;
            so.FindProperty("heartbeatSource").objectReferenceValue = heartbeatSrc;
            so.FindProperty("sfxSource").objectReferenceValue = sfxSrc;
            so.FindProperty("policeRadioSource").objectReferenceValue = radioSrc;

            so.FindProperty("nightAmbienceClip").objectReferenceValue = ambienceClip;
            so.FindProperty("heartbeatClip").objectReferenceValue = heartbeatClip;
            so.FindProperty("clickClip").objectReferenceValue = clickClip;
            so.FindProperty("phoneNotifClip").objectReferenceValue = phoneNotifClip;
            so.FindProperty("dialClip").objectReferenceValue = dialClip;
            so.FindProperty("walkieTalkieClip").objectReferenceValue = walkieClip;
            so.FindProperty("radioStaticClip").objectReferenceValue = radioStaticClip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureFootstepAudio(
            GameObject target,
            FootstepMode mode,
            AudioClip clip,
            bool is3D,
            float maxVolume,
            float basePitch,
            float briskPitch)
        {
            AudioSource src = target.GetComponent<AudioSource>();
            if (src == null)
            {
                src = target.AddComponent<AudioSource>();
            }

            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.volume = 0f;
            src.pitch = basePitch;

            if (is3D)
            {
                src.spatialBlend = 1.0f;
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 2.5f;
                src.maxDistance = 24.0f;
            }
            else
            {
                src.spatialBlend = 0f;
            }

            FootstepAudio footsteps = target.GetComponent<FootstepAudio>();
            if (footsteps == null)
            {
                footsteps = target.AddComponent<FootstepAudio>();
            }

            SerializedObject fSo = new SerializedObject(footsteps);
            fSo.FindProperty("mode").enumValueIndex = (int)mode;
            fSo.FindProperty("footstepClip").objectReferenceValue = clip;
            fSo.FindProperty("maxVolume").floatValue = maxVolume;
            fSo.FindProperty("basePitch").floatValue = basePitch;
            fSo.FindProperty("briskPitch").floatValue = briskPitch;
            fSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireMainMenuAudio(Scene returnScene, AudioClip ambienceClip, AudioClip clickClip)
        {
            if (AssetDatabase.AssetPathToGUID(MainMenuScenePath) == string.Empty)
            {
                Debug.LogWarning("[AudioSetupTool] MainMenu.unity not found; skipped MainMenu audio wiring.");
                return;
            }

            Scene menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Additive);
            SceneManager.SetActiveScene(menuScene);

            var rootObjects = new List<GameObject>();
            menuScene.GetRootGameObjects(rootObjects);
            foreach (GameObject go in rootObjects)
            {
                if (go.name == "AudioManager")
                {
                    Object.DestroyImmediate(go);
                }
            }

            GameObject menuAudioObj = new GameObject("AudioManager");
            AudioSource ambienceSrc = CreateChildSource(menuAudioObj.transform, "AmbienceSource", loop: true);
            AudioSource sfxSrc = CreateChildSource(menuAudioObj.transform, "SfxSource", loop: false);

            AudioManager manager = menuAudioObj.AddComponent<AudioManager>();
            SerializedObject so = new SerializedObject(manager);
            so.FindProperty("gameManager").objectReferenceValue = null;
            so.FindProperty("ambienceSource").objectReferenceValue = ambienceSrc;
            so.FindProperty("sfxSource").objectReferenceValue = sfxSrc;
            so.FindProperty("nightAmbienceClip").objectReferenceValue = ambienceClip;
            so.FindProperty("clickClip").objectReferenceValue = clickClip;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(menuScene);
            EditorSceneManager.CloseScene(menuScene, true);
            SceneManager.SetActiveScene(returnScene);
        }

        private static AudioSource CreateChildSource(Transform parent, string name, bool loop)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private static void WarnIfMissing(AudioClip clip, string path)
        {
            if (clip == null)
            {
                Debug.LogWarning($"[AudioSetupTool] Missing AudioClip at '{path}'.");
            }
        }
    }
}
