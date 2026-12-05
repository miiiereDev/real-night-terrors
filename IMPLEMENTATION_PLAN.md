# Implementation Plan — *Real Night Terrors* (Unity 6)

## 1. Goal Description

Build **Real Night Terrors**, a complete, playable, linear narrative/evasion Women's Safety educational game in **Unity 6 (`6000.3.14f1`, URP 17.3.0)** inside `d:\Dev\Commission\real-night-terrors`.

The game runs end-to-end across two scenes (`MainMenu.unity` → `SampleScene.unity`) covering all 9 required story beats and win/lose conditions:
1. **Main Menu** — Title screen with **Play** and **How to Play** (controls + real women's night-safety tips).
2. **Exposition** — MC leaves a house party alone at night (narration/dialogue).
3. **Walking & Suspicion** — MC walks down the night street and feels someone following her.
4. **Street-Crossing Confirmation** — MC crosses the street to verify if the man is following; the stalker crosses too, triggering inner dialogue confirming she is being stalked.
5. **Local Store & Woman NPC** — MC reaches the local store, sees a woman outside, acts like her friend, and uses the **four-finger hand signal** (dialogue + visual callout card, no character talking/gesture animations) to subtly ask for help.
6. **Phone Location Share** — Interactive **2D Phone UI** overlay where the MC shares her live location with her friends.
7. **Police Arrival & Capture** — Store Woman calls the police (dialogue) → fade transition → static camera cut to Police NPC → stalker is captured & escorted/transferred to the police station (exterior staging + narration).
8. **Safe Walk Home & Win Screen** — MC walks safely home → **Win Screen** (safety tips recap + Play Again / Main Menu).
9. **Lose Conditions** — Immediate loss if the **countdown timer** reaches `00:00` OR the **stalker catches/collides** with the player → **Lose Screen** (reason + Retry / Main Menu).

All implementation follows the **Supervised Task-Loop Brief**: every sub-task (`0.1`–`5.2`) gets its own atomic Conventional Commit, and execution stops at a **Hard Stop** after every milestone for review and Unity Editor verification.

---

## 2. Architecture & Game Flow

```mermaid
flowchart TD
    MM["MainMenu.unity<br/>(Title + How to Play)"] -->|Play| EXPO["State: Exposition<br/>(Party House, Timer Paused)"]
    EXPO -->|Dialogue Done| WALK["State: WalkingSuspicion<br/>(Timer Active, Stalker Chasing)"]
    WALK -->|SuspicionTrigger| CROSS_OBJ["Objective: Cross Street"]
    CROSS_OBJ -->|StreetCrossTrigger + Stalker Crosses| CONFIRM["Inner Dialogue: Confirmed Stalked"]
    CONFIRM -->|Dialogue Done| STORE_OBJ["Objective: Reach Local Store"]
    STORE_OBJ -->|LocalStoreTrigger| STORE_CUT["State: StoreCutscene<br/>(Static Cam, Timer Paused, Four-Finger Callout)"]
    STORE_CUT -->|Dialogue Done| PHONE["State: PhoneOverlay<br/>(2D Phone UI: Share Live Location)"]
    PHONE -->|Location Shared| CALL_POL["Store Woman Calls Police Dialogue"]
    CALL_POL -->|Fade Transition| POL_CUT["State: PoliceCutscene<br/>(Static Cam to Police NPC, Stalker Captured)"]
    POL_CUT -->|Fade + Escort Narration| HOME_WALK["State: SafeWalkHome<br/>(Timer Stopped, Stalker Deactivated)"]
    HOME_WALK -->|HomeSafeZoneTrigger| WIN["Win Screen<br/>(Safety Tips + Replay / Menu)"]

    WALK -.->|Timer == 0 or Caught| LOSE["Lose Screen<br/>(Reason + Retry / Menu)"]
    CROSS_OBJ -.->|Timer == 0 or Caught| LOSE
    STORE_OBJ -.->|Timer == 0 or Caught| LOSE
```

---

## 3. Existing Scene Leverage (`SampleScene.unity`)

Inspection of `SampleScene.unity` shows an existing L-shaped city blockout that maps directly onto the linear story route while keeping already-placed buildings intact:

| Story Landmark | Existing Scene Geometry | Planned Placement |
|---|---|---|
| **Party House (Start)** | South end of main N–S road (`Plane (4)`, East `Sidewalk_10 (1)`) | Relocate `MAIN CHARACTER` from isolated test `Plane` `(6.62, 0.11, 18.44)` to `(-34.5, 0.05, -38)` facing North (`+Z`). Stalker starts behind at `(-34.5, 0.05, -50)`. |
| **Walking & Crosswalk** | Main N–S road (`X = -40.4`, `Z = -51..45`) between East (`X ≈ -33.2`) & West (`X ≈ -47.5`) sidewalks | `SuspicionTrigger` at `Z ≈ -10` (East sidewalk); painted white crosswalk bars + `StreetCrossTrigger` at `Z ≈ 15` (West sidewalk, `X ≈ -46.5`). |
| **Local Store & Woman NPC** | `Shop_B_prefab` at `(-42.62, -0.03, 65.08)` + `Sidewalk_10 (3)` at `Z ≈ 57.35` | Store Woman NPC (recolored `MP_Female_A1F Woman`, yellow jacket / navy pants) at `(-43.5, 0.05, 57.5)` + `LocalStoreTrigger` + `CamAnchor_StoreDialogue`. |
| **Police Station & Police NPC** | `Police_station_prefab` at `(-80.09, 0, 52.21)` on West intersection (`Plane (7)`) | Police NPC (`MP_Male_A1F Man`, navy jacket / navy pants) staged outside at `(-73.5, 0.05, 52.5)` + `CamAnchor_PoliceDialogue`. |
| **Home (Finish)** | North road `Plane (8)` (`X = -71.84`, `Z = 53.7..118.7`) flanked by `Sidewalk_10 (4)/(5)` | Lit residential building at north end (`Z ≈ 108`) + `HomeSafeZoneTrigger` at `(-71.8, 0.05, 105)`. |

---

## 4. Key Technical Decisions

1. **Idempotent Unity Editor Setup Tools (`Assets/Scripts/Editor/`):**
   - To avoid corrupting Unity 6 `.unity` scene YAML, scene wiring, NPC staging, street lighting, static camera anchors, UI canvases, `NavMeshSurface`, and `MainMenu.unity` creation are automated via deterministic menu tools under **`Tools → Real Night Terrors → ...`** (`LevelSetupTool`, `UISetupTool`, `MenuSetupTool`).
   - Only minimal, low-risk ProjectSettings files (`TagManager.asset`, `EditorBuildSettings.asset`) are edited directly.
2. **TextMeshPro (`TMPro`) UI:**
   - `Assets/TextMesh Pro/` is not yet imported into the project. We recommend **TextMeshPro (`TMPro`)** for sharp Dialogue, HUD, and 2D Phone UI typography, which requires a single one-time click in Unity before Milestone 2/3 (`Window → TextMeshPro → Import TMP Essential Resources`).
3. **Shared Humanoid Locomotion & Static Cutscenes (Client Note):**
   - Create one shared Humanoid AnimatorController (`Assets/Animations/CharacterLocomotion.controller`) using `LOWPOLY PEOPLE/Animations/Stand.anim` and `Walk.anim` (`IsWalking` bool) for **MC** and **Stalker**.
   - **Store Woman NPC** and **Police NPC** remain in `Stand` idle—strictly zero talking or gesture animations. Dialogue beats cut statically to dedicated transforms (`CamAnchor_StoreDialogue`, `CamAnchor_PoliceDialogue`) via `FollowCamera.EnterStaticAngle(Transform)` and return smoothly via `ReturnToFollow()`.
4. **Temporary Missing-Script Note (`M0.2` → `M1.3`):**
   - Deleting `femaleMovementCodes.cs` and `femaleCollisions.cs` in **Milestone 0.2** will temporarily leave two harmless "Missing (Mono Script)" slots on `MAIN CHARACTER` in `SampleScene.unity`. **Milestone 1.3**'s `LevelSetupTool` automatically strips those missing slots, removes the duplicate child `Animator` component, and rebuilds `MAIN CHARACTER` cleanly with `CharacterController` and `PlayerController`.

---

## 5. Milestones & Atomic Sub-Tasks

### Milestone 0: Git Setup & Project Hygiene

- **0.1** Initialize Git (`git init`), add a standard Unity 6 `.gitignore` (ignoring `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, `UserSettings/`, `.vs/`, `.vscode/`, `*.csproj`, `*.sln`, `*.slnx`), and create the baseline commit.
  - **Commit:** `chore(git): init repo with unity gitignore and baseline project`
- **0.2** Delete `Assets/Scripts/cameraMovement.cs`, `Assets/Scripts/femaleCollisions.cs`, `Assets/Scripts/femaleMovementCodes.cs` (+ `.meta` files) and scaffold `Assets/Scripts/Core/`, `Player/`, `AI/`, `UI/`, `Story/`, and `Editor/`.
  - **Commit:** `chore(cleanup): remove broken prototype scripts and scaffold folders`
- **0.3** Add required gameplay tags (`Player`, `Stalker`, `NPC`, `SafeZone`, `StoryTrigger`) to `ProjectSettings/TagManager.asset`.
  - **Commit:** `chore(tags): add gameplay tags to TagManager`

> **HARD STOP — Report commits/files and wait for `"proceed"`.**

---

### Milestone 1: Player Controller, Camera & Street Layout

- **1.1** Create `Assets/Scripts/Player/PlayerController.cs`
  - `CharacterController`-based camera-relative WASD/Arrow movement with gravity & ground snap (eliminates old `Translate` vs `Rigidbody` jitter).
  - Smooth `Quaternion.Slerp` character rotation toward movement direction.
  - Optional `Left Shift` brisk-walk toggle (`3.2f` → `4.6f` speed, Animator speed `1.0f` → `1.35f`).
  - Drives Animator `IsWalking` bool (plus `femaleInteger` fallback) and exposes `SetMovementLocked(bool locked)` for dialogue/phone/end states.
  - **Commit:** `feat(player): implement PlayerController with animation and input lock`
- **1.2** Create `Assets/Scripts/Player/FollowCamera.cs`
  - Smooth third-person follow behind `target` with mouse-look yaw & clamped pitch (`[-15°, 45°]`) and SphereCast wall-clip prevention.
  - Cursor lock/visibility management (`SetCursorLocked(bool)`).
  - Static cutscene support: `EnterStaticAngle(Transform anchor)` for clean cuts during NPC dialogue and `ReturnToFollow()` to restore gameplay follow mode.
  - **Commit:** `feat(camera): implement FollowCamera with static cutscene angle support`
- **1.3** Create `Assets/Scripts/Editor/LevelSetupTool.cs` (`Tools/Real Night Terrors/1 - Setup Street Level & Characters`)
  - Builds `Assets/Animations/CharacterLocomotion.controller` (`Stand` / `Walk` driven by `IsWalking`).
  - Rebuilds `MAIN CHARACTER` cleanly at `(-34.5, 0.05, -38)`, strips missing scripts & duplicate child `Animator`, unparents `Main Camera` with `FollowCamera`, tags as `Player`.
  - Creates tinted URP variant materials under `Assets/Materials/Characters/` for Stalker (dark charcoal jacket/pants), Store Woman (yellow jacket/navy pants), and Police Officer (navy jacket/navy pants).
  - Stages Stalker (`(-34.5, 0.05, -50)`, tagged `Stalker`), Store Woman NPC (`(-43.5, 0.05, 57.5)`, tagged `NPC`), Police NPC (`(-73.5, 0.05, 52.5)`, tagged `NPC`, initially inactive), night street lamps (`street_lamp 1 prefab` + warm URP Point Lights), crosswalk stripes (`Z ≈ 15`), `CamAnchor_StoreDialogue`, `CamAnchor_PoliceDialogue`, and `Level_NavMesh` (`NavMeshSurface`), while disabling prototype `box1`/`info1`/`Plane`/`Plane (1)` clutter.
  - **Commit:** `feat(level): organize linear night-street route, lighting, and camera anchors`

> **HARD STOP — Report commits, NavMesh Bake instructions, & movement test checklist; wait for `"proceed"`.**

---

### Milestone 2: Stalker AI, Timer & Lose Conditions

- **2.1** Create `Assets/Scripts/AI/StalkerAI.cs`
  - Uses `NavMeshAgent` + `Animator` with states: `Dormant`, `Stalking` (speed `2.65f`, tense pursuit that follows MC across the street), `Holding` (paused during cutscenes/phone), and `Captured` (permanently disabled after police arrest).
  - Exposes `HasCrossedToWestSide(float roadCenterX)` for Beat 3 confirmation.
  - Fires `OnPlayerCaught` when within catch distance (`1.25f`) or colliding with `Player` trigger while `Stalking`.
  - **Commit:** `feat(ai): implement NavMeshAgent StalkerAI`
- **2.2** Create `Assets/Scripts/Core/GameTimer.cs` & `Assets/Scripts/UI/TimerHUD.cs`
  - Configurable countdown timer (default `180s`) with `StartTimer()`, `PauseTimer()`, `ResumeTimer()`, `StopTimer()`, `OnTimeUpdated`, and `OnTimeExpired`.
  - Top-right `MM:SS` HUD display with `< 30s` red urgency pulse; hides once threat is neutralized.
  - **Commit:** `feat(gameplay): add countdown GameTimer and HUD`
- **2.3** Create `Assets/Scripts/Core/GameState.cs`, `Assets/Scripts/Core/GameManager.cs`, & Editor setup menu (`2 - Wire Stalker, Timer & GameManager`)
  - Central state machine connecting `PlayerController`, `FollowCamera`, `StalkerAI`, and `GameTimer`.
  - Handles both Lose Conditions (Stalker catch + Timer `00:00`): locks movement, freezes AI & timer, unlocks cursor, and displays lose state.
  - **Commit:** `feat(core): add GameManager with lose condition handling`

> **HARD STOP — Report commits, Editor wiring step, & Catch/Timeout test checklist; wait for `"proceed"`.**

---

### Milestone 3: Story Progression, Dialogue & Phone Mechanic

- **3.1** Create `Assets/Scripts/UI/DialogueLine.cs` & `Assets/Scripts/UI/DialogueSystem.cs`
  - Bottom dialogue UI with speaker plate, typewriter text, click/Space to advance, optional `Transform staticCameraAnchor`, completion callback, and automatic player/cursor lock handling.
  - Built-in **Four-Finger Hand Signal Callout Panel** toggled on lines with `showFourFingerCallout = true`, presenting the 3-step *Signal for Help* visual diagram & caption.
  - **Commit:** `feat(ui): implement DialogueSystem and dialogue box UI`
- **3.2** Create `Assets/Scripts/Story/StoryTrigger.cs`, `Assets/Scripts/Story/StoryScriptData.cs`, & update `GameManager.cs`
  - Linear story triggers (`Suspicion`, `StreetCross`, `LocalStore`, `HomeSafeZone`) with subtle night-visible ground markers and one-shot guards.
  - Wires Beats 1–4: Exposition at Party House → Suspicion trigger → Street-Cross trigger (confirms stalker crossed street → inner monologue) → Local Store trigger (pauses timer, holds stalker, static camera cut to Store Woman NPC + dialogue + Four-Finger Signal callout).
  - **Commit:** `feat(story): wire exposition, street-crossing, and store NPC beats`
- **3.3** Create `Assets/Scripts/UI/PhoneUIController.cs` & `Assets/Scripts/Editor/UISetupTool.cs` (`3 - Build Story Triggers, Dialogue & Phone UI`)
  - Interactive 2D smartphone overlay with status bar, stylized map pin (`Near Local Store`), friend recipients (`Maya`, `Claire`), **"Share Live Location with Friends"** button, verified green confirmation state, and Continue button.
  - `UISetupTool` builds EventSystem (`InputSystemUIInputModule`), HUD Canvas, Dialogue Canvas + Four-Finger card, Phone UI overlay, and all 4 `StoryTrigger` volumes in `SampleScene.unity`.
  - **Commit:** `feat(ui): implement interactive 2D Phone location-sharing UI`

> **HARD STOP — Report commits, Editor setup click, & Story/Phone playtest checklist; wait for `"proceed"`.**

---

### Milestone 4: Police Capture, Walk Home & Menus

- **4.1** Create `Assets/Scripts/UI/ScreenFader.cs` & update `GameManager.cs`
  - Store Woman calls police dialogue → `ScreenFader.FadeOut` → activates Police NPC & positions Stalker in `Captured` state outside `Police_station_prefab` → static camera cut to `CamAnchor_PoliceDialogue` + Police dialogue → `FadeOut` + centered station-escort narration → hides Stalker, repositions MC facing Home, `ReturnToFollow()`, stops/hides timer, and activates `HomeSafeZone` trigger → Win!
  - **Commit:** `feat(story): implement police arrival, capture, and safe walk home`
- **4.2** Create `Assets/Scripts/UI/MainMenuController.cs`, `Assets/Scripts/UI/EndScreenController.cs`, & `Assets/Scripts/Editor/MenuSetupTool.cs` (`4 - Build Menus & End Screens`)
  - Generates `Assets/Scenes/MainMenu.unity` (night skybox, Title card, **Play**, **How to Play** panel with controls + real women's night-safety tips, **Quit**).
  - Builds **Win Screen** (safety tips recap + Play Again / Main Menu) and **Lose Screen** (reason + Retry / Main Menu) in `SampleScene.unity` wired to `GameManager`.
  - **Commit:** `feat(ui): build Main Menu, How to Play, Win, and Lose screens`
- **4.3** Update `ProjectSettings/EditorBuildSettings.asset` (`0: MainMenu.unity`, `1: SampleScene.unity`) & verify clean `Time.timeScale = 1f`, cursor reset, and state resets on Retry / Menu return.
  - **Commit:** `chore(build): configure Build Settings and scene restart flow`

> **HARD STOP — Report commits & full end-to-end Win/Lose/Menu verification steps; wait for `"proceed"`.**

---

### Milestone 5: Final Polish & Verification

- **5.1** Create `Assets/Scripts/UI/ObjectiveHUD.cs` & integrate into `GameManager.cs` / `UISetupTool.cs`
  - Top-left HUD objective tracker updating dynamically across all 7 phases (*Leave party*, *Cross the street*, *Head to the local store*, *Ask the woman for help*, *Share live location*, *Speak with the police officer*, *Walk safely home*).
  - **Commit:** `feat(ui): add dynamic HUD objective tracker`
- **5.2** Final warning/null-reference audit across all scripts in `Assets/Scripts/` and create `PLAYTEST_CHECKLIST.md`.
  - **Commit:** `chore(polish): resolve warnings and add playtest checklist`

> **HARD STOP — Final delivery report.**

---

## 6. Verification Plan

### Automated Checks (Every Milestone)
- `git status` and `git log --oneline -n 5` to confirm atomic Conventional Commits and clean workspace (zero `Library/`/`Temp/` tracking).
- Read-only `unity-project-probe` audit when needed to verify file structure and scene/project integrity.

### Manual Verification (Per Milestone Hard Stop in Unity Editor)
- **M0:** Open Unity → verify zero compile errors; confirm 5 new Tags appear under *Edit → Project Settings → Tags and Layers*.
- **M1:** Run `Tools → Real Night Terrors → 1 - Setup Street Level & Characters` → select `Level_NavMesh` → click **Bake** → press Play → verify WASD movement, Shift brisk walk, mouse look, `Walk`/`Stand` transitions, and lit night street.
- **M2:** Run `Tools → Real Night Terrors → 2 - Wire Stalker, Timer & GameManager` → press Play → verify Stalker pursues via NavMesh, standing still triggers Catch Lose, and timer expiration triggers Timeout Lose.
- **M3:** Import TMP Essential Resources (`Window → TextMeshPro → Import TMP Essential Resources`) → run `Tools → Real Night Terrors → 3 - Build Story Triggers, Dialogue & Phone UI` → press Play → verify Exposition, Suspicion, Street Cross, Store Woman static camera cut + Four-Finger Signal card, and 2D Phone location sharing.
- **M4:** Run `Tools → Real Night Terrors → 4 - Build Menus & End Screens` → open `MainMenu.unity` → press Play → verify How to Play, full playthrough through Police Capture & Safe Walk Home, Win Screen, Lose Retry, and Main Menu return.
- **M5:** Execute `PLAYTEST_CHECKLIST.md` end-to-end with zero Console errors or warnings.

---

## 7. Open Confirmations Before Milestone 0

1. **UI Text (`TextMeshPro` vs Built-in `Text`):** Confirm **TextMeshPro (`TMPro`)** (sharper text; requires 1-click *Window → TextMeshPro → Import TMP Essential Resources* before Milestone 2/3)?
2. **Countdown Timer:** Confirm **180 seconds (3:00)**, paused during dialogue cutscenes & the 2D Phone UI, and stopped once Police capture the stalker so the final walk home cannot time out?
3. **Two-Scene Setup:** Confirm **`MainMenu.unity` (Index 0) + `SampleScene.unity` (Index 1)** for clean Play / Retry / Main Menu transitions?
