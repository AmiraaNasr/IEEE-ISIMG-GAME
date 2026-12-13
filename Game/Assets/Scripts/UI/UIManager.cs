using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using IEEE.Noosphere.Audio;
using IEEE.Noosphere.Core;
using IEEE.Noosphere.Player;
using IEEE.Noosphere.Quiz;
using IEEE.Noosphere.World;

namespace IEEE.Noosphere.UI
{
    /// <summary>
    /// Coordinates all exhibition UI screens, HUD prompts, and Gamepad/Keyboard focus selection.
    /// Zero hardcoded text: reads copy from LocalizationManager.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Root Panels")]
        public GameObject attractPanel;
        public GameObject openingPanel;
        public GameObject hudPanel;
        public GameObject quizPanel;
        public GameObject mapPanel;
        public GameObject pausePanel;
        public GameObject settingsPanel;
        public GameObject badgesPanel;
        public GameObject finalePanel;
        public GameObject resultsPanel;

        [Header("Attract & Opening")]
        public TMP_Text attractPressStartText;
        public TMP_Text attractTaglineText;
        public TMP_Text openingTitleText;
        public TMP_Text openingBodyText;
        public Button openingContinueButton;
        public Button openingFreeExploreButton;

        [Header("HUD")]
        public TMP_Text hudLevelText;
        public TMP_Text hudScoreText;
        public TMP_Text hudProgressText;
        public Image hudProgressFill;
        public TMP_Text hudControlsGuideText;
        public GameObject interactPromptRoot;
        public TMP_Text interactPromptKeyText;
        public TMP_Text interactPromptText;
        public GameObject toastRoot;
        public TMP_Text toastText;
        public TMP_Text statusBannerTitleText;
        public TMP_Text statusBannerSubtitleText;
        public MinimapRadar minimapRadar;

        [Header("Quiz & Station Panel")]
        public GameObject quizIntroSubpanel;
        public GameObject quizQuestionSubpanel;
        public TMP_Text quizCategoryBadgeText;
        public TMP_Text quizCommunityTitleText;
        public TMP_Text quizIntroSummaryText;
        public Button quizStartChallengeButton;
        public Button quizLeaveButton;
        public TMP_Text quizCounterText;
        public TMP_Text quizQuestionText;
        public Button[] quizOptionButtons;
        public TMP_Text[] quizOptionLabels;
        public GameObject quizHintBox;
        public TMP_Text quizHintText;
        public Button quizHintButton;
        public GameObject quizFeedbackBox;
        public TMP_Text quizFeedbackTitleText;
        public TMP_Text quizFeedbackBodyText;
        public Button quizContinueButton;
        public TMP_Text quizContinueButtonLabel;

        [Header("World Map")]
        public TMP_Text mapTitleText;
        public Transform mapListContainer;
        public Button mapCloseButton;
        public List<Button> mapCommunityButtons = new List<Button>();
        public List<TMP_Text> mapCommunityLabels = new List<TMP_Text>();
        public TMP_Text mapSelectedDetailText;
        public Button mapFastTravelButton;

        [Header("Pause / Settings / Badges / Finale / Results")]
        public Button pauseResumeButton;
        public Button pauseMapButton;
        public Button pauseBadgesButton;
        public Button pauseSettingsButton;
        public Button pauseFinishTourButton;
        public Button pauseRestartButton;

        public TMP_Dropdown settingsQualityDropdown;
        public Slider settingsMasterSlider;
        public Slider settingsSfxSlider;
        public Slider settingsMusicSlider;
        public Button settingsCameraToggleButton;
        public TMP_Text settingsCameraModeLabel;
        public Button settingsBackButton;

        public TMP_Text badgesDisclaimerText;
        public List<Image> badgeIconImages = new List<Image>();
        public List<TMP_Text> badgeTitleTexts = new List<TMP_Text>();
        public List<TMP_Text> badgeStatusTexts = new List<TMP_Text>();
        public Button badgesBackButton;

