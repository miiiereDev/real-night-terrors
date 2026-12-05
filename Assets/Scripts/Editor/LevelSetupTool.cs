using System.Collections.Generic;
using RealNightTerrors.Player;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace RealNightTerrors.Editor
{
    /// <summary>
    /// Idempotent Editor tool that organizes SampleScene.unity into a playable linear
    /// night-street route (Party House -> Crosswalk -> Local Store -> Police Station -> Home),
    /// rebuilds MAIN CHARACTER cleanly, stages NPCs with URP material variants, adds
    /// street lamps & static dialogue camera anchors, and bakes the NavMeshSurface.
    /// </summary>
    public static class LevelSetupTool
    {
        private const string FemalePrefabPath = "Assets/LOWPOLY PEOPLE/Prefabs/MP_Female_A1F Woman.prefab";
        private const string MalePrefabPath = "Assets/LOWPOLY PEOPLE/Prefabs/MP_Male_A1F Man.prefab";
        private const string StandAnimPath = "Assets/LOWPOLY PEOPLE/Animations/Stand.anim";
        private const string WalkAnimPath = "Assets/LOWPOLY PEOPLE/Animations/Walk.anim";
        private const string LocomotionControllerPath = "Assets/Animations/CharacterLocomotion.controller";

        private const string MaleJacketMatPath = "Assets/LOWPOLY PEOPLE/Materials/Man/Male_A1_Tops_Jacket1.mat";
        private const string MalePantsMatPath = "Assets/LOWPOLY PEOPLE/Materials/Man/Male_A1_Bottoms_100.mat";
        private const string FemaleJacketMatPath = "Assets/LOWPOLY PEOPLE/Materials/Woman/Female_A1_Tops_Jacket1.mat";
        private const string FemalePantsMatPath = "Assets/LOWPOLY PEOPLE/Materials/Woman/Female_A1_Bottoms_100.mat";

        private const string MaleNavyJacketTexPath = "Assets/LOWPOLY PEOPLE/Textures/MP_Male_A1_Tops_Jacket1_navy.png";
        private const string MaleNavyPantsTexPath = "Assets/LOWPOLY PEOPLE/Textures/MP_Male_A1_Bottoms_100_navy.png";
        private const string FemaleYellowJacketTexPath = "Assets/LOWPOLY PEOPLE/Textures/MP_Female_A1_Tops_Jacket1_yellow.png";
        private const string FemaleNavyPantsTexPath = "Assets/LOWPOLY PEOPLE/Textures/MP_Female_A1_Bottoms_100_navy.png";

        private const string StreetLampPrefabPath = "Assets/POLYGON city pack/Prefabs/Lamps/street_lamp 1 prefab.prefab";
        private const string HomeBuildingPrefabPath = "Assets/POLYGON city pack/Prefabs/Buildings/Building_A_prefab.prefab";
        private const string CrosswalkMatPath = "Assets/Materials/Crosswalk_White.mat";

        [MenuItem("Tools/Real Night Terrors/1 - Setup Street Level & Characters")]
        public static void SetupStreetLevel()
        {
            TagSetupTool.EnsureTags(false);
            EnsureFolders();

            RuntimeAnimatorController locomotionController = EnsureLocomotionController();

            Material stalkerJacket = CreateOrUpdateMaterial(
                "Assets/Materials/Characters/Stalker_Jacket_Dark.mat",
                MaleJacketMatPath,
                MaleNavyJacketTexPath,
                new Color(0.22f, 0.22f, 0.26f, 1f));

            Material stalkerPants = CreateOrUpdateMaterial(
                "Assets/Materials/Characters/Stalker_Pants_Dark.mat",
                MalePantsMatPath,
                MaleNavyPantsTexPath,
                new Color(0.22f, 0.22f, 0.25f, 1f));

            Material policeJacket = CreateOrUpdateMaterial(
                "Assets/Materials/Characters/Police_Jacket_Navy.mat",
                MaleJacketMatPath,
                MaleNavyJacketTexPath,
                new Color(0.85f, 0.90f, 1.0f, 1f));

            Material policePants = CreateOrUpdateMaterial(
                "Assets/Materials/Characters/Police_Pants_Navy.mat",
                MalePantsMatPath,
                MaleNavyPantsTexPath,
                new Color(0.85f, 0.90f, 1.0f, 1f));

            Material storeWomanJacket = CreateOrUpdateMaterial(
                "Assets/Materials/Characters/StoreWoman_Jacket_Yellow.mat",
                FemaleJacketMatPath,
                FemaleYellowJacketTexPath,
                Color.white);

            Material storeWomanPants = CreateOrUpdateMaterial(
                "Assets/Materials/Characters/StoreWoman_Pants_Navy.mat",
                FemalePantsMatPath,
                FemaleNavyPantsTexPath,
                Color.white);

            Material crosswalkMat = EnsureCrosswalkMaterial();

            CleanupPrototypeClutter();
            EnsureSidewalkCollidersAndFlatIntersections();

            GameObject mainCharacter = SetupMainCharacter(locomotionController);
            FollowCamera followCam = SetupMainCamera(mainCharacter.transform);

            PlayerController playerController = mainCharacter.GetComponent<PlayerController>();
            if (playerController != null && followCam != null)
            {
                SerializedObject pcSo = new SerializedObject(playerController);
                pcSo.FindProperty("cameraTransform").objectReferenceValue = followCam.transform;
                pcSo.FindProperty("animator").objectReferenceValue = mainCharacter.GetComponent<Animator>();
                pcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            SetupCharacters(
                locomotionController,
                stalkerJacket, stalkerPants,
                storeWomanJacket, storeWomanPants,
                policeJacket, policePants);

            SetupStreetProps(crosswalkMat);
            SetupStreetLighting();
            SetupCameraAnchorsAndLandmarks();
            SetupAndBakeNavMesh();

            AssetDatabase.SaveAssets();
            Scene activeScene = SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);

            Debug.Log("[LevelSetupTool] Street level, MAIN CHARACTER, NPCs, street lamps, camera anchors, and NavMeshSurface setup complete. Press Ctrl+S to save SampleScene.");
        }

        private static void EnsureFolders()
        {
            EnsureFolder("Assets", "Animations");
            EnsureFolder("Assets", "Materials");
            EnsureFolder("Assets/Materials", "Characters");
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string fullPath = $"{parent}/{folderName}";
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }

        private static RuntimeAnimatorController EnsureLocomotionController()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(LocomotionControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(LocomotionControllerPath);
            }

            AnimationClip standClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(StandAnimPath);
            AnimationClip walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>(WalkAnimPath);

            bool hasParam = false;
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (p.name == "IsWalking" && p.type == AnimatorControllerParameterType.Bool)
                {
                    hasParam = true;
                    break;
                }
            }

            if (!hasParam)
            {
                controller.AddParameter("IsWalking", AnimatorControllerParameterType.Bool);
            }

            AnimatorStateMachine rootSm = controller.layers[0].stateMachine;
            AnimatorState standState = FindOrCreateState(rootSm, "Stand", new Vector3(260f, 60f, 0f));
            AnimatorState walkState = FindOrCreateState(rootSm, "Walk", new Vector3(260f, 160f, 0f));

            standState.motion = standClip;
            walkState.motion = walkClip;
            rootSm.defaultState = standState;

            EnsureBoolTransition(standState, walkState, "IsWalking", true);
            EnsureBoolTransition(walkState, standState, "IsWalking", false);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState FindOrCreateState(AnimatorStateMachine sm, string stateName, Vector3 pos)
        {
            foreach (ChildAnimatorState child in sm.states)
            {
                if (child.state.name == stateName)
                {
                    return child.state;
                }
            }

            return sm.AddState(stateName, pos);
        }

        private static void EnsureBoolTransition(AnimatorState from, AnimatorState to, string paramName, bool expectedValue)
        {
            foreach (AnimatorStateTransition existing in from.transitions)
            {
                if (existing.destinationState == to)
                {
                    existing.hasExitTime = false;
                    existing.duration = 0.15f;
                    return;
                }
            }

            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0.15f;
            t.AddCondition(expectedValue ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, paramName);
        }

        private static Material CreateOrUpdateMaterial(string destPath, string sourceMatPath, string texturePath, Color baseColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(destPath);
            if (mat == null)
            {
                if (!AssetDatabase.CopyAsset(sourceMatPath, destPath))
                {
                    Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, destPath);
                }
                else
                {
                    mat = AssetDatabase.LoadAssetAtPath<Material>(destPath);
                }
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureCrosswalkMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CrosswalkMatPath);
            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, CrosswalkMatPath);
            }

            Color stripeColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", stripeColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", stripeColor);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void CleanupPrototypeClutter()
        {
            string[] obsoleteNames = { "box1", "info1", "Plane", "Plane (1)" };
            foreach (string objName in obsoleteNames)
            {
                GameObject go = GameObject.Find(objName);
                if (go != null && go.activeSelf)
                {
                    go.SetActive(false);
                }
            }
        }

        private static void EnsureSidewalkCollidersAndFlatIntersections()
        {
            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (GameObject go in allObjects)
            {
                if (go.name.StartsWith("Sidewalk_10"))
                {
                    MeshFilter[] filters = go.GetComponentsInChildren<MeshFilter>(true);
                    foreach (MeshFilter mf in filters)
                    {
                        if (mf.sharedMesh != null && mf.GetComponent<Collider>() == null)
                        {
                            mf.gameObject.AddComponent<MeshCollider>();
                        }
                    }
                }
                else if (go.name == "Plane (6)" || go.name == "Plane (7)")
                {
                    Vector3 pos = go.transform.position;
                    if (pos.y < -0.05f)
                    {
                        pos.y = -0.01f;
                        go.transform.position = pos;
                    }
                }
            }
        }

        private static GameObject SetupMainCharacter(RuntimeAnimatorController locomotionController)
        {
            GameObject mainChar = GameObject.Find("MAIN CHARACTER");
            if (mainChar == null)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FemalePrefabPath);
                mainChar = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                mainChar.name = "MAIN CHARACTER";
            }

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = GameObject.Find("Main Camera");
                if (camObj != null) mainCam = camObj.GetComponent<Camera>();
            }

            if (mainCam != null && mainCam.transform.IsChildOf(mainChar.transform))
            {
                mainCam.transform.SetParent(null, true);
            }

            RemoveMissingScriptsRecursively(mainChar);

            BoxCollider oldBox = mainChar.GetComponent<BoxCollider>();
            if (oldBox != null) Object.DestroyImmediate(oldBox);

            Rigidbody oldRb = mainChar.GetComponent<Rigidbody>();
            if (oldRb != null) Object.DestroyImmediate(oldRb);

            Animator[] animators = mainChar.GetComponentsInChildren<Animator>(true);
            foreach (Animator anim in animators)
            {
                if (anim.gameObject != mainChar)
                {
                    Object.DestroyImmediate(anim);
                }
            }

            Animator rootAnim = mainChar.GetComponent<Animator>();
            if (rootAnim == null)
            {
                rootAnim = mainChar.AddComponent<Animator>();
            }
            rootAnim.runtimeAnimatorController = locomotionController;
            rootAnim.applyRootMotion = false;

            CharacterController cc = mainChar.GetComponent<CharacterController>();
            if (cc == null)
            {
                cc = mainChar.AddComponent<CharacterController>();
            }
            cc.height = 1.75f;
            cc.radius = 0.30f;
            cc.center = new Vector3(0f, 0.88f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;

            if (mainChar.GetComponent<PlayerController>() == null)
            {
                mainChar.AddComponent<PlayerController>();
            }

            mainChar.tag = "Player";
            mainChar.transform.SetPositionAndRotation(new Vector3(-34.5f, 0.05f, -38f), Quaternion.identity);
            return mainChar;
        }

        private static FollowCamera SetupMainCamera(Transform target)
        {
            GameObject camObj = Camera.main != null ? Camera.main.gameObject : GameObject.Find("Main Camera");
            if (camObj == null)
            {
                camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            camObj.transform.SetParent(null, true);
            camObj.transform.position = target.position + new Vector3(0f, 2.4f, -3.5f);
            camObj.transform.LookAt(target.position + new Vector3(0f, 1.55f, 0f));

            FollowCamera followCam = camObj.GetComponent<FollowCamera>();
            if (followCam == null)
            {
                followCam = camObj.AddComponent<FollowCamera>();
            }

            SerializedObject fcSo = new SerializedObject(followCam);
            fcSo.FindProperty("target").objectReferenceValue = target;
            fcSo.ApplyModifiedPropertiesWithoutUndo();

            return followCam;
        }

        private static void SetupCharacters(
            RuntimeAnimatorController locomotionController,
            Material stalkerJacket, Material stalkerPants,
            Material storeWomanJacket, Material storeWomanPants,
            Material policeJacket, Material policePants)
        {
            Transform charParent = GetOrCreateContainer("RNT_Characters");

            // Stalker
            GameObject stalker = GameObject.Find("Stalker_NPC") ?? GameObject.Find("MP_Male_A1F Man");
            if (stalker == null)
            {
                GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MalePrefabPath);
                stalker = (GameObject)PrefabUtility.InstantiatePrefab(malePrefab);
            }
            stalker.name = "Stalker_NPC";
            stalker.transform.SetParent(charParent, true);
            stalker.transform.SetPositionAndRotation(new Vector3(-34.5f, 0.05f, -50f), Quaternion.identity);
            stalker.tag = "Stalker";
            ConfigureCharacterAnimator(stalker, locomotionController);
            ApplyClothingMaterials(stalker, stalkerJacket, stalkerPants);

            // Store Woman NPC (stays in Stand idle)
            GameObject storeWoman = GameObject.Find("StoreWoman_NPC");
            if (storeWoman == null)
            {
                GameObject femalePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FemalePrefabPath);
                storeWoman = (GameObject)PrefabUtility.InstantiatePrefab(femalePrefab);
                storeWoman.name = "StoreWoman_NPC";
            }
            storeWoman.transform.SetParent(charParent, true);
            storeWoman.transform.SetPositionAndRotation(new Vector3(-43.5f, 0.05f, 57.5f), Quaternion.Euler(0f, 160f, 0f));
            storeWoman.tag = "NPC";
            ConfigureCharacterAnimator(storeWoman, locomotionController);
            ApplyClothingMaterials(storeWoman, storeWomanJacket, storeWomanPants);

            // Police NPC (inactive until Police arrival beat; stays in Stand idle)
            GameObject policeNpc = FindObjectIncludingInactive("Police_NPC");
            if (policeNpc == null)
            {
                GameObject malePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MalePrefabPath);
                policeNpc = (GameObject)PrefabUtility.InstantiatePrefab(malePrefab);
                policeNpc.name = "Police_NPC";
            }
            policeNpc.transform.SetParent(charParent, true);
            policeNpc.transform.SetPositionAndRotation(new Vector3(-73.5f, 0.05f, 52.5f), Quaternion.Euler(0f, 90f, 0f));
            policeNpc.tag = "NPC";
            ConfigureCharacterAnimator(policeNpc, locomotionController);
            ApplyClothingMaterials(policeNpc, policeJacket, policePants);
            policeNpc.SetActive(false);
        }

        private static void ConfigureCharacterAnimator(GameObject character, RuntimeAnimatorController controller)
        {
            RemoveMissingScriptsRecursively(character);

            Animator[] anims = character.GetComponentsInChildren<Animator>(true);
            foreach (Animator a in anims)
            {
                if (a.gameObject != character)
                {
                    Object.DestroyImmediate(a);
                }
            }

            Animator rootAnim = character.GetComponent<Animator>();
            if (rootAnim == null)
            {
                rootAnim = character.AddComponent<Animator>();
            }
            rootAnim.runtimeAnimatorController = controller;
            rootAnim.applyRootMotion = false;
        }

        private static void ApplyClothingMaterials(GameObject character, Material jacketMat, Material pantsMat)
        {
            Renderer[] renderers = character.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                if (r.name.Contains("Tops") && jacketMat != null)
                {
                    r.sharedMaterial = jacketMat;
                }
                else if (r.name.Contains("Bottoms") && pantsMat != null)
                {
                    r.sharedMaterial = pantsMat;
                }
            }
        }

        private static void SetupStreetProps(Material crosswalkMat)
        {
            Transform propsParent = RecreateContainer("RNT_Props");

            // Painted crosswalk across main N-S road at Z = 15
            GameObject crosswalk = new GameObject("Crosswalk");
            crosswalk.transform.SetParent(propsParent, false);
            crosswalk.transform.position = new Vector3(-40.4f, 0.025f, 15f);

            const int stripeCount = 6;
            const float startX = -44.1f;
            const float spacingX = 1.48f;
            for (int i = 0; i < stripeCount; i++)
            {
                GameObject stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = $"Crosswalk_Stripe_{i + 1}";
                stripe.transform.SetParent(crosswalk.transform, false);
                stripe.transform.position = new Vector3(startX + i * spacingX, 0.025f, 15f);
                stripe.transform.localScale = new Vector3(0.7f, 0.02f, 3.2f);
                Object.DestroyImmediate(stripe.GetComponent<Collider>());
                stripe.GetComponent<Renderer>().sharedMaterial = crosswalkMat;
            }

            // Lit Home building at the north end of the safe walk route
            GameObject homePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HomeBuildingPrefabPath);
            if (homePrefab != null)
            {
                GameObject homeObj = (GameObject)PrefabUtility.InstantiatePrefab(homePrefab);
                homeObj.name = "Home_Building";
                homeObj.transform.SetParent(propsParent, false);
                homeObj.transform.SetPositionAndRotation(new Vector3(-71.8f, 0f, 118f), Quaternion.Euler(0f, 180f, 0f));

                GameObject porchLightObj = new GameObject("Home_PorchLight");
                porchLightObj.transform.SetParent(homeObj.transform, false);
                porchLightObj.transform.position = new Vector3(-71.8f, 3.4f, 107.5f);
                Light porchLight = porchLightObj.AddComponent<Light>();
                porchLight.type = LightType.Point;
                porchLight.color = new Color(1.0f, 0.88f, 0.65f, 1f);
                porchLight.intensity = 24f;
                porchLight.range = 18f;
                porchLight.shadows = LightShadows.None;
            }
        }

        private static void SetupStreetLighting()
        {
            Transform lightingParent = RecreateContainer("RNT_Lighting");
            GameObject lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(StreetLampPrefabPath);

            Vector3[] lampPositions =
            {
                // Party house & main N-S street
                new Vector3(-31.5f, 0f, -35f),
                new Vector3(-48.5f, 0f, -15f),
                new Vector3(-31.5f, 0f, 5f),
                new Vector3(-48.5f, 0f, 20f),
                new Vector3(-31.5f, 0f, 38f),
                // Local Store (Shop_B)
                new Vector3(-40.5f, 0f, 56f),
                new Vector3(-47.0f, 0f, 56f),
                // E-W connector & Police Station
                new Vector3(-56.0f, 0f, 44f),
                new Vector3(-72.0f, 0f, 48f),
                new Vector3(-76.5f, 0f, 56f),
                // North street toward Home
                new Vector3(-66.5f, 0f, 72f),
                new Vector3(-77.5f, 0f, 88f),
                new Vector3(-66.5f, 0f, 104f)
            };

            for (int i = 0; i < lampPositions.Length; i++)
            {
                GameObject lampRoot;
                if (lampPrefab != null)
                {
                    lampRoot = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab);
                }
                else
                {
                    lampRoot = new GameObject();
                }

                lampRoot.name = $"StreetLamp_{i + 1:00}";
                lampRoot.transform.SetParent(lightingParent, false);
                lampRoot.transform.position = lampPositions[i];

                GameObject lightGo = new GameObject("LampLight");
                lightGo.transform.SetParent(lampRoot.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 4.8f, 0f);
                Light pointLight = lightGo.AddComponent<Light>();
                pointLight.type = LightType.Point;
                pointLight.color = new Color(1.0f, 0.82f, 0.55f, 1f);
                pointLight.intensity = 18f;
                pointLight.range = 16f;
                pointLight.shadows = LightShadows.None;
            }
        }

        private static void SetupCameraAnchorsAndLandmarks()
        {
            Transform anchorParent = RecreateContainer("RNT_CameraAnchors");

            CreateLookAnchor(
                anchorParent,
                "CamAnchor_StoreDialogue",
                new Vector3(-41.0f, 1.85f, 54.5f),
                new Vector3(-43.2f, 1.35f, 57.2f));

            CreateLookAnchor(
                anchorParent,
                "CamAnchor_PoliceDialogue",
                new Vector3(-69.5f, 1.85f, 50.8f),
                new Vector3(-73.0f, 1.35f, 52.5f));

            CreateMarker(anchorParent, "Landmark_PartyHouse", new Vector3(-34.5f, 0.05f, -38f), Quaternion.identity);
            CreateMarker(anchorParent, "Landmark_Home", new Vector3(-71.8f, 0.05f, 106f), Quaternion.identity);
        }

        private static void SetupAndBakeNavMesh()
        {
            Transform navParent = GetOrCreateContainer("RNT_Navigation");
            Transform surfaceTr = navParent.Find("Level_NavMesh");
            GameObject surfaceGo;
            if (surfaceTr == null)
            {
                surfaceGo = new GameObject("Level_NavMesh");
                surfaceGo.transform.SetParent(navParent, false);
            }
            else
            {
                surfaceGo = surfaceTr.gameObject;
            }

            NavMeshSurface surface = surfaceGo.GetComponent<NavMeshSurface>();
            if (surface == null)
            {
                surface = surfaceGo.AddComponent<NavMeshSurface>();
            }

            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
        }

        private static void CreateLookAnchor(Transform parent, string anchorName, Vector3 position, Vector3 lookTarget)
        {
            GameObject anchor = new GameObject(anchorName);
            anchor.transform.SetParent(parent, false);
            anchor.transform.position = position;
            anchor.transform.LookAt(lookTarget);
        }

        private static void CreateMarker(Transform parent, string markerName, Vector3 position, Quaternion rotation)
        {
            GameObject marker = new GameObject(markerName);
            marker.transform.SetParent(parent, false);
            marker.transform.SetPositionAndRotation(position, rotation);
        }

        private static Transform GetOrCreateContainer(string containerName)
        {
            GameObject existing = GameObject.Find(containerName);
            if (existing == null)
            {
                existing = new GameObject(containerName);
            }
            return existing.transform;
        }

        private static Transform RecreateContainer(string containerName)
        {
            GameObject existing = GameObject.Find(containerName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing);
            }
            return new GameObject(containerName).transform;
        }

        private static GameObject FindObjectIncludingInactive(string targetName)
        {
            Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Transform t in transforms)
            {
                if (t.name == targetName)
                {
                    return t.gameObject;
                }
            }
            return null;
        }

        private static void RemoveMissingScriptsRecursively(GameObject root)
        {
            var stack = new Stack<Transform>();
            stack.Push(root.transform);
            while (stack.Count > 0)
            {
                Transform current = stack.Pop();
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(current.gameObject);
                for (int i = 0; i < current.childCount; i++)
                {
                    stack.Push(current.GetChild(i));
                }
            }
        }
    }
}
