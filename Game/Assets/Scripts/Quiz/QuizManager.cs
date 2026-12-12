using System;
using System.Collections.Generic;
using UnityEngine;
using IEEE.Noosphere.Audio;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.Quiz
{
    /// <summary>
    /// Coordinates interactive community introduction and quiz question flow at any station.
    /// </summary>
    public class QuizManager : MonoBehaviour
    {
        private QuestionDatabase _database;
        private ScoreManager _scoreManager;
        private ProgressionManager _progressionManager;
        private AudioManager _audioManager;
        private ExhibitionConfig _config = new ExhibitionConfig();

        private CommunityDefinition _activeCommunity;
        private List<QuestionData> _sessionQuestions = new List<QuestionData>();
        private int _currentIndex;
        private bool _triedWrongOnCurrent;
        private bool _currentQuestionAnsweredCorrectly;

        public CommunityDefinition ActiveCommunity => _activeCommunity;
        public QuestionData CurrentQuestion => (_currentIndex >= 0 && _currentIndex < _sessionQuestions.Count) ? _sessionQuestions[_currentIndex] : null;
        public int CurrentQuestionNumber => _currentIndex + 1;
        public int TotalQuestions => _sessionQuestions.Count;
        public bool IsSessionFinished => _currentIndex >= _sessionQuestions.Count;

        public event Action<CommunityDefinition> OnQuizSessionStarted;
        public event Action<QuestionData, int, int> OnQuestionPresented;
        public event Action<bool, string, int> OnAnswerEvaluated;
        public event Action<CommunityDefinition> OnQuizSessionCompleted;

        public void Bind(
            QuestionDatabase database,
            ScoreManager scoreManager,
            ProgressionManager progressionManager,
            AudioManager audioManager,
            ExhibitionConfig config)
        {
            _database = database;
            _scoreManager = scoreManager;
            _progressionManager = progressionManager;
            _audioManager = audioManager;
            if (config != null) _config = config;
        }

        public void StartStationQuiz(CommunityDefinition community)
        {
            if (community == null || _database == null) return;
            _activeCommunity = community;
            int qCount = Mathf.Max(1, _config.questionsPerStationVisit);
            _sessionQuestions = _database.DrawQuestions(community.id, qCount);
            _currentIndex = 0;
            _triedWrongOnCurrent = false;
            _currentQuestionAnsweredCorrectly = false;

            OnQuizSessionStarted?.Invoke(_activeCommunity);
        }

        public void BeginQuestions()
        {
            if (_sessionQuestions.Count == 0)
            {
                CompleteSession();
                return;
            }
            PresentCurrentQuestion();
        }

        private void PresentCurrentQuestion()
        {
            _triedWrongOnCurrent = false;
            _currentQuestionAnsweredCorrectly = false;
            OnQuestionPresented?.Invoke(CurrentQuestion, CurrentQuestionNumber, TotalQuestions);
        }

        public void SubmitAnswer(int chosenOptionIndex)
        {
            var q = CurrentQuestion;
            if (q == null || _currentQuestionAnsweredCorrectly) return;
            if (q.options == null || chosenOptionIndex < 0 || chosenOptionIndex >= q.options.Length) return;

            bool isCorrect = chosenOptionIndex == q.correctAnswerIndex;
            if (isCorrect)
            {
                _currentQuestionAnsweredCorrectly = true;
                _scoreManager?.RecordAnswer(true, !_triedWrongOnCurrent);
                _audioManager?.PlayCorrect();
                OnAnswerEvaluated?.Invoke(true, q.explanation, q.correctAnswerIndex);
            }
            else
            {
                _triedWrongOnCurrent = true;
                _scoreManager?.RecordAnswer(false, false);
                _audioManager?.PlayWrong();
                OnAnswerEvaluated?.Invoke(false, "Take another look or open the hint — you've got this!", q.correctAnswerIndex);
            }
        }

        public void AdvanceAfterCorrectAnswer()
        {
            if (!_currentQuestionAnsweredCorrectly && _sessionQuestions.Count > 0) return;
            _currentIndex++;
            if (_currentIndex >= _sessionQuestions.Count)
                CompleteSession();
            else
                PresentCurrentQuestion();
        }

        private void CompleteSession()
        {
            if (_activeCommunity == null) return;
            var completed = _activeCommunity;
            _progressionManager?.MarkChallengeCompleted(completed.id);
            _audioManager?.PlayNodeActivate();
            OnQuizSessionCompleted?.Invoke(completed);
        }
    }
}
