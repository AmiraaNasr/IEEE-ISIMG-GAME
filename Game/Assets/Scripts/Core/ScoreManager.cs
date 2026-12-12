using System;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Tracks visitor score, exploration points, and completion percentage for the current session.
    /// </summary>
    public class ScoreManager : MonoBehaviour
    {
        public int TotalScore { get; private set; }
        public int CorrectAnswersCount { get; private set; }
        public int TotalAttemptsCount { get; private set; }
        public int ExplorationBonusCount { get; private set; }

        public event Action<int> OnScoreChanged;

        private ExhibitionConfig _config = new ExhibitionConfig();

        public void Configure(ExhibitionConfig config)
        {
            if (config != null) _config = config;
        }

        public void ResetSession()
        {
            TotalScore = 0;
            CorrectAnswersCount = 0;
            TotalAttemptsCount = 0;
            ExplorationBonusCount = 0;
            OnScoreChanged?.Invoke(TotalScore);
        }

        public void RecordAnswer(bool isCorrect, bool firstTry)
        {
            TotalAttemptsCount++;
            if (!isCorrect) return;

            CorrectAnswersCount++;
            int earned = _config.pointsPerCorrectAnswer + (firstTry ? _config.firstTryBonusPoints : 0);
            AddPoints(earned);
        }

        public void RecordZoneDiscovered()
        {
            ExplorationBonusCount++;
            AddPoints(_config.explorationPointsPerZone);
        }

        public void RecordCommunityCompleted()
        {
            AddPoints(_config.communityCompletionPoints);
        }

        public void AddPoints(int amount)
        {
            if (amount <= 0) return;
            TotalScore += amount;
            OnScoreChanged?.Invoke(TotalScore);
        }
    }
}
