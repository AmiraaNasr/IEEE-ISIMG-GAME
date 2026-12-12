# TECHNICAL ARCHITECTURE — IEEE ISIMG NOOSPHERE

## 1. Engine & Stack
- **Engine**: Unity 6 LTS (`6000.3.25f1`), Universal Render Pipeline (URP)
- **Language**: C# (.NET Standard 2.1)
- **Input**: Unity Input System (`com.unity.inputsystem`) with Xbox Gamepad + Keyboard/Mouse action map
- **UI**: Unity UGUI + TextMeshPro + Localization Service (`StreamingAssets/Localization/*.json`)
- **3D Authoring**: Blender 5.2.2 LTS -> `.fbx` export pipeline
- **Audio**: Procedural `.wav` SFX & ambient score synthesized for offline zero-dependency playback
- **Testing**: Unity Test Framework (EditMode & PlayMode tests)

## 2. Core Modular Systems (`Assets/Scripts/`)
| Module | Responsibility |
|---|---|
| `GameBootstrap` | Initializes persistent services, loads config, localization, question bank, and enters Attract state. |
| `GameStateManager` | State machine: `Attract`, `Opening`, `Exploring`, `Pavilion`, `Quiz`, `Paused`, `Map`, `Finale`, `Results`. |
| `InputManager` | Wraps Unity Input System actions, tracks active input device (Gamepad vs Keyboard/Mouse) for live HUD hints, notifies inactivity timer. |
| `PlayerController` | CharacterController movement, sprint, slope/gravity handling, procedural limb/hover animation, out-of-bounds safety recovery. |
| `CameraManager` | Smooth third-person orbit camera with spherecast collision avoidance, smooth transition targeting for quiz stations & finale, and 1st-person toggle. |
| `InteractionSystem` | Proximity detector for `IInteractable` stations, floating prompt controller, closest-target selection. |
| `DestinationManager` | Registry of all 6 communities + Welcome Pavilion, activation state, energy conduit visual state, fast-travel/guidance waypoints. |
| `QuestionDatabase` | Loads external JSON question collections (`StreamingAssets/QuestionBank/*.json`) and mirrors ScriptableObject definitions; handles non-repeating randomized selection. |
| `QuizManager` | Runs interactive station sessions (community intro -> question loop -> hints -> feedback/explanation -> completion callback). |
| `ScoreManager` | Tracks points, first-try bonuses, exploration points, and completion percentage. |
| `ProgressionManager` | Tracks visited zones, completed communities, Knowledge Core power level (0–6), triggers Finale sequence. |
| `BadgeManager` | Evaluates and unlocks the 7 game achievement badges. |
| `UIManager` | Coordinates Attract, HUD, Control Guide, Community Intro, Quiz, Map, Pause, Settings, Badges, and Results views with full gamepad focus management. |
| `LocalizationManager` | Key-value text lookup from `StreamingAssets/Localization/en.json` (ready for `fr.json`, `ar.json`). |
| `AudioManager` | Ambient loop, UI chimes, footstep/interaction/correct/wrong/node-activation/finale audio cues with volume settings. |
| `SaveManager` | Persists quality preset and audio settings locally (`PlayerPrefs` / JSON config); never stores personal data. |
| `ExhibitionModeManager` | Monitors inactivity timer, smoothly resets session state back to Attract Screen while preserving settings. |

## 3. Data-Driven External Assets
- `Assets/StreamingAssets/QuestionBank/questions_cis.json` (and `cs`, `ras`, `ias`, `wie`, `sight`, `isimg_sb`)
- `Assets/StreamingAssets/Localization/en.json`
- `Assets/StreamingAssets/Config/exhibition_config.json`
- `Assets/ScriptableObjects/` (Community definitions, Badge definitions, QuestionBank asset templates)
