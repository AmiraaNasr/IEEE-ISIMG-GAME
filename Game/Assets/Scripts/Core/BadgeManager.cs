using System;
using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    /// <summary>
    /// Manages the 7 interactive game achievement badges.
    /// Explicitly represents game achievements only (not official IEEE awards).
    /// </summary>
    public class BadgeManager : MonoBehaviour
    {
        private readonly List<BadgeDefinition> _badges = new List<BadgeDefinition>();
        public IReadOnlyList<BadgeDefinition> Badges => _badges;

        public event Action<BadgeDefinition> OnBadgeUnlocked;

        public void InitializeDefaults(Dictionary<string, Sprite> iconsByCommunityId = null)
        {
            _badges.Clear();
            AddBadge("BADGE_CIS", "AI Explorer", "CIS", "Completed the CIS Computational Intelligence challenge.", iconsByCommunityId);
            AddBadge("BADGE_CS", "Digital Thinker", "CS", "Completed the CS Computer Society challenge.", iconsByCommunityId);
            AddBadge("BADGE_RAS", "Robotics Pioneer", "RAS", "Completed the RAS Robotics & Automation challenge.", iconsByCommunityId);
            AddBadge("BADGE_IAS", "Industry Innovator", "IAS", "Completed the IAS Industry Applications challenge.", iconsByCommunityId);
            AddBadge("BADGE_WIE", "Engineering Leader", "WIE", "Completed the WIE Women in Engineering Affinity Group challenge.", iconsByCommunityId);
            AddBadge("BADGE_SIGHT", "Humanitarian Innovator", "SIGHT", "Completed the SIGHT Humanitarian Technology Affinity Group challenge.", iconsByCommunityId);
            AddBadge("BADGE_NOOSPHERE", "Noosphere Explorer", "ALL", "Connected all 6 IEEE ISIMG communities and awakened The Knowledge Core.", iconsByCommunityId);
        }

        private void AddBadge(string id, string title, string communityId, string desc, Dictionary<string, Sprite> icons)
        {
            Sprite icon = null;
            if (icons != null) icons.TryGetValue(communityId, out icon);
            _badges.Add(new BadgeDefinition
            {
                id = id,
                title = title,
                communityId = communityId,
                description = desc,
                isUnlocked = false,
                icon = icon
            });
        }

        public void UnlockForCommunity(string communityId)
        {
            foreach (var badge in _badges)
            {
                if (badge.communityId == communityId && !badge.isUnlocked)
                {
                    badge.isUnlocked = true;
                    OnBadgeUnlocked?.Invoke(badge);
                }
            }
        }

        public int UnlockedCount
        {
            get
            {
                int count = 0;
                foreach (var b in _badges) if (b.isUnlocked) count++;
                return count;
            }
        }

        public void ResetSession()
        {
            foreach (var badge in _badges) badge.isUnlocked = false;
        }
    }
}
