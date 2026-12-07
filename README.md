# Real Night Terrors — Project Guide & Presentation Handbook

> **Engine:** Unity 6 (`6000.3.14f1`, Universal Render Pipeline)  
> **Genre:** Women's Safety Educational 3D Narrative & Evasion Game  
> **Scenes:** `Assets/Scenes/MainMenu.unity` (Title & Safety Guide) and `Assets/Scenes/SampleScene.unity` (Playable Night Street)

---

## 1. Project Overview

**Real Night Terrors** is a 3D educational game built in Unity 6 that teaches practical personal-safety strategies for walking home alone at night. Playing as **Maya**, the player leaves a late-night party, notices footsteps matching her pace behind her, tests her instincts by crossing the street, seeks help at a well-lit local store instead of leading a follower to her house, uses the **four-finger Signal for Help**, shares her **live GPS location** with trusted friends on a 2D smartphone screen, and waits for police intervention before walking safely home.

### Core Objective
Reach the safe home zone without being caught by the stalker or letting the countdown timer hit `00:00`, while completing each real-world safety step in order.

### Player Controls

| Input | Action | Notes |
| :--- | :--- | :--- |
| **W A S D** or **Arrow Keys** | Walk along the street | Movement follows the direction the camera is facing |
| **Hold Left or Right Shift** | Walk briskly | Speeds up Maya (`4.6 m/s` vs `3.2 m/s`) and speeds up her footstep sound |
| **Mouse Movement** | Look around | Rotate the camera to check behind you or inspect street corners |
| **Space / Enter / Left Click** | Advance dialogue & narration | First press finishes typing the current line; second press goes to the next line |
| **Left Click (UI)** | Interact with menus & 2D phone | Click `Play`, `How to Play`, `Share Live Location`, or `Retry` |
| **Escape** | Unlock mouse cursor | Frees the mouse pointer anytime during gameplay; click the game view to re-lock |

### Quick Feature Summary

| Feature | How It Works in the Game | Educational Purpose |
| :--- | :--- | :--- |
| **Main Menu & Safety Guide** | Dedicated opening scene (`MainMenu.unity`) with Play, Controls, and Women's Night-Safety Tips | Prepares the player with real safety strategies before play begins |
| **Chapter-by-Chapter Story Flow** | 9 ordered stages from opening narration to safe arrival home | Keeps events realistic and prevents skipping crucial safety steps |
| **NavMesh Stalker AI** | Follows Maya along sidewalks and crosswalks at a slightly slower pace (`2.65 m/s`) | Creates fair, readable tension where staying alert and brisk walking keeps distance |
| **Four-Finger Signal for Help** | Highlighted callout panel during the Store Woman conversation | Teaches the real-world silent hand signal (palm out, thumb tucked, four fingers closed) |
| **Interactive 2D Phone Screen** | Fullscreen smartphone overlay with pulsing GPS pin and friend contacts (Claire & Hannah) | Demonstrates sharing live location with trusted contacts in public |
| **Police Capture & Escort** | Smooth black screen fade, police dialogue, walkie-talkie audio, and suspect detention | Reinforces contacting emergency services from a lit public place |
| **Top-Left Live Minimap** | Overhead camera showing Maya (cyan), Stalker (red), and active goal (gold) | Gives clear spatial awareness at night without cluttering the 3D street |
| **Sidewalk Path Guide & Beacon** | Moving yellow dashed floor line + floating glowing gold diamond at the current goal | Guides players cleanly along sidewalks and crosswalks |
| **Dynamic Tension Audio** | Night ambience, spatial 3D stalker footsteps behind you, and rising heartbeat audio | Uses sound cues to communicate danger naturally |

---

## 2. How the Game Works (Visual Flow)

### Full Player Loop (Start to Win / Lose)

