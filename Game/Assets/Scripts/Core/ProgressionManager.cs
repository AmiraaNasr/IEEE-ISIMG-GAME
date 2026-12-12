using System;
using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Tracks discovered zones, completed IEEE ISIMG communities (0..6),
    /// Welcome Pavilion history quiz completion, and Knowledge Core awakening.
    /// </summary>
    public class ProgressionManager : MonoBehaviour
    {
        public static readonly string[] RequiredCommunityIds = { "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT" };

        private readonly HashSet<string> _visitedZones = new HashSet<string>();
        private readonly HashSet<string> _completedCommunities = new HashSet<string>();
        public bool WelcomePavilionCompleted { get; private set; }
        public bool FinaleTriggered { get; private set; }

        public int CompletedCommunityCount => _completedCommunities.Count;
        public int TotalRequiredCommunities => RequiredCommunityIds.Length;
        public float CompletionPercentage => (CompletedCommunityCount / (float)TotalRequiredCommunities) * 100f;

        public event Action<string> OnZoneDiscovered;
        public event Action<string, int, int> OnCommunityCompleted;
        public event Action OnWelcomePavilionCompleted;
        public event Action OnAllCommunitiesCompleted;

        private ScoreManager _scoreManager;
        private BadgeManager _badgeManager;

        public void Bind(ScoreManager scoreManager, BadgeManager badgeManager)
        {
            _scoreManager = scoreManager;
            _badgeManager = badgeManager;
        }

        public void ResetSession()
        {
            _visitedZones.Clear();
            _completedCommunities.Clear();
            WelcomePavilionCompleted = false;
            FinaleTriggered = false;
        }

        public bool IsCommunityCompleted(string communityId) => _completedCommunities.Contains(communityId);
        public bool IsZoneVisited(string zoneId) => _visitedZones.Contains(zoneId);

        public void MarkZoneVisited(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId) || !_visitedZones.Add(zoneId)) return;
            _scoreManager?.RecordZoneDiscovered();
            OnZoneDiscovered?.Invoke(zoneId);
        }

        public void MarkChallengeCompleted(string communityId)
        {
            if (communityId == "ISIMG_SB")
            {
                if (!WelcomePavilionCompleted)
                {
                    WelcomePavilionCompleted = true;
                    _scoreManager?.RecordCommunityCompleted();
                    OnWelcomePavilionCompleted?.Invoke();
                }
                return;
            }

            if (_completedCommunities.Add(communityId))
            {
                _scoreManager?.RecordCommunityCompleted();
                _badgeManager?.UnlockForCommunity(communityId);
                OnCommunityCompleted?.Invoke(communityId, CompletedCommunityCount, TotalRequiredCommunities);

                if (CompletedCommunityCount >= TotalRequiredCommunities && !FinaleTriggered)
                {
                    FinaleTriggered = true;
                    _badgeManager?.UnlockForCommunity("ALL");
                    OnAllCommunitiesCompleted?.Invoke();
                }
            }
        }
    }
}
