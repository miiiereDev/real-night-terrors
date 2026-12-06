# Playtest Checklist — *Real Night Terrors*

## 1. Setup & Build Integrity
- [ ] **TMP Essential Resources** imported (`Assets/TextMesh Pro/` present).
- [ ] All Editor setup tools run cleanly in `Assets/Scenes/SampleScene.unity`:
  1. `Tools → Real Night Terrors → 1 - Setup Street Level & Characters` (+ NavMesh baked on `RNT_Navigation/Level_NavMesh`)
  2. `Tools → Real Night Terrors → 2 - Wire Stalker, Timer & GameManager`
  3. `Tools → Real Night Terrors → 3 - Build Story Triggers, Dialogue & Phone UI`
  4. `Tools → Real Night Terrors → 4 - Build Menus, Fader & End Screens`
  5. `Tools → Real Night Terrors → 5 - Add Objective Tracker HUD`
- [ ] `SampleScene.unity` saved (`Ctrl+S`).
- [ ] *File → Build Profiles (Scene List)* lists:
  - Index `0`: `Assets/Scenes/MainMenu.unity`
  - Index `1`: `Assets/Scenes/SampleScene.unity`
- [ ] Console shows **0 compile errors** and **0 runtime null-reference warnings**.

---

## 2. Main Menu & How to Play (`MainMenu.unity`)
- [ ] Title (`REAL NIGHT TERRORS`) and night skybox render cleanly.
- [ ] **How to Play & Safety Tips** opens the guide showing controls (`WASD/Arrows`, `Shift`, `Mouse`, `Space/Click`, `Esc`) and women's night-safety tips.
- [ ] **Back to Menu** returns to the Main Menu.
- [ ] **Play** loads `SampleScene.unity` cleanly.

---

## 3. Full Linear Story Walkthrough (`SampleScene.unity`)
- [ ] **Exposition:** Movement is locked, timer is hidden, objective tracker is hidden; Exposition dialogue advances on `Space` / Click.
- [ ] **Walking & Suspicion:** Timer starts at `03:00`, objective reads *"Walk home along the street"*, `Stalker_NPC` follows behind; entering `Trigger_Suspicion` pauses timer/stalker and plays suspicion dialogue, updating objective to *"Cross the street to check if he is following"*.
- [ ] **Street-Crossing Confirmation:** Crossing the crosswalk to `Trigger_StreetCross` waits briefly as `Stalker_NPC` crosses behind you, plays inner confirmation dialogue, and updates objective to *"Head to the lit local store ahead and find help"*.
- [ ] **Local Store & Four-Finger Signal:** Entering `Trigger_LocalStore` cuts statically to `CamAnchor_StoreDialogue` (zero character talking/gesture animations on `StoreWoman_NPC`) and displays the **SIGNAL FOR HELP — FOUR-FINGER HAND SIGNAL** visual card.
- [ ] **2D Phone Location Share:** Objective updates to *"Share your live location with your friends"*; clicking **"Share Live Location with Friends"** turns status green (`LIVE LOCATION SHARED`); clicking **"Continue"** plays Store Woman calling the police dialogue.
- [ ] **Police Arrival & Capture:** Screen fades to black → fades in on static `CamAnchor_PoliceDialogue` with `Police_NPC` and captured `Stalker_NPC` outside `Police_station_prefab` → objective updates to *"Speak with the police officer"* → Police dialogue completes → fade + escort narration card plays.
- [ ] **Safe Walk Home & Win:** Fades back into follow camera facing North; timer is stopped & hidden; `Stalker_NPC` is deactivated; objective updates to *"Walk safely home"*; entering `Trigger_HomeSafeZone` opens the **Win Screen** with night-safety takeaways.

---

## 4. Lose Conditions & Restart Flow
- [ ] **Stalker Catch:** Standing still or walking into `Stalker_NPC` triggers the **Lose Screen** with catch reason.
- [ ] **Timer Expiry:** Letting `GameTimer` reach `00:00` (check red/amber pulse under `30s`) triggers the **Lose Screen** with timeout reason.
- [ ] **Buttons:** **Retry** / **Play Again** cleanly resets state, timer, stalker, and cursor; **Main Menu** loads `MainMenu.unity` with unlocked cursor.

---

## 5. Pre-Submission Reminder
- Temporary debug script `Assets/Scripts/Story/ObjectiveDebugMarkers.cs` can be toggled off anytime in Play Mode with **`F1`**, or deleted (+ its `.meta`) before exporting your final submission build.