```mermaid
flowchart TD
    MM["Main Menu (MainMenu.unity): Play or How to Play"] --> EXP["Exposition: Opening Night Narration (Movement Locked)"]
    EXP --> WS["Stage 1 - WalkingSuspicion: Timer Starts (03:00) & Stalker Follows"]
    WS --> T1["Invisible Tripwire 1 (Suspicion): Maya Notices Matching Footsteps"]
    T1 --> T2["Invisible Tripwire 2 (StreetCross): Cross Street & Confirm Stalker Crosses Too"]
    T2 --> SC["Stage 2 - StreetCrossed: Head to Lit Local Store Ahead"]
    SC --> T3["Invisible Tripwire 3 (LocalStore): Camera Cuts to Store Woman"]
    T3 --> SIG["Store Cutscene + Four-Finger Signal for Help Callout"]
    SIG --> PH["2D Smartphone Overlay: Tap Share Live Location with Friends"]
    PH --> POL["Police Cutscene: Woman Calls Police -> Fade -> Officer Detains Stalker"]
    POL --> ESC["Escort Narration Screen -> Stalker Removed & Timer Stopped"]
    ESC --> HOME["Stage 3 - SafeWalkHome: Walk Safely to Home Porch"]
    HOME --> T4["Invisible Tripwire 4 (HomeSafeZone): Reached Home Safely"]
    T4 --> WIN["Win Screen: Safety Takeaways Recap (Play Again / Main Menu)"]

    WS -->|"Stalker Reaches Catch Distance (1.25 m)"| LOSE["Lose Screen: Caught or Time Expired"]
    WS -->|"Timer Reaches 00:00"| LOSE
    SC -->|"Stalker Reaches Catch Distance (1.25 m)"| LOSE
    SC -->|"Timer Reaches 00:00"| LOSE

    LOSE --> RETRY["Retry: Reloads SampleScene"]
    LOSE --> BACKMM["Main Menu: Loads MainMenu.unity"]
    WIN --> RETRY
    WIN --> BACKMM
```

### Real-Time Gameplay Systems Interaction

During active walking phases (`WalkingSuspicion`, `StreetCrossed`, and `SafeWalkHome`), five background systems talk to each other every frame through `GameManager`:

```mermaid
flowchart LR
    GM["GameManager (Central Story Checklist)"] -->|"Tells who is active target"| ST["StalkerAI (Follows Walkable Floor Map)"]
    GM -->|"Starts, Pauses, Stops"| TM["GameTimer (03:00 Countdown)"]
    GM -->|"Provides Active Goal Position"| MM["MinimapController & MinimapCamera (Top-Left Live Map)"]
    GM -->|"Provides Active Story Stage"| PG["ObjectivePathGuide & ObjectiveBeacon (Yellow Dashed Line + Diamond)"]
    GM -->|"Shares Current State"| AU["AudioManager & FootstepAudio (Heartbeat, Ambience, 3D Steps)"]

    ST -->|"Distance to Player & Stalking State"| AU
    TM -->|"Last 30 Seconds Warning"| AU
    TM -->|"Last 30 Seconds Color Pulse"| TH["TimerHUD (Top-Right MM:SS Display)"]
    ST -->|"Player Caught Event"| GM
    TM -->|"Time Expired Event"| GM
    TR["StoryTriggers (4 Invisible Tripwires)"] -->|"Player Entered Zone"| GM
```

**What pauses automatically during cutscenes and phone use?**
Whenever Maya enters a dialogue conversation, sees the 4-finger Signal for Help card, or opens the 2D phone screen:
1. `GameTimer` pauses so reading text never costs the player time.
2. `StalkerAI` holds position so the stalker never sneaks up during a cutscene.
3. The top-left minimap, yellow dashed path line, and floating objective diamond hide automatically so the screen stays clean.
4. Night ambience softens (`0.42` down to `0.26`) so the player can focus on the story.

---

## 3. Project & Code Structure

### Assets Folder Tree

