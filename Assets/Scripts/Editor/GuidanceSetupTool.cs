using System.IO;
using RealNightTerrors.Core;
using RealNightTerrors.Player;
using RealNightTerrors.Story;
using RealNightTerrors.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Idempotent Editor tool that builds RNT_Guidance (ordered sidewalk/crosswalk waypoints
    /// under PathWaypoints, animated dashed LineRenderer, and glowing floating InWorldObjectiveBeacon)
    /// without altering player, stalker, tree placements, or the baked NavMesh.
    /// </summary>
    public static class GuidanceSetupTool
    {
        private const string GuidanceFolder = "Assets/Materials/Guidance";
        private const string DashedTexPath = "Assets/Materials/Guidance/DashedPathTex.png";
        private const string RingTexPath = "Assets/Materials/Guidance/GroundRingTex.png";
        private const string DashedMatPath = "Assets/Materials/Guidance/DashedPath.mat";
        private const string RingMatPath = "Assets/Materials/Guidance/BeaconGroundRing.mat";
        private const string DiamondMatPath = "Assets/Materials/Guidance/BeaconDiamond.mat";

        [MenuItem("Tools/Real Night Terrors/7 - Setup Sidewalk Path & Objective Beacon")]
        public static void SetupPathGuidanceAndBeacon()
        {
            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
            FollowCamera followCamera = Object.FindFirstObjectByType<FollowCamera>();

            if (gameManager == null || playerController == null)
            {
                Debug.LogError("[GuidanceSetupTool] Missing GameManager or PlayerController in active scene. Open SampleScene.unity first.");
                return;
            }

            StoryTrigger suspicionTrigger = FindTriggerByBeat(StoryBeatId.Suspicion);
            StoryTrigger streetCrossTrigger = FindTriggerByBeat(StoryBeatId.StreetCross);
            StoryTrigger localStoreTrigger = FindTriggerByBeat(StoryBeatId.LocalStore);
            StoryTrigger homeTrigger = FindTriggerByBeat(StoryBeatId.HomeSafeZone);

            if (suspicionTrigger == null || streetCrossTrigger == null || localStoreTrigger == null || homeTrigger == null)
            {
                Debug.LogError("[GuidanceSetupTool] Missing one or more StoryTriggers. Please run Setup Step 3 first.");
                return;
            }

            EnsureFolder();

            Texture2D dashedTex = EnsureDashedPathTexture();
            Texture2D ringTex = EnsureGroundRingTexture();

            Material dashedMat = EnsureTransparentUnlitMaterial(DashedMatPath, dashedTex, new Color(1.0f, 0.86f, 0.28f, 0.94f));
            Material ringMat = EnsureTransparentUnlitMaterial(RingMatPath, ringTex, new Color(1.0f, 0.84f, 0.24f, 0.90f));
            Material diamondMat = EnsureOpaqueUnlitMaterial(DiamondMatPath, new Color(1.0f, 0.84f, 0.20f, 1.0f));

            GameObject existingGuidance = GameObject.Find("RNT_Guidance");
            if (existingGuidance != null)
            {
                Object.DestroyImmediate(existingGuidance);
            }

            GameObject guidanceRoot = new GameObject("RNT_Guidance");
            GameObject waypointsRoot = new GameObject("PathWaypoints");
            waypointsRoot.transform.SetParent(guidanceRoot.transform, false);

            Transform[] stage1 = CreateStageWaypoints(
                waypointsRoot.transform,
                "Stage_1_Suspicion",
                new (string name, Vector3 pos)[]
                {
                    ("WP_1_EastSidewalk_Start", new Vector3(-34.5f, 0.05f, -32.0f)),
                    ("WP_2_EastSidewalk_Mid", new Vector3(-34.5f, 0.05f, -22.0f)),
                    ("WP_3_SuspicionGoal", FlattenGoal(suspicionTrigger.transform.position))
                });

            Transform[] stage2 = CreateStageWaypoints(
                waypointsRoot.transform,
                "Stage_2_StreetCross",
                new (string name, Vector3 pos)[]
                {
                    ("WP_1_EastSidewalk_North", new Vector3(-34.5f, 0.05f, -4.0f)),
                    ("WP_2_CrosswalkEntry_East", new Vector3(-34.5f, 0.05f, 15.0f)),
                    ("WP_3_CrosswalkMid", new Vector3(-40.4f, 0.05f, 15.0f)),
                    ("WP_4_CrosswalkExit_West", FlattenGoal(streetCrossTrigger.transform.position))
                });

            Transform[] stage3 = CreateStageWaypoints(
                waypointsRoot.transform,
                "Stage_3_LocalStore",
                new (string name, Vector3 pos)[]
                {
                    ("WP_1_WestSidewalk_North", new Vector3(-46.8f, 0.05f, 28.0f)),
                    ("WP_2_WestSidewalk_Corner", new Vector3(-46.8f, 0.05f, 41.5f)),
                    ("WP_3_IntersectionNorth", new Vector3(-46.5f, 0.05f, 55.8f)),
                    ("WP_4_LocalStoreGoal", FlattenGoal(localStoreTrigger.transform.position))
                });

            Transform[] stage4 = CreateStageWaypoints(
                waypointsRoot.transform,
                "Stage_4_HomeSafeZone",
                new (string name, Vector3 pos)[]
                {
                    ("WP_1_PoliceExit_WestSidewalk", new Vector3(-78.5f, 0.05f, 64.0f)),
                    ("WP_2_WestSidewalk_Mid1", new Vector3(-78.5f, 0.05f, 80.0f)),
                    ("WP_3_WestSidewalk_Mid2", new Vector3(-78.5f, 0.05f, 96.0f)),
                    ("WP_4_HomeApproach", new Vector3(-78.5f, 0.05f, 104.0f)),
                    ("WP_5_HomeSafeGoal", FlattenGoal(homeTrigger.transform.position))
                });

            BuildPathGuideLine(
                guidanceRoot.transform,
                gameManager,
                followCamera,
                playerController.transform,
                dashedMat,
                stage1,
                stage2,
                stage3,
                stage4);

            BuildObjectiveBeacon(
                guidanceRoot.transform,
                gameManager,
                followCamera,
                ringMat,
                diamondMat);

            DisableLegacyTriggerGroundBeacons(suspicionTrigger, streetCrossTrigger, localStoreTrigger, homeTrigger);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Debug.Log("[GuidanceSetupTool] Sidewalk/crosswalk waypoints (RNT_Guidance/PathWaypoints), animated DashedPathLine, and InWorldObjectiveBeacon wired cleanly. Press Ctrl+S to save SampleScene.");
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            if (!AssetDatabase.IsValidFolder(GuidanceFolder))
            {
                AssetDatabase.CreateFolder("Assets/Materials", "Guidance");
            }
        }

        private static Texture2D EnsureDashedPathTexture()
        {
            const int width = 128;
            const int height = 32;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);

            for (int y = 0; y < height; y++)
            {
                float vDist = Mathf.Abs((y + 0.5f) / height - 0.5f) * 2f; // 0 at center, 1 at edge
                float vAlpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((vDist - 0.35f) / 0.65f));
                float core = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01((vDist - 0.15f) / 0.55f));

                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    // Dash occupies u in [0.14, 0.72], gap in [0.72, 1.0] & [0.0, 0.14]
                    float dashAlpha = 0f;
                    if (u >= 0.14f && u <= 0.72f)
                    {
                        float fadeIn = Mathf.Clamp01((u - 0.14f) / 0.08f);
                        float fadeOut = Mathf.Clamp01((0.72f - u) / 0.08f);
                        dashAlpha = Mathf.Min(fadeIn, fadeOut);
                    }

                    float alpha = vAlpha * dashAlpha;
                    Color pixel = Color.Lerp(new Color(1f, 0.86f, 0.32f, alpha), new Color(1f, 0.98f, 0.85f, alpha), core * 0.65f);
                    tex.SetPixel(x, y, pixel);
                }
            }

            tex.Apply();
            File.WriteAllBytes(DashedTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(DashedTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(DashedTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(DashedTexPath);
        }

        private static Texture2D EnsureGroundRingTexture()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                float ny = ((y + 0.5f) / size) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);

                    // Main outer ring around r = 0.78 + subtle inner ring around r = 0.50
                    float outerRing = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.095f, 2f));
                    float innerRing = 0.45f * Mathf.Exp(-Mathf.Pow((r - 0.50f) / 0.055f, 2f));
                    float centerGlow = 0.14f * Mathf.Clamp01(1f - r / 0.85f);

                    float alpha = Mathf.Clamp01(outerRing + innerRing + centerGlow);
                    if (r > 0.98f) alpha = 0f;

                    Color pixel = Color.Lerp(new Color(1f, 0.82f, 0.22f, alpha), new Color(1f, 0.96f, 0.78f, alpha), outerRing * 0.55f);
                    tex.SetPixel(x, y, pixel);
                }
            }

            tex.Apply();
            File.WriteAllBytes(RingTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(RingTexPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(RingTexPath) as TextureImporter;
            if (importer != null)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(RingTexPath);
        }

        private static Material EnsureTransparentUnlitMaterial(string path, Texture2D tex, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureOpaqueUnlitMaterial(string path, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform[] CreateStageWaypoints(Transform parent, string stageName, (string name, Vector3 pos)[] points)
        {
            GameObject stageObj = new GameObject(stageName);
            stageObj.transform.SetParent(parent, false);

            Transform[] result = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                GameObject wp = new GameObject(points[i].name);
                wp.transform.SetParent(stageObj.transform, false);
                wp.transform.position = points[i].pos;
                result[i] = wp.transform;
            }

            return result;
        }

        private static void BuildPathGuideLine(
            Transform guidanceRoot,
            GameManager gameManager,
            FollowCamera followCamera,
            Transform playerTransform,
            Material dashedMat,
            Transform[] stage1,
            Transform[] stage2,
            Transform[] stage3,
            Transform[] stage4)
        {
            GameObject lineObj = new GameObject("DashedPathLine");
            lineObj.transform.SetParent(guidanceRoot, false);
            // Rotate +90 on X so TransformZ (+Z) points straight up, laying the LineRenderer flat facing cameras above
            lineObj.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            lineObj.layer = 0; // Visible to both Main Camera and MinimapCamera

            LineRenderer lr = lineObj.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.alignment = LineAlignment.TransformZ;
            lr.textureMode = LineTextureMode.Tile;
            lr.textureScale = new Vector2(0.55f, 1f);
            lr.startWidth = 0.48f;
            lr.endWidth = 0.48f;
            lr.numCornerVertices = 4;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.sharedMaterial = dashedMat;
            lr.enabled = false;

            ObjectivePathGuide pathGuide = lineObj.AddComponent<ObjectivePathGuide>();
            SerializedObject pgSo = new SerializedObject(pathGuide);
            pgSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            pgSo.FindProperty("followCamera").objectReferenceValue = followCamera;
            pgSo.FindProperty("playerTransform").objectReferenceValue = playerTransform;
            pgSo.FindProperty("pathLine").objectReferenceValue = lr;

            SerializedProperty stagesProp = pgSo.FindProperty("routeStages");
            stagesProp.arraySize = 4;
            WriteStageElement(stagesProp.GetArrayElementAtIndex(0), StoryBeatId.Suspicion, stage1);
            WriteStageElement(stagesProp.GetArrayElementAtIndex(1), StoryBeatId.StreetCross, stage2);
            WriteStageElement(stagesProp.GetArrayElementAtIndex(2), StoryBeatId.LocalStore, stage3);
            WriteStageElement(stagesProp.GetArrayElementAtIndex(3), StoryBeatId.HomeSafeZone, stage4);

            pgSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WriteStageElement(SerializedProperty stageProp, StoryBeatId beatId, Transform[] waypoints)
        {
            stageProp.FindPropertyRelative("beatId").enumValueIndex = (int)beatId;
            SerializedProperty wpProp = stageProp.FindPropertyRelative("waypoints");
            wpProp.arraySize = waypoints.Length;
            for (int i = 0; i < waypoints.Length; i++)
            {
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
            }
        }

        private static void BuildObjectiveBeacon(
            Transform guidanceRoot,
            GameManager gameManager,
            FollowCamera followCamera,
            Material ringMat,
            Material diamondMat)
        {
            GameObject beaconObj = new GameObject("InWorldObjectiveBeacon");
            beaconObj.transform.SetParent(guidanceRoot, false);

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(beaconObj.transform, false);

            // Glowing ground ring
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ring.name = "GroundRing";
            ring.transform.SetParent(visualRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(3.0f, 3.0f, 1f);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ConfigureRenderer(ring.GetComponent<Renderer>(), ringMat);

            // Floating bobbing & rotating gold diamond + downward chevron
            GameObject floatingMarker = new GameObject("FloatingMarker");
            floatingMarker.transform.SetParent(visualRoot.transform, false);
            floatingMarker.transform.localPosition = new Vector3(0f, 2.15f, 0f);

            GameObject diamond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            diamond.name = "DiamondTop";
            diamond.transform.SetParent(floatingMarker.transform, false);
            diamond.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            diamond.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            diamond.transform.localScale = new Vector3(0.46f, 0.46f, 0.46f);
            Object.DestroyImmediate(diamond.GetComponent<Collider>());
            ConfigureRenderer(diamond.GetComponent<Renderer>(), diamondMat);

            CreateChevronArm(floatingMarker.transform, "DownChevronLeft", new Vector3(-0.18f, -0.32f, 0f), 40f, diamondMat);
            CreateChevronArm(floatingMarker.transform, "DownChevronRight", new Vector3(0.18f, -0.32f, 0f), -40f, diamondMat);

            visualRoot.SetActive(false);

            ObjectiveBeacon beacon = beaconObj.AddComponent<ObjectiveBeacon>();
            SerializedObject bSo = new SerializedObject(beacon);
            bSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            bSo.FindProperty("followCamera").objectReferenceValue = followCamera;
            bSo.FindProperty("beaconVisualRoot").objectReferenceValue = visualRoot;
            bSo.FindProperty("groundRingTransform").objectReferenceValue = ring.transform;
            bSo.FindProperty("floatingMarkerTransform").objectReferenceValue = floatingMarker.transform;
            bSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateChevronArm(Transform parent, string name, Vector3 localPos, float zAngle, Material mat)
        {
            GameObject arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            arm.name = name;
            arm.transform.SetParent(parent, false);
            arm.transform.localPosition = localPos;
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, zAngle);
            arm.transform.localScale = new Vector3(0.14f, 0.52f, 0.14f);
            Object.DestroyImmediate(arm.GetComponent<Collider>());
            ConfigureRenderer(arm.GetComponent<Renderer>(), mat);
        }

        private static void DisableLegacyTriggerGroundBeacons(params StoryTrigger[] triggers)
        {
            foreach (StoryTrigger trigger in triggers)
            {
                if (trigger == null) continue;

                Transform legacyBeacon = trigger.transform.Find("GroundBeacon");
                if (legacyBeacon != null)
                {
                    legacyBeacon.gameObject.SetActive(false);
                }

                SerializedObject stSo = new SerializedObject(trigger);
                stSo.FindProperty("visualBeacon").objectReferenceValue = null;
                stSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void ConfigureRenderer(Renderer r, Material mat)
        {
            if (r == null) return;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Vector3 FlattenGoal(Vector3 triggerPos)
        {
            return new Vector3(triggerPos.x, 0.05f, triggerPos.z);
        }

        private static StoryTrigger FindTriggerByBeat(StoryBeatId beatId)
        {
            StoryTrigger[] triggers = Object.FindObjectsByType<StoryTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (StoryTrigger t in triggers)
            {
                if (t.BeatId == beatId)
                {
                    return t;
                }
            }
            return null;
        }
    }
}
