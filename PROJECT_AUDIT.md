# Unity Workspace Audit — *Real Night Terrors*

## 1. Unity Version & Packages
- **Unity Version:** `6000.3.14f1 (d68c3f99a318)` (`ProjectSettings/ProjectVersion.txt`; `productName`: `FINALSKO PAPASA AKO`).
- **Render Pipeline:** **URP 17.3.0** (`com.unity.render-pipelines.universal`).
- **Key Packages (`Packages/manifest.json`):** `com.unity.inputsystem` (`1.19.0`, `activeInputHandler: 2` = Both legacy & new), `com.unity.ugui` (`2.0.0`, includes TMP in Unity 6), `com.unity.ai.navigation` (`2.0.12`), `com.unity.timeline` (`1.8.12`), `com.unity.visualscripting` (`1.9.11`). **Not installed:** Cinemachine.
- **Tags & Layers (`ProjectSettings/TagManager.asset`):** None custom (`tags: []`, default layers & sorting layer only).

## 2. Scenes & Build Settings
- **Build Settings (`ProjectSettings/EditorBuildSettings.asset`):** Only `Assets/Scenes/SampleScene.unity` (enabled).
- **Other `.unity` files in `Assets/` (asset-pack demos only):** `POLYGON city pack/scene/DemoScene.unity`, `LOWPOLY PEOPLE/Scenes/DemoScene.unity`, `SimpleNaturePack/Scenes/SimpleNaturePack_Overview.unity`, and 10 `AllSkyFree/*/*.unity` skybox demo scenes.
- **`SampleScene.unity` Summary (~76 root objects):**
  - *Lighting/Post:* `Directional Light` (dim night-tinted), `Global Volume` (`SampleSceneProfile.asset`).
  - *Characters:* `MAIN CHARACTER` (`MP_Female_A1F Woman` prefab with child `Main Camera` + `AllSky_Night_MoonBurst Equirect` skybox, `femaleMovementCodes`, `femaleCollisions`, `BoxCollider`, unconstrained `Rigidbody`, custom AnimatorController); `MP_Male_A1F Man` (static, no scripts/colliders).
  - *Environment Blockout:* 23 `POLYGON city pack` buildings (`Police_station_prefab`, `Shop_B_prefab`, `Bank_prefab`, `Building_*`), 6 `Sidewalk_10` pieces, 7 ground/road `Plane` objects, 23 `SimpleNaturePack` trees, plus prototype `box1` cube & inactive `info1` quad.
  - *Absent in scene:* No baked NavMesh (`m_NavMeshData: {fileID: 0}`), no Canvas/UI, no AudioSources, no street lamps placed.

## 3. Existing Scripts (`Assets/**/*.cs`)
*(Verified via `real-night-terrors.slnx` & `.csproj`; excludes URP template `TutorialInfo/Scripts/Readme.cs` & `ReadmeEditor.cs`.)*

| Path | Class | Summary | Status |
|---|---|---|---|
| `Assets/Scripts/cameraMovement.cs` | `CameraMove` | Mouse-orbit camera using legacy `Input.GetAxis`. | **broken** (filename ≠ class name; unattachable; unused `Player`; no null-check on `lookAt`) |
| `Assets/Scripts/femaleCollisions.cs` | `femaleCollisions` | Toggles `infobox1` on `OnCollisionEnter`/`Exit` with `"box1"`. | **WIP** (hardcoded `"box1"` name; uses solid collision instead of trigger) |
| `Assets/Scripts/femaleMovementCodes.cs` | `femaleMovementCodes` | Legacy axis movement/rotation + sets Animator int `"femaleInteger"`. | **broken** (unscaled `Rotate`, non-physics `Translate` vs `Rigidbody`, per-frame `Debug.Log`, buggy `else if (t==0 \|\| r==0)`) |

## 4. 3D Models, Prefabs & Animations
| Need (*Real Night Terrors*) | Status | Usable Assets in `Assets/` |
|---|---|---|
| Night street / environment | **Present** | `POLYGON city pack/` (buildings, `Floor/` roads/sidewalks, `Lamps/Lamp_1..6`, `Props/` benches/bins/hydrants/fences/phone booth, `traffic signs/`); `SimpleNaturePack/` (trees/bushes/rocks); `AllSkyFree/` (`Night MoonBurst`, `Cold Night`, `Cartoon Base NightSky`). |
| House | **Partial** | Generic residential building shells in `POLYGON city pack/Prefabs/Buildings/` (exteriors only). |
| Local store | **Partial** | `Shop_A_prefab`, `Shop_B_prefab`, `Shop_C_prefab` (exteriors only). |
| Police station / car | **Partial** | `Police_station_prefab` (exterior only). **Police car missing.** |
| MC woman | **Present** | `LOWPOLY PEOPLE/Prefabs/MP_Female_A1F Woman.prefab` (Humanoid rigged, blend shapes). |
| Stalker man | **Present** | `LOWPOLY PEOPLE/Prefabs/MP_Male_A1F Man.prefab` (Humanoid rigged; recolorable jacket/pants). |
| Woman NPC | **Reusable** | Duplicate `MP_Female_A1F Woman.prefab` with alternate hair/texture variants in `LOWPOLY PEOPLE/`. |
| Police NPC | **Partial** | Can reuse `MP_Male_A1F Man.prefab` with `MP_Male_A1_Tops_Jacket1_navy.png`; no police hat/uniform mesh. |
| 3D phone / 2D phone UI | **Missing** | None (only street `phone booth prefab`). |
| Animations | **Minimal** | Only `Stand.anim` & `Walk.anim` in `LOWPOLY PEOPLE/Animations/`. |

- **Explicitly Missing:** Police car/vehicles; enterable interiors (house, store, police station); 3D smartphone & 2D phone UI; police uniform/hat props; animations (sprint/run, look-back/panic, phone-hold/texting, stalker lurk/chase/grab, NPC talk/idle).

## 5. UI, Audio & Fonts
- **UI Prefabs / Sprites:** **Absent** (no `Assets/UI/`, no `Assets/Sprites/`, no Canvas in scene; only `TutorialInfo/Icons/URP.png`).
- **Fonts:** **Absent** (no `Assets/Fonts/`, no `Assets/TextMesh Pro/` TMP Essential Resources imported).
- **Audio (SFX / BGM):** **Absent** (no `Assets/Audio/` or `Assets/Sounds/`, zero audio clips).

## 6. Readiness Verdict
- **Visual foundation exists:** Unity 6 URP, night skyboxes (`AllSkyFree`), modular city exteriors (`POLYGON city pack`), and Humanoid-rigged low-poly male/female characters (`LOWPOLY PEOPLE`) are already imported, with a rough night-street blockout in `SampleScene.unity`.
- **Gameplay code must be built from scratch:** All 3 existing scripts are prototype-grade or broken (`CameraMove` cannot even attach); player controller, camera, interaction, stalker AI (`NavMesh`), dialogue, and game-state/ending systems are unbuilt.
- **UI, Phone Mechanic, Audio & TMP are completely unstarted:** Zero UI prefabs, fonts, TMP resources, or audio clips exist—phone UI, HUD/prompts, menus, and horror soundscape all need to be created/imported.
- **Key content gaps to plan around:** No interiors, no vehicles/police car, and only `Stand`/`Walk` animations exist—either source/build these assets or scope interactions around exterior doors/cutscenes and Mixamo/Unity Humanoid animations.