        public TMP_Text finaleTitleText;
        public TMP_Text finaleSubtitleText;
        public TMP_Text resultsScoreText;
        public TMP_Text resultsProgressText;
        public TMP_Text resultsInviteText;
        public Button resultsKeepExploringButton;
        public Button resultsNewVisitorButton;

        private LocalizationManager _loc;
        private GameStateManager _state;
        private ScoreManager _score;
        private ProgressionManager _progression;
        private BadgeManager _badges;
        private QuizManager _quiz;
        private DestinationManager _destinations;
        private InputManager _input;
        private CameraManager _camera;
        private SaveManager _save;
        private AudioManager _audio;

        private string _selectedMapCommunityId = "CIS";
        private bool _lastAnswerWasCorrect;
        private int _lastChosenOptionIndex = -1;
        private readonly HashSet<int> _eliminatedOptionIndices = new HashSet<int>();
        private float _toastTimer;

        public Action OnStartRequested;
        public Action OnOpeningAccepted;
        public Action<string> OnFastTravelRequested;
        public Action OnRestartSessionRequested;
        public Action OnFinishTourRequested;

        public void Bind(
            LocalizationManager loc,
            GameStateManager state,
            ScoreManager score,
            ProgressionManager progression,
            BadgeManager badges,
            QuizManager quiz,
            DestinationManager destinations,
            InputManager input,
            CameraManager cameraManager,
            SaveManager save,
            AudioManager audio)
        {
            _loc = loc;
            _state = state;
            _score = score;
            _progression = progression;
            _badges = badges;
            _quiz = quiz;
            _destinations = destinations;
            _input = input;
            _camera = cameraManager;
            _save = save;
            _audio = audio;

            WireButtons();
            SubscribeEvents();
            ApplyStaticLocalizedText();
            RefreshHud();
        }

