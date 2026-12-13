using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using IEEE.Noosphere.Audio;
using IEEE.Noosphere.Player;
using IEEE.Noosphere.Quiz;
using IEEE.Noosphere.UI;
using IEEE.Noosphere.World;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Root orchestrator initializing all Noosphere services, scene bindings,
    /// opening/finale cinematics, and exhibition auto-reset lifecycle.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Managers")]
        public LocalizationManager localizationManager;
        public GameStateManager stateManager;
        public ScoreManager scoreManager;
        public BadgeManager badgeManager;
        public ProgressionManager progressionManager;
        public SaveManager saveManager;
        public ExhibitionModeManager exhibitionMode;
        public InputManager inputManager;
        public PlayerController playerController;
        public CameraManager cameraManager;
        public InteractionSystem interactionSystem;
        public DestinationManager destinationManager;
        public KnowledgeCoreController knowledgeCore;
        public QuestionDatabase questionDatabase;
        public QuizManager quizManager;
        public AudioManager audioManager;
        public UIManager uiManager;

        [Header("Badge Icons")]
        public List<Sprite> badgeSprites = new List<Sprite>(); // CIS, CS, RAS, IAS, WIE, SIGHT, ALL

        [Header("Spawn & Camera")]
        public Transform playerSpawnPoint;
        public Transform attractCamPoint;
        public Transform attractLookTarget;

        private ExhibitionConfig _config = new ExhibitionConfig();
        private bool _isPlayingCinematic;

        private void Awake()
        {
            // Hub layout + colliders (stairs, Core terrace, walkable daises, solid props, island zones).
            // Applied at runtime so an already-built scene gets the fixes without a rebuild.
            NoosphereWorldLayout.Apply(knowledgeCore, attractLookTarget);

            LoadExhibitionConfig();

            Screen.SetResolution(_config.targetWidth, _config.targetHeight, _config.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);

            saveManager?.LoadSettings(_config.defaultQualityPreset);
            localizationManager?.LoadLanguage(_config.defaultLanguage);
            questionDatabase?.LoadAllBanks();
            destinationManager?.InitializeDefaults();

            var iconMap = BuildBadgeIconMap();
            badgeManager?.InitializeDefaults(iconMap);

            scoreManager?.Configure(_config);
            progressionManager?.Bind(scoreManager, badgeManager);
            audioManager?.Initialize(saveManager);
            quizManager?.Bind(questionDatabase, scoreManager, progressionManager, audioManager, _config);
            playerController?.Bind(inputManager, cameraManager, audioManager);
            cameraManager?.Bind(playerController != null ? playerController.transform : null, inputManager, playerController);
            exhibitionMode?.Initialize(_config, stateManager);
            knowledgeCore?.InitializeConduits();

            uiManager?.Bind(
                localizationManager,
                stateManager,
                scoreManager,
                progressionManager,
                badgeManager,
                quizManager,
                destinationManager,
                inputManager,
                cameraManager,
                saveManager,
                audioManager
            );

            if (uiManager != null && uiManager.minimapRadar != null)
            {
                uiManager.minimapRadar.Bind(
                    playerController != null ? playerController.transform : null,
                    cameraManager != null ? cameraManager.transform : null,
                    progressionManager);
            }

            WireWorldAndInput();
        }

        private void Start()
        {
            ResetToAttractMode();
            foreach (string arg in System.Environment.GetCommandLineArgs())
            {
                if (arg == "-captureDemoShots")
                {
                    StartCoroutine(CaptureDemoScreenshotsRoutine());
                    break;
                }
            }
        }

        private IEnumerator CaptureDemoScreenshotsRoutine()
        {
            string shotDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Screenshots"));
            Directory.CreateDirectory(shotDir);

            yield return new WaitForSecondsRealtime(0.8f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "01_attract_screen.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            BeginOpeningCinematic();
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "02_welcome_screen.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            BeginExplorationFromOpening();
            yield return new WaitForSecondsRealtime(0.7f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03_central_hub_core.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            FastTravelToDestination("CIS");
            yield return new WaitForSecondsRealtime(0.6f);
            var cis = destinationManager?.bindings.Find(b => b.id == "CIS")?.station;
            if (cis != null)
            {
                HandleStationInteracted(cis);
                yield return new WaitForSecondsRealtime(0.5f);
                quizManager?.BeginQuestions();
                yield return new WaitForSecondsRealtime(0.4f);
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04_cis_quiz.png"));
                yield return new WaitForSecondsRealtime(0.3f);
            }

            stateManager?.SetState(GameState.Map);
            yield return new WaitForSecondsRealtime(0.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "05_world_map.png"));
            yield return new WaitForSecondsRealtime(0.3f);

            stateManager?.SetState(GameState.Exploring);
            foreach (string id in ProgressionManager.RequiredCommunityIds)
                progressionManager?.MarkChallengeCompleted(id);
            yield return new WaitForSecondsRealtime(1.2f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "06_finale_awakened.png"));
            yield return new WaitForSecondsRealtime(4.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "07_results_screen.png"));
            yield return new WaitForSecondsRealtime(0.5f);

            Application.Quit();
        }

        private void LoadExhibitionConfig()
        {
            string path = Path.Combine(Application.streamingAssetsPath, "Config", "exhibition_config.json");
            if (File.Exists(path))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<ExhibitionConfig>(File.ReadAllText(path));
                    if (loaded != null) _config = loaded;
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[GameBootstrap] Config parse warning: {ex.Message}");
                }
            }
        }

        private Dictionary<string, Sprite> BuildBadgeIconMap()
        {
            var map = new Dictionary<string, Sprite>();
            string[] keys = { "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT", "ALL" };
            for (int i = 0; i < keys.Length && i < badgeSprites.Count; i++)
            {
                if (badgeSprites[i] != null) map[keys[i]] = badgeSprites[i];
            }
            return map;
        }

        private void WireWorldAndInput()
        {
            if (destinationManager != null && interactionSystem != null)
            {
                foreach (var binding in destinationManager.bindings)
                {
                    if (binding.station == null) continue;
                    interactionSystem.Register(binding.station);
                    var def = destinationManager.GetCommunity(binding.id);
                    if (def != null) binding.station.ConfigureColors(def.accentColor);

                    binding.station.OnStationInteracted += HandleStationInteracted;
                    binding.station.OnZoneEntered += zoneId => progressionManager?.MarkZoneVisited(zoneId);
                }
            }

            if (progressionManager != null)
            {
                progressionManager.OnCommunityCompleted += (id, _, _) =>
                {
                    destinationManager?.MarkStationCompleted(id);
                    var from = destinationManager?.GetFastTravelPoint(id);
                    if (knowledgeCore != null && from != null)
                        knowledgeCore.LaunchFragment(id, from.position + Vector3.up * 2.5f);
                    else
                        knowledgeCore?.ActivateConduit(id);
                    audioManager?.PlayNodeActivate();
                    ShowProgressToast(id);
                };
                progressionManager.OnAllCommunitiesCompleted += () => StartCoroutine(PlayFinaleSequence());
            }

            if (inputManager != null)
            {
                inputManager.OnAnyActivity += () => exhibitionMode?.RegisterActivity();
                inputManager.OnInteractPressed += HandleInteractInput;
                inputManager.OnCancelPressed += HandleCancelInput;
                inputManager.OnMapPressed += HandleMapInput;
                inputManager.OnPausePressed += HandlePauseInput;
                inputManager.OnInfoPressed += HandleInfoInput;
                inputManager.OnCameraTogglePressed += () =>
                {
                    if (stateManager != null && stateManager.CurrentState == GameState.Exploring)
                        cameraManager?.ToggleFirstPerson();
                };
            }

            if (uiManager != null)
            {
                uiManager.OnOpeningAccepted += BeginExplorationFromOpening;
                uiManager.OnFastTravelRequested += FastTravelToDestination;
                uiManager.OnRestartSessionRequested += ResetToAttractMode;
                uiManager.OnFinishTourRequested += () => stateManager?.SetState(GameState.Results);
            }

            if (exhibitionMode != null)
            {
                exhibitionMode.OnInactivityResetTriggered += ResetToAttractMode;
            }

            IslandZone.OnPlayerEntered -= HandleIslandEntered;
            IslandZone.OnPlayerEntered += HandleIslandEntered;
        }

        private void OnDestroy()
        {
            IslandZone.OnPlayerEntered -= HandleIslandEntered;
        }

        private string _lastIslandAnnounced;

        private void HandleIslandEntered(string communityId)
        {
            progressionManager?.MarkZoneVisited(communityId);
            if (stateManager == null || stateManager.CurrentState != GameState.Exploring) return;
            if (communityId == _lastIslandAnnounced) return;
            _lastIslandAnnounced = communityId;

            var c = destinationManager?.GetCommunity(communityId);
            if (c == null) return;
            bool done = progressionManager != null && progressionManager.IsCommunityCompleted(communityId);
            string status = done
                ? $"{c.shortName} quiz completed: its fragment already powers the Core."
                : $"Take the {c.shortName} quiz at the kiosk beside the {c.shortName} portal.";
            audioManager?.PlayClick();
            uiManager?.ShowToast($"Welcome to the {c.shortName} island: {c.fullName}\n{status}", 4.0f);
        }

        private void ShowProgressToast(string completedId)
        {
            if (progressionManager == null) return;
            int done = progressionManager.CompletedCommunityCount;
            int total = progressionManager.TotalRequiredCommunities;
            var c = destinationManager?.GetCommunity(completedId);
            string name = c != null ? c.shortName : completedId;
            if (done >= total)
            {
                uiManager?.ShowToast($"{name} fragment restored • {done}/{total} • The Knowledge Core is awakening!", 4.0f);
                return;
            }
            string next = null;
            foreach (var id in ProgressionManager.RequiredCommunityIds)
                if (!progressionManager.IsCommunityCompleted(id)) { next = id; break; }
            uiManager?.ShowToast($"{name} knowledge fragment sent to the Core • {done}/{total} • Next: {next}", 4.5f);
        }

        private void Update()
        {
            if (stateManager == null) return;

            if (stateManager.CurrentState == GameState.Attract && inputManager != null && inputManager.WasAnyStartInputPressedThisFrame())
            {
                audioManager?.PlayClick();
                BeginOpeningCinematic();
            }

            bool exploring = stateManager.CurrentState == GameState.Exploring && !_isPlayingCinematic;
            playerController?.SetControlEnabled(exploring);
            cameraManager?.SetOrbitEnabled(exploring);

            if (interactionSystem != null && playerController != null)
            {
                interactionSystem.UpdateDetection(playerController.transform.position, exploring);
                uiManager?.ShowInteractPrompt(interactionSystem.CurrentTarget);
            }
        }

        private void BeginOpeningCinematic()
        {
            stateManager?.SetState(GameState.Opening);
            if (attractCamPoint != null && attractLookTarget != null)
                cameraManager?.FocusOn(attractCamPoint.position, attractLookTarget.position);
        }

        private void BeginExplorationFromOpening()
        {
            cameraManager?.SnapBehindTarget();
            stateManager?.SetState(GameState.Exploring);
        }

        private void HandleStationInteracted(DestinationStation station)
        {
            if (station == null) return;
            audioManager?.PlayClick();
            playerController?.TriggerInteractAnimation();

            if (station.cameraFocusPoint != null && station.lookAtPoint != null)
                cameraManager?.FocusOn(station.cameraFocusPoint.position, station.lookAtPoint.position);

            if (station.kind == StationKind.CoreTerminal)
            {
                var coreDef = new CommunityDefinition
                {
                    id = "ISIMG_SB",
                    shortName = "KNOWLEDGE CORE",
                    fullName = "The Noosphere Central Terminal",
                    category = CommunityCategory.StudentBranch,
                    summary = localizationManager != null
                        ? localizationManager.Get("core_terminal_body")
                        : "Connect all 6 IEEE ISIMG communities around The Knowledge Core to awaken the sphere!"
                };
                stateManager?.SetState(GameState.Quiz);
                quizManager?.StartStationQuiz(coreDef);
                return;
            }

            var community = destinationManager?.GetCommunity(station.stationId);
            if (community != null)
            {
                progressionManager?.MarkZoneVisited(station.stationId);
                stateManager?.SetState(GameState.Quiz);
                quizManager?.StartStationQuiz(community);
            }
        }

        private void HandleInteractInput()
        {
            if (stateManager == null) return;
            if (stateManager.CurrentState == GameState.Exploring)
            {
                interactionSystem?.TryInteract();
            }
        }

        private void HandleCancelInput()
        {
            if (stateManager == null) return;
            switch (stateManager.CurrentState)
            {
                case GameState.Map:
                case GameState.Paused:
                    audioManager?.PlayBack();
                    stateManager.SetState(GameState.Exploring);
                    break;
                case GameState.Settings:
                case GameState.Badges:
                    audioManager?.PlayBack();
                    stateManager.SetState(GameState.Paused);
                    break;
                case GameState.Quiz:
                    audioManager?.PlayBack();
                    cameraManager?.ClearFocus();
                    stateManager.SetState(GameState.Exploring);
                    break;
            }
        }

        private void HandleMapInput()
        {
            if (stateManager == null) return;
            if (stateManager.CurrentState == GameState.Exploring)
            {
                audioManager?.PlayClick();
                stateManager.SetState(GameState.Map);
            }
            else if (stateManager.CurrentState == GameState.Map)
            {
                audioManager?.PlayBack();
                stateManager.SetState(GameState.Exploring);
            }
        }

        private void HandlePauseInput()
        {
            if (stateManager == null) return;
            if (stateManager.CurrentState == GameState.Exploring)
            {
                audioManager?.PlayClick();
                stateManager.SetState(GameState.Paused);
            }
            else if (stateManager.CurrentState == GameState.Paused ||
                     stateManager.CurrentState == GameState.Map ||
                     stateManager.CurrentState == GameState.Settings ||
                     stateManager.CurrentState == GameState.Badges)
            {
                audioManager?.PlayBack();
                stateManager.SetState(GameState.Exploring);
            }
        }

        private void HandleInfoInput()
        {
            if (stateManager != null && stateManager.CurrentState == GameState.Exploring)
            {
                audioManager?.PlayClick();
                uiManager?.ShowToast("IEEE ISIMG SB • Founded 23 Dec 2023 • 4 Technical Chapters & 2 Affinity Groups", 4.5f);
            }
        }

        private void FastTravelToDestination(string communityId)
        {
            var pt = destinationManager?.GetFastTravelPoint(communityId);
            if (pt != null && playerController != null)
            {
                playerController.TeleportTo(pt.position, pt.rotation);
                cameraManager?.SnapBehindTarget();
            }
            stateManager?.SetState(GameState.Exploring);
        }

        private IEnumerator PlayFinaleSequence()
        {
            _isPlayingCinematic = true;
            stateManager?.SetState(GameState.Finale);
            if (attractCamPoint != null && attractLookTarget != null)
                cameraManager?.FocusOn(attractCamPoint.position + Vector3.up * 4f, attractLookTarget.position);
            // Let the last knowledge fragment reach the globe before the overdrive
            yield return new WaitForSecondsRealtime(KnowledgeCoreController.FragmentFlightSeconds + 0.2f);
            audioManager?.PlayFinale();
            knowledgeCore?.TriggerFinaleOverdrive();


            yield return new WaitForSecondsRealtime(5.0f);

            _isPlayingCinematic = false;
            cameraManager?.ClearFocus();
            stateManager?.SetState(GameState.Results);
        }

        public void ResetToAttractMode()
        {
            StopAllCoroutines();
            _isPlayingCinematic = false;
            _lastIslandAnnounced = null;

            scoreManager?.ResetSession();
            badgeManager?.ResetSession();
            progressionManager?.ResetSession();
            questionDatabase?.ResetSessionHistory();
            knowledgeCore?.ResetVisuals();
            destinationManager?.ResetStationsVisuals();

            if (playerController != null && playerSpawnPoint != null)
            {
                playerController.TeleportTo(playerSpawnPoint.position, playerSpawnPoint.rotation);
                cameraManager?.SetFirstPerson(false);
            }

            if (attractCamPoint != null && attractLookTarget != null)
                cameraManager?.FocusOn(attractCamPoint.position, attractLookTarget.position);

            stateManager?.SetState(GameState.Attract, true);
        }
    }
}