```text
Assets/
|-- Animations/
|   `-- CharacterLocomotion.controller       # Shared Stand / Walk animation state setup
|-- Audio/
|   |-- bgm_heartbeat.mp3                    # Dynamic proximity & urgency heartbeat loop
|   |-- bgm_night_ambience.mp3               # Looping night background ambience
|   |-- click_sfx.mp3                        # Button click & dialogue advance sound
|   |-- dial_sfx.mp3                         # Phone dialing sound when calling police
|   |-- phone_notif_sfx.mp3                  # Smartphone notification chime
|   |-- radio_static_sfx.mp3                 # Soft police radio static bed
|   |-- step_sefx.mp3                        # Footstep sound used for Maya (2D) & Stalker (3D)
|   `-- walkie_talkie.mp3                    # Police walkie-talkie chirp
|-- Materials/
|   |-- Characters/                          # Custom dark/navy/yellow clothing materials for NPCs
|   |-- Guidance/                            # Yellow dashed path texture/material & beacon ring/diamond
|   |-- Minimap/                             # 512x512 RenderTexture + Cyan/Red/Gold minimap dot materials
|   |-- Crosswalk_White.mat                  # Painted crosswalk stripes material
|   `-- TriggerBeacon.mat                    # Story trigger beacon material
|-- Scenes/
|   |-- MainMenu.unity                       # Title screen, How to Play, and Night-Safety Tips
|   |-- SampleScene.unity                    # Main 3D city street level
|   `-- SampleScene/
|       `-- NavMesh-Level_NavMesh.asset      # Baked walkable floor map for the Stalker AI
|-- Scripts/
|   |-- AI/                                  # Stalker movement and catch logic (1 script)
|   |-- Core/                                # Story checklist, timer, and audio managers (5 scripts)
|   |-- Editor/                              # One-click Unity Editor setup tools (10 scripts)
|   |-- Player/                              # Maya movement & third-person camera (2 scripts)
|   |-- Story/                               # Dialogue text data & invisible tripwire triggers (2 scripts)
|   `-- UI/                                  # Menus, HUD, dialogue, phone, minimap, path line (13 scripts)
|-- Settings/                                # URP graphics quality & volume profile assets
|-- AllSkyFree/                              # Night skybox pack ("Night MoonBurst")
|-- LOWPOLY PEOPLE/                          # 3D human character models & Stand/Walk animations
|-- POLYGON city pack/                       # 3D city buildings, roads, sidewalks, props, lamps
|-- SimpleNaturePack/                        # Trees and natural scenery
|-- TextMesh Pro/                            # Unity text rendering package resources
`-- TutorialInfo/                            # Default Unity template folder
```

### SampleScene Hierarchy Containers (`RNT_*`)

Everything custom in `SampleScene.unity` is grouped neatly into `RNT_` folders in the Hierarchy so nothing gets mixed up with the city buildings:

| Hierarchy Container | What Lives Inside It |
| :--- | :--- |
| `RNT_Systems` | `GameManager` (story checklist + `GameTimer`) and `AudioManager` (when configured via Step 8) |
| `RNT_Characters` | `MAIN CHARACTER` (Maya), `Stalker_NPC`, `StoreWoman_NPC`, and `Police_NPC` |
| `RNT_CameraAnchors` | `CamAnchor_StoreDialogue` and `CamAnchor_PoliceDialogue` (fixed cutscene camera spots) |
| `RNT_StoryTriggers` | `Trigger_Suspicion`, `Trigger_StreetCross`, `Trigger_LocalStore`, `Trigger_HomeSafeZone` |
| `RNT_Navigation` | `Level_NavMesh` (holds the baked walkable floor map for the Stalker) |
| `RNT_Minimap` | `MinimapCamera` (overhead camera) and `MinimapMarker_Objective` (gold diamond dot) |
| `RNT_Guidance` | `PathWaypoints` (4 stage folders of sidewalk points), `DashedPathLine`, and `InWorldObjectiveBeacon` |
| `RNT_UI` | `HUD_Canvas`, `Dialogue_Canvas`, `Phone_Canvas`, `ScreenFader_Canvas`, `EndScreen_Canvas` |
| `RNT_Lighting` | Street lamps (`LampLight`) and `Home_PorchLight` |
| `RNT_Props` | Crosswalk stripes (`Crosswalk`), `Landmark_PartyHouse`, and `Landmark_Home` |

### Complete Plain-English Script Reference (All 33 Custom Scripts)

#### Core Scripts (`Assets/Scripts/Core/`)

| Script Name | Where It Lives | What It Does in Plain English |
| :--- | :--- | :--- |
| `GameState.cs` | `Assets/Scripts/Core/GameState.cs` | Defines the 9 named story chapters (`Exposition`, `WalkingSuspicion`, `StreetCrossed`, `StoreCutscene`, `PhoneOverlay`, `PoliceCutscene`, `SafeWalkHome`, `Won`, `Lost`). |
| `GameManager.cs` | `Assets/Scripts/Core/GameManager.cs` | The "director" and step-by-step story checklist. Connects player, stalker, timer, camera, dialogue, phone, and end screens so every event happens in order. |
| `GameTimer.cs` | `Assets/Scripts/Core/GameTimer.cs` | Counts down from `180` seconds (`03:00`). Pauses automatically during cutscenes and phone overlays, stops permanently once police arrive, and triggers Lose if it hits `00:00`. |
| `AudioManager.cs` | `Assets/Scripts/Core/AudioManager.cs` | Manages looping night ambience (softens it during dialogue), dynamic heartbeat volume/speed based on danger, police radio static, and button/phone/walkie-talkie sound effects. |
| `FootstepAudio.cs` | `Assets/Scripts/Core/FootstepAudio.cs` | Smoothly fades footsteps in and out while walking. Plays Maya's steps in normal stereo (faster pitch when holding Shift) and the Stalker's steps in 3D space behind you. |

#### Player & Camera Scripts (`Assets/Scripts/Player/`)

| Script Name | Where It Lives | What It Does in Plain English |
| :--- | :--- | :--- |
| `PlayerController.cs` | `Assets/Scripts/Player/PlayerController.cs` | Moves Maya smoothly with `WASD`/Arrows relative to where the camera points, handles brisk walking (`Shift`), plays Stand/Walk animations, and locks movement during cutscenes. |
| `FollowCamera.cs` | `Assets/Scripts/Player/FollowCamera.cs` | Smooth third-person camera behind Maya controlled by the mouse. Uses an invisible safety check so walls don't block your view, and cuts cleanly to fixed angles during NPC talks. |

#### AI Script (`Assets/Scripts/AI/`)

| Script Name | Where It Lives | What It Does in Plain English |
| :--- | :--- | :--- |
| `StalkerAI.cs` | `Assets/Scripts/AI/StalkerAI.cs` | Moves the Stalker toward Maya along the walkable floor map (`2.65 m/s`), turns him smoothly, plays his Stand/Walk animation, checks if he crossed the street, and catches Maya if within `1.25 m`. |

#### Story Scripts (`Assets/Scripts/Story/`)

| Script Name | Where It Lives | What It Does in Plain English |
| :--- | :--- | :--- |
| `StoryScriptData.cs` | `Assets/Scripts/Story/StoryScriptData.cs` | Holds all written story dialogue lines and narration text in one central file, including the flag that turns on the 4-finger Signal for Help card. |
| `StoryTrigger.cs` | `Assets/Scripts/Story/StoryTrigger.cs` | Placed on invisible tripwire boxes along the street. When Maya walks into the active box, it asks `GameManager` if it is the right chapter and starts the next story beat. |

#### UI, Minimap & Guidance Scripts (`Assets/Scripts/UI/`)

| Script Name | Where It Lives | What It Does in Plain English |
| :--- | :--- | :--- |
| `MainMenuController.cs` | `Assets/Scripts/UI/MainMenuController.cs` | Powers the Main Menu buttons (`Play`, `How to Play & Safety Tips`, `Back to Menu`, `Quit`) and switches between the main card and the controls/tips panel. |
| `MenuBackgroundImage.cs` | `Assets/Scripts/UI/MenuBackgroundImage.cs` | Keeps the Main Menu background slot completely invisible while empty (showing the 3D night sky) and automatically shows your custom picture as soon as one is dropped in. |
| `DialogueLine.cs` | `Assets/Scripts/UI/DialogueLine.cs` | A simple data container representing one line of dialogue: who is speaking, what they say, and whether the 4-finger Signal for Help card should appear. |
| `DialogueSystem.cs` | `Assets/Scripts/UI/DialogueSystem.cs` | Shows the bottom dialogue box, reveals text letter-by-letter like a typewriter, listens for `Space`/`Enter`/`Click`, and toggles the 4-finger Signal for Help callout panel. |
| `PhoneUIController.cs` | `Assets/Scripts/UI/PhoneUIController.cs` | Runs the interactive 2D smartphone screen during the store scene: animates the pulsing GPS pin, switches status from `READY TO SHARE` to `LIVE LOCATION SHARED`, and plays chimes. |
| `ScreenFader.cs` | `Assets/Scripts/UI/ScreenFader.cs` | Smoothly fades the screen to black and back for the police arrival, and displays the centered police escort narration text before the safe walk home. |
| `EndScreenController.cs` | `Assets/Scripts/UI/EndScreenController.cs` | Listens for Win or Lose events from `GameManager` and displays either the Win Screen (with safety takeaways) or the Lose Screen (with the exact reason and `Retry`). |
| `TimerHUD.cs` | `Assets/Scripts/UI/TimerHUD.cs` | Displays the countdown as `MM:SS` in the top-right box and pulses the text red/orange during the final `30` seconds. |
| `ObjectiveHUD.cs` | `Assets/Scripts/UI/ObjectiveHUD.cs` | Displays the current goal badge beside the minimap (for example, `"Cross the street to check if he is following"`) and fades smoothly when goals change. |
| `MinimapController.cs` | `Assets/Scripts/UI/MinimapController.cs` | Shows the top-left minimap only during active walking gameplay, hides it during cutscenes/phone screens, and moves/pulses the gold objective diamond over the current target. |
| `MinimapFollow.cs` | `Assets/Scripts/UI/MinimapFollow.cs` | Keeps the overhead minimap camera smoothly centered `60` meters above Maya, always pointing straight down with North at the top. |
| `ObjectiveBeacon.cs` | `Assets/Scripts/UI/ObjectiveBeacon.cs` | Places a pulsing yellow ground ring and a bobbing, spinning diamond above the current goal in the 3D street so players can spot where to walk next. |
| `ObjectivePathGuide.cs` | `Assets/Scripts/UI/ObjectivePathGuide.cs` | Draws the animated yellow dashed ribbon along sidewalk waypoints from Maya to the active goal, checking ground height with invisible downward beams so it hugs raised curbs. |

#### Editor Helper Scripts (`Assets/Scripts/Editor/`)

These scripts only run inside the Unity Editor (they are not part of the exported game) and live under the top menu `Tools -> Real Night Terrors`:

| Script Name | Menu Item | What It Does in Plain English |
| :--- | :--- | :--- |
| `TagSetupTool.cs` | `0 - Ensure Gameplay Tags` | Registers required labels (`Stalker`, `NPC`, `SafeZone`, `StoryTrigger`) and the `MinimapIcon` camera channel in Project Settings. |
| `LevelSetupTool.cs` | `1 - Setup Street Level & Characters` | Builds the street route, sets up Maya and NPCs with custom clothing materials, places lamps and cutscene camera anchors, and bakes the walkable floor map. |
| `GameplaySetupTool.cs` | `2 - Wire Stalker, Timer & GameManager` | Attaches and links `StalkerAI`, `GameManager`, `GameTimer`, `TimerHUD`, and the input `EventSystem`. |
| `UISetupTool.cs` | `3 - Build Story Triggers, Dialogue & Phone UI` / `5 - Add Objective Tracker HUD` | Creates the 4 invisible story tripwire zones, Dialogue UI (with 4-finger callout), 2D Phone UI, and Objective HUD badge. |
| `MenuSetupTool.cs` | `4 - Build Menus, Fader & End Screens` / `9 - Add MainMenu Background Slot` | Generates `MainMenu.unity`, `ScreenFader_Canvas`, `EndScreen_Canvas`, and adds the optional `MainMenu_BackgroundImage` slot. |
| `BuildSettingsSetupTool.cs` | `4b - Sync Build Settings (MainMenu + SampleScene)` | Keeps `MainMenu.unity` at index `0` and `SampleScene.unity` at index `1` in Unity Build Settings so scene loading works. |
| `MinimapSetupTool.cs` | `6 - Setup Top-Left Minimap` | Builds the overhead `MinimapCamera`, `512x512` live video texture, top-left HUD frame, and cyan/red/gold icon markers. |
| `GuidanceSetupTool.cs` | `7 - Setup Sidewalk Path & Objective Beacon` | Builds `RNT_Guidance`, sidewalk waypoint folders, the yellow dashed floor ribbon, and the floating goal diamond. |
| `AudioSetupTool.cs` | `8 - Setup Audio System` | Wires all 8 `.mp3` clips in `Assets/Audio/` into `AudioManager` and `FootstepAudio` across both scenes. |
| `PlayFromMainMenuTool.cs` | `Play From MainMenu` | Toggleable Editor helper so pressing Play in Unity starts cleanly from `MainMenu.unity` even while editing `SampleScene.unity`. |

---

## 4. Professor Q&A Cheat Sheet

Use these short, plain-English answers if your professor asks how a technical system works behind the scenes:

### Q1: How does the Stalker know where to chase the player without walking through buildings?
**Answer:**
We painted an invisible "walkable floor map" (Unity's **NavMesh**, stored on `RNT_Navigation/Level_NavMesh`) across the sidewalks, intersections, and crosswalk. The Stalker (`StalkerAI.cs`) reads that map and recalculates a path toward Maya every `0.2` seconds. Because buildings and walls are excluded from the walkable floor map, he naturally walks down the sidewalk and across the crosswalk behind her instead of clipping through solid walls. His speed is `2.65 m/s` (slower than Maya's `3.2 m/s` normal walk and `4.6 m/s` brisk walk), so keeping moving makes evasion fair.

### Q2: How does the top-left minimap work, and why aren't the colored icons visible in the normal 3D game view?
**Answer:**
A second overhead camera (`RNT_Minimap/MinimapCamera`) floats `60` meters above Maya looking straight down. Instead of drawing to the whole screen, it streams its live top-down feed into a `512x512` live image texture (`MinimapRenderTexture`), which is displayed inside the top-left UI box (`MinimapPanel`).
To keep the 3D street looking realistic, the colored markers (Maya's cyan arrow-disc, the Stalker's red disc, and the gold objective diamond) are placed on a separate visibility channel called `MinimapIcon`. The overhead minimap camera is told to show `MinimapIcon`, while the Main Camera is told to hide `MinimapIcon`—like invisible ink that only shows up on the radar.

### Q3: How do the story cutscenes, 4-finger Signal for Help callout, and 2D Phone screen trigger in order?
**Answer:**
`GameManager` acts as a step-by-step story checklist (`GameState`). Each invisible tripwire box along the street (`StoryTrigger`) asks `GameManager.CanTriggerBeat(...)` before firing, so even if a player wanders backward or enters an area early, nothing triggers out of order.
When Maya reaches the Local Store tripwire:
1. `GameManager` pauses the timer, freezes the Stalker, and cuts the camera to a fixed angle framing Maya and the Store Woman.
2. `DialogueSystem` reads `StoryScriptData.StoreWomanHelpLines`; on the specific line flagged `showFourFingerCallout = true`, it pops up the **Four-Finger Signal for Help** callout panel.
3. Once that dialogue finishes, `GameManager` automatically opens `PhoneUIController` (the 2D smartphone screen).
4. After the player taps **Share Live Location** and **Continue**, `GameManager` triggers the police call dialogue, fades to black with `ScreenFader`, spawns the police officer, detains the stalker, and unlocks the final safe walk home.

### Q4: How does the yellow dashed line stay on the sidewalks and crosswalk instead of cutting across the road?
**Answer:**
Instead of drawing a straight "as the crow flies" line from Maya to the goal, `ObjectivePathGuide.cs` follows a hand-ordered chain of sidewalk and crosswalk points (`RNT_Guidance/PathWaypoints`) for each story stage. Every frame, it finds where Maya is along that chain, trims off points she has already passed, and subdivides the remaining path into small segments (`2.5 m` max). At each point, it shoots a tiny invisible downward laser check (`SampleWalkableGroundY`) to measure the exact height of the sidewalk, curb, or crosswalk and lifts the line `0.09 m` above it—so the ribbon climbs curbs cleanly without flickering or sinking into the pavement.

### Q5: How does the audio system build tension dynamically?
**Answer:**
`AudioManager.cs` blends multiple audio layers smoothly based on what is happening in the story:
- **Night Ambience:** Plays continuously, but softens (`0.42` down to `0.26`) during dialogue or phone screens so reading feels calm and clear.
- **Dynamic Heartbeat:** During the stalking phases, it measures both how close the Stalker is (`26 m` far down to `4 m` near) and whether the timer is in its final `30` seconds. The higher danger value smoothly raises both the heartbeat volume (`0.08` to `0.85`) and its speed/pitch (`0.95` to `1.24`).
- **Spatial 3D Footsteps:** `FootstepAudio.cs` plays Maya's footsteps in regular stereo (speeding up pitch when holding Shift), while the Stalker's footsteps play in 3D space from his character position so you can literally hear footsteps approaching behind you.
- **Story Cues:** Phone chimes, dialing, walkie-talkie chirps, and soft police radio static play at the exact story moments.

### Q6: How are the Win and Lose conditions handled fairly?
**Answer:**
- **Lose Conditions:** Only two things end the run in a loss: either the Stalker gets within `1.25 m` of Maya (or touches her catch collider) while actively stalking, OR the `3:00` countdown timer reaches `00:00`. Because the timer pauses and the Stalker freezes during every dialogue and phone overlay, the player is never punished while reading.
- **Win Condition:** Once the police detain the stalker, `GameManager` removes the threat, stops and hides the timer, and lets Maya walk safely home without pressure. Touching `Trigger_HomeSafeZone` opens the Win Screen with a recap of women's night-safety takeaways and buttons to **Play Again** or return to the **Main Menu**.

### Q7: How is the project organized so scene updates don't break existing level work?
**Answer:**
All custom gameplay objects are grouped into `RNT_*` root folders separate from the 3D city props, and the `Assets/Scripts/Editor/` setup tools only update specific systems (for example, Minimap, Guidance, or Audio) without moving buildings, trees, or the baked `Level_NavMesh`.

---

## 5. IMPORTANT NOTES AND SAFE TWEAKING REMINDERS

Use this section when customizing visuals, audio, or difficulty right before your presentation. **Always press `Ctrl + S` in Unity after making any change.**

### A. How to Replace the Main Menu Background Image

The Main Menu is built to show the 3D night skybox by default, while keeping an invisible slot ready for a custom 2D background image (`MenuBackgroundImage.cs` automatically reveals it at full opacity as soon as a Sprite is assigned).

1. Drag your `.png` or `.jpg` image file into the Unity **Project** window (for example into `Assets/Materials/` or a new `Assets/Images/` folder).
2. Click the imported image in the **Project** window, look at the **Inspector** on the right, and change **Texture Type** from `Default` to **`Sprite (2D and UI)`**, then click **Apply** at the bottom.
3. Open `Assets/Scenes/MainMenu.unity` (double-click it in `Assets/Scenes/`).
4. In the **Hierarchy**, expand `MainMenu_Canvas` and look for **`MainMenu_BackgroundImage`**.
   - *If `MainMenu_BackgroundImage` is not there yet:* click the top Unity menu **`Tools -> Real Night Terrors -> 9 - Add MainMenu Background Slot`**. It will create the slot automatically.
5. Select `MainMenu_BackgroundImage` in the Hierarchy. In the **Inspector**, find the **Image** component and drag your Sprite into the **`Source Image`** box.
6. Press **`Ctrl + S`** to save `MainMenu.unity`.

### B. How to Swap or Add Audio Clips

All existing audio files live in `Assets/Audio/`. You can replace any clip without touching code:

1. Import your new `.mp3` or `.wav` file into `Assets/Audio/`.
2. Open `SampleScene.unity`. In the **Hierarchy**, expand `RNT_Systems` and click **`AudioManager`**.
   - *Note:* If `AudioManager` is not under `RNT_Systems` in `SampleScene.unity`, click **`Tools -> Real Night Terrors -> 8 - Setup Audio System`** first, then select `RNT_Systems/AudioManager`.
3. In the **Inspector**, look under **Audio Clips (Drag & Drop Replacement Sounds Here)** and drag your new sound into any slot:
   - `Night Ambience Clip` (background street loop)
   - `Heartbeat Clip` (danger pulse loop)
   - `Click Clip` (UI buttons & dialogue advance)
   - `Phone Notif Clip` (2D phone notification)
   - `Dial Clip` (calling the police)
   - `Walkie Talkie Clip` (police arrival chirp)
   - `Radio Static Clip` (soft police radio background)
4. **Optional End-Screen Sounds:** Just below those slots, under **Optional End-Screen Audio Clips (Leave Empty if Unused)**, you can drag a sound into **`Win Sfx Clip`** (plays when reaching home) and **`Lose Sfx Clip`** (plays on the Lose screen). Leave them empty if you prefer silence.
5. **Main Menu Audio:** If you also changed the menu music or click sound, open `Assets/Scenes/MainMenu.unity`, select **`AudioManager`**, and drop the updated `Night Ambience Clip` / `Click Clip` there too.
6. To change Maya's or the Stalker's footstep sound, select `RNT_Characters/MAIN CHARACTER` or `RNT_Characters/Stalker_NPC` in `SampleScene.unity` and replace `Footstep Clip` on the **Footstep Audio** component.
7. Press **`Ctrl + S`** to save the scene.

### C. How to Safely Adjust Basic Gameplay Numbers

| What You Want to Change | Where to Click in `SampleScene.unity` | Inspector Field | Safe Recommended Range |
| :--- | :--- | :--- | :--- |
| **Total Countdown Time** | `RNT_Systems -> GameManager` (on `Game Timer` component) | `Duration Seconds` (default `180` = 3 min) | `120` to `240` seconds |
| **Maya Normal Walk Speed** | `RNT_Characters -> MAIN CHARACTER` (`Player Controller`) | `Walk Speed` (default `3.2`) | `2.8` to `3.8` |
| **Maya Brisk Walk Speed (Shift)** | `RNT_Characters -> MAIN CHARACTER` (`Player Controller`) | `Brisk Walk Speed` (default `4.6`) | `4.0` to `5.5` |
| **Stalker Follow Speed** | `RNT_Characters -> Stalker_NPC` (`Stalker AI`) | `Stalk Speed` (default `2.65`) | Keep **lower** than `Walk Speed` (`2.2` to `2.9`) so the game stays fair |
| **Stalker Catch Range** | `RNT_Characters -> Stalker_NPC` (`Stalker AI`) | `Catch Distance` (default `1.25`) | `1.0` to `1.8` meters |

### D. How to Nudge Sidewalk Path Waypoints Safely

If the yellow dashed sidewalk line gets too close to a curb, lamppost, or building corner:
1. In `SampleScene.unity`, expand **`RNT_Guidance -> PathWaypoints`**.
2. Expand the stage you want to adjust (`Stage_1_Suspicion`, `Stage_2_StreetCross`, `Stage_3_LocalStore`, or `Stage_4_HomeSafeZone`).
3. Click an intermediate waypoint (such as `WP_2_EastSidewalk_Mid` or `WP_3_CrosswalkMid`) and gently move its **X** or **Z** position in the Scene view using the Move tool.
4. Keep the first and last goal waypoints (`*Goal`) lined up with their `StoryTrigger` positions, and do not delete waypoints without removing the empty slot on `ObjectivePathGuide`.
5. Press **`Ctrl + S`** to save.

### E. Setup on External Hard Drive & School Defense Prep

If you are moving this project onto an external hard drive to present on a school computer, follow these three steps at home before your defense:

1. **Extract and Open ONCE at Home While Online:**
   - After downloading the project ZIP, extract it into a short, simple folder path on your external hard drive (for example, `E:\RealNightTerrors\`).
   - Open the project once in **Unity Hub** at home while connected to Wi-Fi before bringing the drive to school.
   - Because the downloaded ZIP leaves out the large `Library/` cache folder to keep the download small, Unity needs **2 to 5 minutes** on the very first launch to rebuild `Library/` and verify packages. Once it finishes loading and you save (`Ctrl + S`) on the hard drive, opening it on a school PC will be fast and will work completely offline.
2. **Unity Version Requirement:**
   - This project was built on **Unity 6 (`6000.3.14f1`)**. Always make sure the computer running the project uses Unity 6 (`6000.3.14f1`) — opening it on a school PC with an older Unity version (such as Unity 2021 or 2022) can cause compatibility warnings, missing package errors, or broken UI layouts.
3. **Export a Standalone `.exe` Backup Before Defense:**
   - After finishing any visual, speed, or audio tweaks at home, create a standalone Windows build by clicking **`File -> Build Profiles -> Build`** (or `File -> Build Settings -> Build`) and saving it into a separate `DemoBuild/` folder on the same external hard drive (for example, `E:\DemoBuild\`).
   - That way, if the school PC's Unity Editor is slow, offline, or missing Unity 6 during your defense, you can still launch the full-screen game in two seconds directly by double-clicking the `.exe`.

---

### DO NOT TOUCH (To Avoid Breaking the Game)

| Item | Warning | Why Touching It Breaks Things |
| :--- | :--- | :--- |
| **`.cs` Script File Names & Class Names** | **DO NOT RENAME** any `.cs` file in `Assets/Scripts/` | Unity requires the `.cs` filename to match the `class` name inside it. Renaming a script causes instant compiler errors and disconnects scene components. |
| **Tags & `MinimapIcon` Layer** | **DO NOT EDIT OR DELETE** tags (`Stalker`, `NPC`, `SafeZone`, `StoryTrigger`) or layer `6` (`MinimapIcon`) in Project Settings | `StoryTrigger`, `StalkerAI`, `ObjectivePathGuide`, and the minimap camera visibility mask rely on these exact names and layer index. |
| **Core Hierarchy Containers** | **DO NOT DELETE** `RNT_Systems`, `GameManager`, `AudioManager`, or `RNT_Guidance` | Deleting these removes the central story checklist, countdown timer, audio playback, or sidewalk path guide, causing gameplay and UI to stop working. |
| **Baked Walkable Floor Map (`Level_NavMesh`)** | **DO NOT RANDOMLY RE-BAKE** `RNT_Navigation/Level_NavMesh` | Only re-bake if you move buildings or roads AND have verified that every sidewalk/crosswalk collider is intact. A broken bake can trap the Stalker in place. |
| **Build Settings Scene Order** | **DO NOT REMOVE OR REORDER** `MainMenu.unity` (`0`) and `SampleScene.unity` (`1`) in `File -> Build Profiles / Build Settings` | The `Play` button on the Main Menu and the `Main Menu` button on End Screens load these exact scenes by name and index. |
| **`GameManager` Flow Mode Checkbox** | **DO NOT CHECK** `Start Immediate Chase` on `GameManager` for presentation | Leaving `Start Immediate Chase` unchecked ensures the opening Exposition narration plays properly at the start of the game. |