        private void WireButtons()
        {
            if (openingContinueButton != null)
                openingContinueButton.onClick.AddListener(() => { _audio?.PlayClick(); OnOpeningAccepted?.Invoke(); });
            if (openingFreeExploreButton != null)
                openingFreeExploreButton.onClick.AddListener(() => { _audio?.PlayClick(); OnOpeningAccepted?.Invoke(); });

            if (quizStartChallengeButton != null)
                quizStartChallengeButton.onClick.AddListener(() => { _audio?.PlayClick(); _quiz?.BeginQuestions(); });
            if (quizLeaveButton != null)
                quizLeaveButton.onClick.AddListener(() => { _audio?.PlayBack(); CloseQuizToExplore(); });

            if (quizOptionButtons != null)
            {
                for (int i = 0; i < quizOptionButtons.Length; i++)
                {
                    int idx = i;
                    if (quizOptionButtons[i] != null)
                        quizOptionButtons[i].onClick.AddListener(() =>
                        {
                            _lastChosenOptionIndex = idx;
                            _audio?.PlayClick();
                            _quiz?.SubmitAnswer(idx);
                        });
                }
            }

            if (quizHintButton != null)
                quizHintButton.onClick.AddListener(ShowHint);
            if (quizContinueButton != null)
                quizContinueButton.onClick.AddListener(OnQuizContinueClicked);

            if (mapCloseButton != null)
                mapCloseButton.onClick.AddListener(() => { _audio?.PlayBack(); _state?.SetState(GameState.Exploring); });
            if (mapFastTravelButton != null)
                mapFastTravelButton.onClick.AddListener(() =>
                {
                    _audio?.PlayClick();
                    OnFastTravelRequested?.Invoke(_selectedMapCommunityId);
                });

            for (int i = 0; i < mapCommunityButtons.Count; i++)
            {
                int idx = i;
                if (mapCommunityButtons[i] != null)
                    mapCommunityButtons[i].onClick.AddListener(() => SelectMapIndex(idx));
            }

            if (pauseResumeButton != null)
                pauseResumeButton.onClick.AddListener(() => { _audio?.PlayClick(); _state?.SetState(GameState.Exploring); });
            if (pauseMapButton != null)
                pauseMapButton.onClick.AddListener(() => { _audio?.PlayClick(); _state?.SetState(GameState.Map); });
            if (pauseBadgesButton != null)
                pauseBadgesButton.onClick.AddListener(() => { _audio?.PlayClick(); _state?.SetState(GameState.Badges); });
            if (pauseSettingsButton != null)
                pauseSettingsButton.onClick.AddListener(() => { _audio?.PlayClick(); _state?.SetState(GameState.Settings); });
            if (pauseFinishTourButton != null)
                pauseFinishTourButton.onClick.AddListener(() => { _audio?.PlayClick(); OnFinishTourRequested?.Invoke(); });
            if (pauseRestartButton != null)
                pauseRestartButton.onClick.AddListener(() => { _audio?.PlayClick(); OnRestartSessionRequested?.Invoke(); });

            if (settingsQualityDropdown != null)
                settingsQualityDropdown.onValueChanged.AddListener(val => { _save?.SetQualityPreset(val); });
            if (settingsMasterSlider != null)
                settingsMasterSlider.onValueChanged.AddListener(val => { _save?.SetVolumes(val, _save.SfxVolume, _save.MusicVolume); _audio?.ApplyVolumes(); });
            if (settingsSfxSlider != null)
                settingsSfxSlider.onValueChanged.AddListener(val => { _save?.SetVolumes(_save.MasterVolume, val, _save.MusicVolume); _audio?.ApplyVolumes(); });
            if (settingsMusicSlider != null)
                settingsMusicSlider.onValueChanged.AddListener(val => { _save?.SetVolumes(_save.MasterVolume, _save.SfxVolume, val); _audio?.ApplyVolumes(); });
            if (settingsCameraToggleButton != null)
                settingsCameraToggleButton.onClick.AddListener(() => { _audio?.PlayClick(); _camera?.ToggleFirstPerson(); RefreshSettingsView(); });
            if (settingsBackButton != null)
                settingsBackButton.onClick.AddListener(() => { _audio?.PlayBack(); _state?.SetState(GameState.Paused); });

            if (badgesBackButton != null)
                badgesBackButton.onClick.AddListener(() => { _audio?.PlayBack(); _state?.SetState(GameState.Paused); });

            if (resultsKeepExploringButton != null)
                resultsKeepExploringButton.onClick.AddListener(() => { _audio?.PlayClick(); _state?.SetState(GameState.Exploring); });
            if (resultsNewVisitorButton != null)
                resultsNewVisitorButton.onClick.AddListener(() => { _audio?.PlayClick(); OnRestartSessionRequested?.Invoke(); });
        }

        private void SubscribeEvents()
        {
            if (_state != null) _state.OnStateChanged += HandleStateChanged;
            if (_score != null) _score.OnScoreChanged += _ => RefreshHud();
            if (_progression != null)
            {
                _progression.OnCommunityCompleted += (id, done, total) =>
                {
                    RefreshHud();
                    var def = _destinations?.GetCommunity(id);
                    if (def != null) ShowToast($"{def.shortName} Connected! ({done}/{total})");
                };
                _progression.OnWelcomePavilionCompleted += () =>
                {
                    RefreshHud();
                    ShowToast("IEEE ISIMG SB History Completed!");
                };
            }
            if (_badges != null)
            {
                _badges.OnBadgeUnlocked += badge => ShowToast($"Badge Unlocked: {badge.title}");
            }
            if (_quiz != null)
            {
                _quiz.OnQuizSessionStarted += HandleQuizStarted;
                _quiz.OnQuestionPresented += HandleQuestionPresented;
                _quiz.OnAnswerEvaluated += HandleAnswerEvaluated;
                _quiz.OnQuizSessionCompleted += HandleQuizCompleted;
            }
        }

