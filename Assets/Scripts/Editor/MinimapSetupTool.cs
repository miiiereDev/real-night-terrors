using RealNightTerrors.AI;
using RealNightTerrors.Core;
using RealNightTerrors.Player;
using RealNightTerrors.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Idempotent Editor tool that sets up the top-left minimap (Orthographic MinimapCamera,
    /// MinimapFollow, 512x512 RenderTexture, HUD RawImage frame, MinimapIcon layer culling, and
    /// Player / Stalker / Objective markers) without altering character/tree placements or NavMesh.
    /// </summary>
    public static class MinimapSetupTool
    {
        private const string MinimapFolder = "Assets/Materials/Minimap";
        private const string RenderTexturePath = "Assets/Materials/Minimap/MinimapRenderTexture.renderTexture";
        private const string PlayerMatPath = "Assets/Materials/Minimap/Minimap_Player_Cyan.mat";
        private const string StalkerMatPath = "Assets/Materials/Minimap/Minimap_Stalker_Red.mat";
        private const string ObjectiveMatPath = "Assets/Materials/Minimap/Minimap_Objective_Gold.mat";

        [MenuItem("Tools/Real Night Terrors/6 - Setup Top-Left Minimap")]
        public static void SetupMinimap()
        {
            int minimapLayer = TagSetupTool.EnsureMinimapIconLayer();
            if (minimapLayer < 0)
            {
                Debug.LogError("[MinimapSetupTool] Could not register MinimapIcon layer in TagManager.");
                return;
            }

            GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
            PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
            FollowCamera followCamera = Object.FindFirstObjectByType<FollowCamera>();
            StalkerAI stalkerAI = Object.FindFirstObjectByType<StalkerAI>();
            Camera mainCam = Camera.main;

            if (gameManager == null || playerController == null || mainCam == null)
            {
                Debug.LogError("[MinimapSetupTool] Missing GameManager, PlayerController (MAIN CHARACTER), or Main Camera in active scene. Open SampleScene.unity first.");
                return;
            }

            EnsureFolders();

            RenderTexture minimapRT = EnsureRenderTexture();
            Material playerMat = EnsureUnlitMaterial(PlayerMatPath, new Color(0.10f, 0.92f, 1.00f, 1f));
            Material stalkerMat = EnsureUnlitMaterial(StalkerMatPath, new Color(1.00f, 0.22f, 0.22f, 1f));
            Material objectiveMat = EnsureUnlitMaterial(ObjectiveMatPath, new Color(1.00f, 0.84f, 0.16f, 1f));

            // Hide MinimapIcon layer from Main Camera so overhead markers never appear in gameplay view
            mainCam.cullingMask &= ~(1 << minimapLayer);

            (Camera minimapCamera, Transform objectiveMarker) = BuildMinimapRig(
                playerController.transform,
                minimapRT,
                objectiveMat,
                minimapLayer);

            AttachPlayerMarker(playerController.transform, playerMat, minimapLayer);

            if (stalkerAI != null)
            {
                AttachStalkerMarker(stalkerAI.transform, stalkerMat, minimapLayer);
            }
            else
            {
                Debug.LogWarning("[MinimapSetupTool] StalkerAI not found; skipped Stalker minimap marker.");
            }

            BuildTopLeftMinimapHud(gameManager, followCamera, minimapCamera, objectiveMarker, minimapRT);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Debug.Log("[MinimapSetupTool] Top-left MinimapCamera, RenderTexture, HUD RawImage, and MinimapIcon markers configured cleanly (placements & NavMesh untouched). Press Ctrl+S to save SampleScene.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
            {
                AssetDatabase.CreateFolder("Assets", "Materials");
            }

            if (!AssetDatabase.IsValidFolder(MinimapFolder))
            {
                AssetDatabase.CreateFolder("Assets/Materials", "Minimap");
            }
        }

        private static RenderTexture EnsureRenderTexture()
        {
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(RenderTexturePath);
            if (rt == null)
            {
                rt = new RenderTexture(512, 512, 16, RenderTextureFormat.ARGB32)
                {
                    name = "MinimapRenderTexture",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    useMipMap = false,
                    autoGenerateMips = false
                };
                rt.Create();
                AssetDatabase.CreateAsset(rt, RenderTexturePath);
            }
            return rt;
        }

        private static Material EnsureUnlitMaterial(string assetPath, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static (Camera, Transform) BuildMinimapRig(
            Transform playerTransform,
            RenderTexture minimapRT,
            Material objectiveMat,
            int minimapLayer)
        {
            GameObject existingRig = GameObject.Find("RNT_Minimap");
            if (existingRig != null)
            {
                Object.DestroyImmediate(existingRig);
            }

            GameObject rigRoot = new GameObject("RNT_Minimap");

            // Overhead Orthographic MinimapCamera (north-up, fixed height)
            GameObject camObj = new GameObject("MinimapCamera");
            camObj.transform.SetParent(rigRoot.transform, false);
            camObj.transform.SetPositionAndRotation(
                new Vector3(playerTransform.position.x, 60f, playerTransform.position.z),
                Quaternion.Euler(90f, 0f, 0f));

            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 24f;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.10f, 1f);
            cam.depth = -5f;
            cam.targetTexture = minimapRT;

            int uiLayer = LayerMask.NameToLayer("UI");
            cam.cullingMask = uiLayer >= 0 ? ~(1 << uiLayer) : ~0;

            UniversalAdditionalCameraData urpCamData = camObj.GetComponent<UniversalAdditionalCameraData>();
            if (urpCamData == null)
            {
                urpCamData = camObj.AddComponent<UniversalAdditionalCameraData>();
            }
            urpCamData.renderPostProcessing = false;
            urpCamData.renderShadows = false;

            MinimapFollow follow = camObj.AddComponent<MinimapFollow>();
            SerializedObject fSo = new SerializedObject(follow);
            fSo.FindProperty("target").objectReferenceValue = playerTransform;
            fSo.FindProperty("height").floatValue = 60f;
            fSo.ApplyModifiedPropertiesWithoutUndo();

            // Active Objective Marker (gold diamond moved dynamically by MinimapController)
            GameObject objMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            objMarker.name = "MinimapMarker_Objective";
            objMarker.transform.SetParent(rigRoot.transform, false);
            objMarker.transform.position = new Vector3(playerTransform.position.x, 31f, playerTransform.position.z);
            objMarker.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            objMarker.transform.localScale = new Vector3(2.8f, 0.08f, 2.8f);
            objMarker.layer = minimapLayer;
            Object.DestroyImmediate(objMarker.GetComponent<Collider>());
            ConfigureMarkerRenderer(objMarker.GetComponent<Renderer>(), objectiveMat);
            objMarker.SetActive(false);

            return (cam, objMarker.transform);
        }

        private static void AttachPlayerMarker(Transform playerTransform, Material playerMat, int minimapLayer)
        {
            DestroyExistingChild(playerTransform, "MinimapMarker_Player");

            GameObject markerRoot = new GameObject("MinimapMarker_Player");
            markerRoot.transform.SetParent(playerTransform, false);
            markerRoot.transform.localPosition = new Vector3(0f, 30f, 0f);
            markerRoot.transform.localRotation = Quaternion.identity;
            markerRoot.layer = minimapLayer;

            // Center cyan disc
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "PlayerDisc";
            disc.transform.SetParent(markerRoot.transform, false);
            disc.transform.localPosition = Vector3.zero;
            disc.transform.localScale = new Vector3(2.6f, 0.04f, 2.6f);
            disc.layer = minimapLayer;
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            ConfigureMarkerRenderer(disc.GetComponent<Renderer>(), playerMat);

            // Forward directional nose showing player facing direction
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "PlayerDirectionNose";
            nose.transform.SetParent(markerRoot.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.02f, 1.35f);
            nose.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            nose.transform.localScale = new Vector3(1.8f, 0.06f, 1.8f);
            nose.layer = minimapLayer;
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            ConfigureMarkerRenderer(nose.GetComponent<Renderer>(), playerMat);
        }

        private static void AttachStalkerMarker(Transform stalkerTransform, Material stalkerMat, int minimapLayer)
        {
            DestroyExistingChild(stalkerTransform, "MinimapMarker_Stalker");

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "MinimapMarker_Stalker";
            disc.transform.SetParent(stalkerTransform, false);
            disc.transform.localPosition = new Vector3(0f, 30f, 0f);
            disc.transform.localRotation = Quaternion.identity;
            disc.transform.localScale = new Vector3(2.8f, 0.05f, 2.8f);
            disc.layer = minimapLayer;
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            ConfigureMarkerRenderer(disc.GetComponent<Renderer>(), stalkerMat);
        }

        private static void BuildTopLeftMinimapHud(
            GameManager gameManager,
            FollowCamera followCamera,
            Camera minimapCamera,
            Transform objectiveMarker,
            RenderTexture minimapRT)
        {
            GameObject uiRoot = GameObject.Find("RNT_UI") ?? new GameObject("RNT_UI");
            Transform hudTr = uiRoot.transform.Find("HUD_Canvas");
            GameObject hudObj = hudTr != null ? hudTr.gameObject : CreateHudCanvas(uiRoot.transform);

            // Shift ObjectivePanel cleanly right of the minimap if present
            Transform objectivePanel = hudObj.transform.Find("ObjectivePanel");
            if (objectivePanel != null)
            {
                RectTransform objRect = objectivePanel.GetComponent<RectTransform>();
                if (objRect != null && objRect.anchoredPosition.x < 250f)
                {
                    objRect.anchoredPosition = new Vector2(256f, -24f);
                }
            }

            Transform existingMinimap = hudObj.transform.Find("MinimapPanel");
            if (existingMinimap != null)
            {
                Object.DestroyImmediate(existingMinimap.gameObject);
            }

            // Outer frame matching TimerPanel styling
            GameObject minimapPanel = CreateUIObject("MinimapPanel", hudObj.transform);
            RectTransform panelRect = minimapPanel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(28f, -24f);
            panelRect.sizeDelta = new Vector2(212f, 240f);
            minimapPanel.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.84f);

            TMP_Text headerLabel = CreateTMPText(
                "MinimapLabel",
                minimapPanel.transform,
                "MINIMAP",
                12f,
                FontStyles.Bold,
                new Color(0.75f, 0.80f, 0.88f, 1f));
            RectTransform hRect = headerLabel.rectTransform;
            hRect.anchorMin = new Vector2(0f, 1f);
            hRect.anchorMax = new Vector2(1f, 1f);
            hRect.pivot = new Vector2(0.5f, 1f);
            hRect.anchoredPosition = new Vector2(0f, -6f);
            hRect.sizeDelta = new Vector2(0f, 22f);
            headerLabel.alignment = TextAlignmentOptions.Center;

            // Inner border + RawImage displaying RenderTexture
            GameObject border = CreateUIObject("MinimapBorder", minimapPanel.transform);
            RectTransform borderRect = border.GetComponent<RectTransform>();
            borderRect.anchorMin = new Vector2(0.5f, 0f);
            borderRect.anchorMax = new Vector2(0.5f, 0f);
            borderRect.pivot = new Vector2(0.5f, 0f);
            borderRect.anchoredPosition = new Vector2(0f, 8f);
            borderRect.sizeDelta = new Vector2(198f, 198f);
            border.AddComponent<Image>().color = new Color(0.14f, 0.18f, 0.28f, 1f);

            GameObject rawImgObj = CreateUIObject("MinimapImage", border.transform);
            RectTransform rawRect = rawImgObj.GetComponent<RectTransform>();
            rawRect.anchorMin = Vector2.zero;
            rawRect.anchorMax = Vector2.one;
            rawRect.offsetMin = new Vector2(2f, 2f);
            rawRect.offsetMax = new Vector2(-2f, -2f);

            RawImage rawImage = rawImgObj.AddComponent<RawImage>();
            rawImage.texture = minimapRT;
            rawImage.raycastTarget = false;

            // Subtle North indicator badge on top-center edge of map
            GameObject northPill = CreateUIObject("NorthBadge", border.transform);
            RectTransform nRect = northPill.GetComponent<RectTransform>();
            nRect.anchorMin = new Vector2(0.5f, 1f);
            nRect.anchorMax = new Vector2(0.5f, 1f);
            nRect.pivot = new Vector2(0.5f, 1f);
            nRect.anchoredPosition = new Vector2(0f, -4f);
            nRect.sizeDelta = new Vector2(22f, 18f);
            northPill.AddComponent<Image>().color = new Color(0.05f, 0.07f, 0.12f, 0.88f);

            TMP_Text northText = CreateTMPText("NorthText", northPill.transform, "N", 12f, FontStyles.Bold, new Color(1.0f, 0.78f, 0.34f, 1f));
            RectTransform ntRect = northText.rectTransform;
            ntRect.anchorMin = Vector2.zero;
            ntRect.anchorMax = Vector2.one;
            ntRect.offsetMin = Vector2.zero;
            ntRect.offsetMax = Vector2.zero;
            northText.alignment = TextAlignmentOptions.Center;

            // Attach MinimapController onto HUD_Canvas so it continues ticking when MinimapPanel hides
            MinimapController controller = hudObj.GetComponent<MinimapController>();
            if (controller == null)
            {
                controller = hudObj.AddComponent<MinimapController>();
            }

            SerializedObject mcSo = new SerializedObject(controller);
            mcSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            mcSo.FindProperty("followCamera").objectReferenceValue = followCamera;
            mcSo.FindProperty("minimapCamera").objectReferenceValue = minimapCamera;
            mcSo.FindProperty("minimapPanel").objectReferenceValue = minimapPanel;
            mcSo.FindProperty("objectiveMarker").objectReferenceValue = objectiveMarker;
            mcSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateHudCanvas(Transform parent)
        {
            GameObject canvasObj = new GameObject("HUD_Canvas");
            canvasObj.transform.SetParent(parent, false);
            canvasObj.layer = LayerMask.NameToLayer("UI");

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();
            return canvasObj;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            return go;
        }

        private static TMP_Text CreateTMPText(string name, Transform parent, string text, float fontSize, FontStyles style, Color color)
        {
            GameObject go = CreateUIObject(name, parent);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void ConfigureMarkerRenderer(Renderer r, Material mat)
        {
            if (r == null) return;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void DestroyExistingChild(Transform parent, string childName)
        {
            Transform existing = parent.Find(childName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
        }
    }
}
