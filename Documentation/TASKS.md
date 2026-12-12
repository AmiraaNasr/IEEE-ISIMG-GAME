# TASKS — IEEE ISIMG NOOSPHERE

## M0 — Environment & Assets Inspection
- [x] Verify Unity 6 LTS (`6000.3.25f1`) + Windows Standalone Build Support
- [x] Verify Blender 5.2.2 LTS, Python 3.11 (PIL + NumPy), Git 2.52
- [x] Locate and inspect official IEEE ISIMG Student Branch logos (`LOGO/`)

## M1 — Documentation & Project Structure
- [x] Create `IEEE_NOOSPHERE/` folder hierarchy
- [x] Copy official logos to `Art/Branding/OfficialLogo/`
- [x] Create core documentation suite (13 markdown documents)
- [ ] Initialize Git repository

## M2 — Unity Project & Central Hub
- [ ] Initialize Unity 6 URP project in `Game/` with Input System, UGUI/TMP, Test Framework
- [ ] Import official logos into `Assets/Branding/OfficialLogo/`
- [ ] Generate Blender 5.2 original 3D models (`KnowledgeCore`, `HubIsland`, `LightBridge`, `ExplorerAvatar`) and export `.fbx`

## M3 — Player, Camera & Controls
- [ ] Implement `InputManager` (Gamepad + Keyboard/Mouse)
- [ ] Implement `PlayerController` with smooth movement, procedural animation, and boundary safety
- [ ] Implement `CameraManager` with collision avoidance, quiz focus transitions, and 1st-person toggle

## M4 — Interaction & Quiz Systems
- [ ] Author 54+ verified questions in `StreamingAssets/QuestionBank/*.json`
- [ ] Implement `QuestionDatabase`, `QuizManager`, and `InteractionSystem`
- [ ] Implement `LocalizationManager` (`en.json`)

## M5–M7 — All Six Communities & Welcome Pavilion
- [ ] Build CIS Island + AI neural lattice + Quiz Station
- [ ] Build CS Digital City + servers/code panels + Quiz Station
- [ ] Build RAS Robotics Lab + articulated robot arms + Quiz Station
- [ ] Build IAS Smart Industry + moving conveyor + Digital Twin + Quiz Station
- [ ] Build WIE Innovation Garden + helix sculpture + Quiz Station
- [ ] Build SIGHT Humanitarian City + solar/healthcare hub + Quiz Station
- [ ] Build IEEE ISIMG SB Welcome Pavilion + 23 Dec 2023 showcase + History Quiz

## M8–M9 — Progression, UI, Audio & Cinematics
- [ ] Implement `ScoreManager`, `ProgressionManager`, `BadgeManager`, `SaveManager`, `ExhibitionModeManager`
- [ ] Generate procedural `.wav` sound effects & ambient music; implement `AudioManager`
- [ ] Build full Gamepad-navigable UI (Attract, Opening, HUD, Quiz, Map, Pause, Settings, Badges, Finale, Results)

## M10 — Testing, Optimization & Windows Build
- [ ] Run automated Unity Test Framework suite
- [ ] Build Windows standalone executable (`Builds/Windows/IEEE_ISIMG_NOOSPHERE.exe`)
- [ ] Launch and verify built executable, capture screenshots, write final test report