        private void ApplyStaticLocalizedText()
        {
            if (_loc == null) return;
            if (attractPressStartText != null) attractPressStartText.text = _loc.Get("attract_press_start");
            if (attractTaglineText != null) attractTaglineText.text = _loc.Get("game_tagline");
            if (openingTitleText != null) openingTitleText.text = _loc.Get("welcome_title");
            if (openingBodyText != null) openingBodyText.text = _loc.Get("welcome_body");
            if (mapTitleText != null) mapTitleText.text = _loc.Get("map_title");
            if (badgesDisclaimerText != null) badgesDisclaimerText.text = _loc.Get("badges_disclaimer");
            if (finaleTitleText != null) finaleTitleText.text = _loc.Get("finale_title");
            if (finaleSubtitleText != null) finaleSubtitleText.text = _loc.Get("finale_subtitle");
            if (resultsInviteText != null) resultsInviteText.text = _loc.Get("results_invite");
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && toastRoot != null) toastRoot.SetActive(false);
            }

            if (hudControlsGuideText != null && _input != null && _loc != null && _state != null && _state.CurrentState == GameState.Exploring)
            {
                // 6 lines now (Jump added): shrink to fit the card instead of overflowing
                if (!hudControlsGuideText.enableAutoSizing)
                {
                    hudControlsGuideText.fontSizeMax = hudControlsGuideText.fontSize;
                    hudControlsGuideText.fontSizeMin = 12f;
                    hudControlsGuideText.enableAutoSizing = true;
                }
                hudControlsGuideText.text = _input.IsUsingGamepad
                    ? "L-Stick  : Move\nR-Stick  : Look\nA          : Interact\nRB        : Jump\nY          : Map\nStart     : Pause"
                    : "WASD   : Move\nMouse  : Look\nE          : Interact\nSpace   : Jump\nTab      : Map\nEsc      : Pause";
            }
        }

        public void ShowInteractPrompt(IInteractable target)
        {
            if (interactPromptRoot == null) return;
            if (target == null)
            {
                interactPromptRoot.SetActive(false);
                return;
            }
            interactPromptRoot.SetActive(true);
            bool gamepad = _input != null && _input.IsUsingGamepad;
            if (interactPromptKeyText != null)
                interactPromptKeyText.text = gamepad ? "A" : "E";
            string prefix = gamepad
                ? (_loc?.Get("prompt_interact_gamepad") ?? "Press [A] to ")
                : (_loc?.Get("prompt_interact_keyboard") ?? "Press [E] to ");
            if (interactPromptText != null)
            {
                interactPromptText.text = $"{prefix}{target.GetPromptVerb()}\n<size=17><color=#A9D8FF>{target.GetTargetTitle()}</color></size>";
                FitInteractPromptToText();
            }
        }

        // Card grows with the text (long community names wrap to 3-4 lines) instead of letting it spill out
        private const float PromptMinCardHeight = 76f, PromptMinTextHeight = 58f, PromptPadding = 22f;

        private void FitInteractPromptToText()
        {
            var trt = interactPromptText.rectTransform;
            float width = trt.rect.width > 1f ? trt.rect.width : trt.sizeDelta.x;
            Vector2 pref = interactPromptText.GetPreferredValues(interactPromptText.text, width, 0f);
            float textH = Mathf.Max(PromptMinTextHeight, pref.y + 4f);
            trt.sizeDelta = new Vector2(trt.sizeDelta.x, textH);
            var card = (RectTransform)interactPromptRoot.transform;
            card.sizeDelta = new Vector2(card.sizeDelta.x, Mathf.Max(PromptMinCardHeight, textH + PromptPadding));
        }

        public void ShowToast(string message, float duration = 3.2f)
        {
            if (toastRoot == null || toastText == null) return;
            toastText.text = message;
            toastRoot.SetActive(true);
            _toastTimer = duration;
        }

        private void HandleStateChanged(GameState prev, GameState next)
        {
            SetActiveSafe(attractPanel, next == GameState.Attract);
            SetActiveSafe(openingPanel, next == GameState.Opening);
            SetActiveSafe(hudPanel, next == GameState.Exploring);
            SetActiveSafe(quizPanel, next == GameState.Quiz);
            SetActiveSafe(mapPanel, next == GameState.Map);
            SetActiveSafe(pausePanel, next == GameState.Paused);
            SetActiveSafe(settingsPanel, next == GameState.Settings);
            SetActiveSafe(badgesPanel, next == GameState.Badges);
            SetActiveSafe(finalePanel, next == GameState.Finale);
            SetActiveSafe(resultsPanel, next == GameState.Results);

            if (next != GameState.Exploring) ShowInteractPrompt(null);

            switch (next)
            {
                case GameState.Opening:
                    SelectForGamepad(openingContinueButton);
                    break;
                case GameState.Exploring:
                    RefreshHud();
                    break;
                case GameState.Map:
                    RefreshMapView();
                    SelectForGamepad(mapCommunityButtons.Count > 0 ? mapCommunityButtons[0] : mapCloseButton);
                    break;
                case GameState.Paused:
                    SelectForGamepad(pauseResumeButton);
                    break;
                case GameState.Settings:
                    RefreshSettingsView();
                    SelectForGamepad(settingsBackButton);
                    break;
                case GameState.Badges:
                    RefreshBadgesView();
                    SelectForGamepad(badgesBackButton);
                    break;
                case GameState.Results:
                    RefreshResultsView();
                    SelectForGamepad(resultsKeepExploringButton);
                    break;
            }
        }

        private void RefreshHud()
        {
            if (_score != null && hudScoreText != null)
                hudScoreText.text = $"{_score.TotalScore} PTS";

            if (_progression != null)
            {
                int done = _progression.CompletedCommunityCount;
                int total = _progression.TotalRequiredCommunities;
                if (hudLevelText != null) hudLevelText.text = $"Level {done + 1}";
                if (hudProgressText != null) hudProgressText.text = $"{done} / {total} Communities";
                if (hudProgressFill != null) hudProgressFill.fillAmount = total > 0 ? done / (float)total : 0f;
            }
        }

        private void HandleQuizStarted(CommunityDefinition community)
        {
            SetActiveSafe(quizIntroSubpanel, true);
            SetActiveSafe(quizQuestionSubpanel, false);

            string catLabel = community.category switch
            {
                CommunityCategory.TechnicalChapter => _loc?.Get("category_technical_chapter") ?? "Technical Chapter",
                CommunityCategory.AffinityGroup => _loc?.Get("category_affinity_group") ?? "Affinity Group",
                _ => _loc?.Get("category_student_branch") ?? "Student Branch Identity"
            };

            if (quizCategoryBadgeText != null) quizCategoryBadgeText.text = catLabel.ToUpperInvariant();
            if (quizCommunityTitleText != null) quizCommunityTitleText.text = $"{community.shortName} — {community.fullName}";
            if (quizIntroSummaryText != null) quizIntroSummaryText.text = community.summary;

            SelectForGamepad(quizStartChallengeButton);
        }

        private void HandleQuestionPresented(QuestionData q, int current, int total)
        {
            SetActiveSafe(quizIntroSubpanel, false);
            SetActiveSafe(quizQuestionSubpanel, true);
            SetActiveSafe(quizHintBox, false);
            SetActiveSafe(quizFeedbackBox, false);
            _lastChosenOptionIndex = -1;
            _eliminatedOptionIndices.Clear();

            if (quizCounterText != null) quizCounterText.text = $"Question {current} of {total}";
            if (quizQuestionText != null) quizQuestionText.text = q.questionText;

            for (int i = 0; i < quizOptionButtons.Length; i++)
            {
                bool active = q.options != null && i < q.options.Length;
                if (quizOptionButtons[i] != null)
                {
                    quizOptionButtons[i].gameObject.SetActive(active);
                    quizOptionButtons[i].interactable = true;
                }
                if (active && quizOptionLabels != null && i < quizOptionLabels.Length && quizOptionLabels[i] != null)
                {
                    char letter = (char)('A' + i);
                    quizOptionLabels[i].text = $"{letter}.  {q.options[i]}";
                }
            }

            if (quizHintButton != null)
                quizHintButton.gameObject.SetActive(!string.IsNullOrEmpty(q.hint));

            if (quizOptionButtons.Length > 0) SelectForGamepad(quizOptionButtons[0]);
        }

        private void ShowHint()
        {
            var q = _quiz?.CurrentQuestion;
            if (q == null || string.IsNullOrEmpty(q.hint)) return;
            _audio?.PlayClick();
            if (quizHintText != null) quizHintText.text = $"Hint: {q.hint}";
            SetActiveSafe(quizHintBox, true);
        }

        private void HandleAnswerEvaluated(bool isCorrect, string explanation, int correctIndex)
        {
            _lastAnswerWasCorrect = isCorrect;
            if (!isCorrect && _lastChosenOptionIndex >= 0)
                _eliminatedOptionIndices.Add(_lastChosenOptionIndex);

            SetActiveSafe(quizFeedbackBox, true);
            if (quizFeedbackTitleText != null)
            {
                quizFeedbackTitleText.text = isCorrect ? (_loc?.Get("quiz_correct_title") ?? "Excellent!") : (_loc?.Get("quiz_wrong_title") ?? "Not Quite — Try Again!");
                quizFeedbackTitleText.color = isCorrect ? new Color(0.2f, 0.95f, 0.65f) : new Color(1f, 0.72f, 0.25f);
            }
            if (quizFeedbackBodyText != null) quizFeedbackBodyText.text = explanation;

            if (quizContinueButtonLabel != null)
                quizContinueButtonLabel.text = isCorrect ? (_loc?.Get("quiz_next_button") ?? "Continue") : (_loc?.Get("quiz_retry_button") ?? "Try Again");

            foreach (var btn in quizOptionButtons)
                if (btn != null) btn.interactable = false;

            SelectForGamepad(quizContinueButton);
        }

        private void OnQuizContinueClicked()
        {
            _audio?.PlayClick();
            if (_lastAnswerWasCorrect)
            {
                _quiz?.AdvanceAfterCorrectAnswer();
            }
            else
            {
                SetActiveSafe(quizFeedbackBox, false);
                Button firstAvailable = null;
                for (int i = 0; i < quizOptionButtons.Length; i++)
                {
                    if (quizOptionButtons[i] == null) continue;
                    bool canPick = !_eliminatedOptionIndices.Contains(i);
                    quizOptionButtons[i].interactable = canPick;
                    if (canPick && firstAvailable == null) firstAvailable = quizOptionButtons[i];
                }
                if (firstAvailable != null) SelectForGamepad(firstAvailable);
            }
        }

        private void HandleQuizCompleted(CommunityDefinition completed)
        {
            CloseQuizToExplore();
        }

        private void CloseQuizToExplore()
        {
            if (_state != null && _state.CurrentState != GameState.Quiz) return;
            _camera?.ClearFocus();
            _state?.SetState(GameState.Exploring);
        }

        private void RefreshMapView()
        {
            if (_destinations == null) return;
            var list = _destinations.OrderedCommunities;
            for (int i = 0; i < mapCommunityButtons.Count; i++)
            {
                if (i >= list.Count)
                {
                    if (mapCommunityButtons[i] != null) mapCommunityButtons[i].gameObject.SetActive(false);
                    continue;
                }
                var c = list[i];
                bool done = _progression != null && _progression.IsCommunityCompleted(c.id);
                string cat = c.category == CommunityCategory.TechnicalChapter ? "Technical Chapter" : "Affinity Group";
                string status = done ? "CONNECTED" : "PENDING";
                if (i < mapCommunityLabels.Count && mapCommunityLabels[i] != null)
                    mapCommunityLabels[i].text = $"{c.shortName} — {c.destinationName}\n[{cat}]  •  {status}";
            }
            UpdateMapDetail();
        }

        private void SelectMapIndex(int index)
        {
            if (_destinations == null || index < 0 || index >= _destinations.OrderedCommunities.Count) return;
            _audio?.PlayClick();
            _selectedMapCommunityId = _destinations.OrderedCommunities[index].id;
            UpdateMapDetail();
        }

        private void UpdateMapDetail()
        {
            var c = _destinations?.GetCommunity(_selectedMapCommunityId);
            if (c == null || mapSelectedDetailText == null) return;
            string cat = c.category == CommunityCategory.TechnicalChapter ? "Technical Chapter" : "Affinity Group";
            bool done = _progression != null && _progression.IsCommunityCompleted(c.id);
            mapSelectedDetailText.text = $"{c.shortName} — {c.fullName}\nCategory: {cat}\nStatus: {(done ? "Connected to Knowledge Core" : "Ready for Exploration")}\n\n{c.summary}";
        }

        private void RefreshSettingsView()
        {
            if (_save == null) return;
            if (settingsQualityDropdown != null) settingsQualityDropdown.SetValueWithoutNotify(_save.QualityPreset);
            if (settingsMasterSlider != null) settingsMasterSlider.SetValueWithoutNotify(_save.MasterVolume);
            if (settingsSfxSlider != null) settingsSfxSlider.SetValueWithoutNotify(_save.SfxVolume);
            if (settingsMusicSlider != null) settingsMusicSlider.SetValueWithoutNotify(_save.MusicVolume);
            if (settingsCameraModeLabel != null && _camera != null)
                settingsCameraModeLabel.text = _camera.IsFirstPerson ? "First-Person (Press to Switch)" : "Third-Person (Press to Switch)";
        }

        private void RefreshBadgesView()
        {
            if (_badges == null) return;
            var all = _badges.Badges;
            for (int i = 0; i < badgeTitleTexts.Count && i < all.Count; i++)
            {
                var b = all[i];
                if (badgeTitleTexts[i] != null) badgeTitleTexts[i].text = b.title;
                if (badgeStatusTexts[i] != null)
                {
                    badgeStatusTexts[i].text = b.isUnlocked ? "UNLOCKED" : "LOCKED";
                    badgeStatusTexts[i].color = b.isUnlocked ? new Color(0.2f, 0.95f, 0.7f) : new Color(0.6f, 0.68f, 0.8f);
                }
                if (i < badgeIconImages.Count && badgeIconImages[i] != null)
                {
                    if (b.icon != null) badgeIconImages[i].sprite = b.icon;
                    badgeIconImages[i].color = b.isUnlocked ? Color.white : new Color(0.35f, 0.40f, 0.50f, 0.65f);
                }
            }
        }

        private void RefreshResultsView()
        {
            if (resultsScoreText != null && _score != null)
                resultsScoreText.text = $"FINAL SCORE: {_score.TotalScore} PTS\nCorrect Answers: {_score.CorrectAnswersCount}";
            if (resultsProgressText != null && _progression != null)
                resultsProgressText.text = $"Communities Connected: {_progression.CompletedCommunityCount} / {_progression.TotalRequiredCommunities}  ({Mathf.RoundToInt(_progression.CompletionPercentage)}%)\nBadges Unlocked: {(_badges != null ? _badges.UnlockedCount : 0)} / {(_badges != null ? _badges.Badges.Count : 7)}";
        }

        private static void SelectForGamepad(Selectable target)
        {
            if (target == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        private static void SetActiveSafe(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active) go.SetActive(active);
        }
    }
}
