using System;
using System.Collections.Generic;
using UnityEngine;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.World
{
    /// <summary>
    /// Registry for the 6 IEEE ISIMG communities, Student Branch Welcome Pavilion, and fast-travel spawn points.
    /// </summary>
    public class DestinationManager : MonoBehaviour
    {
        [Serializable]
        public class DestinationBinding
        {
            public string id;
            public Transform fastTravelPoint;
            public DestinationStation station;
        }

        public List<DestinationBinding> bindings = new List<DestinationBinding>();

        private readonly Dictionary<string, CommunityDefinition> _communities = new Dictionary<string, CommunityDefinition>(StringComparer.OrdinalIgnoreCase);
        public IReadOnlyDictionary<string, CommunityDefinition> Communities => _communities;
        public List<CommunityDefinition> OrderedCommunities { get; } = new List<CommunityDefinition>();
        public CommunityDefinition WelcomePavilionDef { get; private set; }

        public void InitializeDefaults()
        {
            _communities.Clear();
            OrderedCommunities.Clear();

            AddCommunity(new CommunityDefinition
            {
                id = "CIS",
                shortName = "CIS",
                fullName = "Computational Intelligence Society",
                category = CommunityCategory.TechnicalChapter,
                destinationName = "CIS Island",
                summary = "Explores Artificial Intelligence, Machine Learning, Neural Networks, Optimization, and Intelligent Systems.",
                badgeId = "BADGE_CIS",
                badgeTitle = "AI Explorer",
                accentColor = new Color(0.149f, 0.706f, 0.890f)
            });

            AddCommunity(new CommunityDefinition
            {
                id = "CS",
                shortName = "CS",
                fullName = "Computer Society",
                category = CommunityCategory.TechnicalChapter,
                destinationName = "CS Digital City",
                summary = "Covers Software Engineering, Algorithms, Cybersecurity, Databases, Cloud Systems, and Digital Networks.",
                badgeId = "BADGE_CS",
                badgeTitle = "Digital Thinker",
                accentColor = new Color(0.976f, 0.639f, 0.110f)
            });

            AddCommunity(new CommunityDefinition
            {
                id = "RAS",
                shortName = "RAS",
                fullName = "Robotics and Automation Society",
                category = CommunityCategory.TechnicalChapter,
                destinationName = "RAS Robotics Laboratory",
                summary = "Focuses on Autonomous Robots, Sensors, Actuators, Control Systems, Feedback Loops, and Automation.",
                badgeId = "BADGE_RAS",
                badgeTitle = "Robotics Pioneer",
                accentColor = new Color(0.325f, 0.220f, 0.302f)
            });

            AddCommunity(new CommunityDefinition
            {
                id = "IAS",
                shortName = "IAS",
                fullName = "Industry Applications Society",
                category = CommunityCategory.TechnicalChapter,
                destinationName = "IAS Smart Industry",
                summary = "Connects Engineering to Smart Factories, PLCs, Predictive Maintenance, Digital Twins, and Energy Optimization.",
                badgeId = "BADGE_IAS",
                badgeTitle = "Industry Innovator",
                accentColor = new Color(0.0f, 0.604f, 0.267f)
            });

            AddCommunity(new CommunityDefinition
            {
                id = "WIE",
                shortName = "WIE",
                fullName = "Women in Engineering",
                category = CommunityCategory.AffinityGroup,
                destinationName = "WIE Innovation Garden",
                summary = "An IEEE Affinity Group inspiring and supporting women in STEM through mentorship, leadership, and inclusive innovation.",
                badgeId = "BADGE_WIE",
                badgeTitle = "Engineering Leader",
                accentColor = new Color(0.475f, 0.212f, 0.557f)
            });

            AddCommunity(new CommunityDefinition
            {
                id = "SIGHT",
                shortName = "SIGHT",
                fullName = "Special Interest Group on Humanitarian Technology",
                category = CommunityCategory.AffinityGroup,
                destinationName = "SIGHT Humanitarian City",
                summary = "An IEEE Affinity Group applying sustainable, accessible technology to solve real-world community and humanitarian challenges.",
                badgeId = "BADGE_SIGHT",
                badgeTitle = "Humanitarian Innovator",
                accentColor = new Color(1f, 1f, 1f)
            });

            WelcomePavilionDef = new CommunityDefinition
            {
                id = "ISIMG_SB",
                shortName = "IEEE ISIMG SB",
                fullName = "IEEE ISIMG Student Branch",
                category = CommunityCategory.StudentBranch,
                destinationName = "Welcome Pavilion",
                summary = "Founded on 23 December 2023. Unites 4 Technical Chapters (CIS, CS, RAS, IAS) and 2 Affinity Groups (WIE, SIGHT).",
                badgeId = "",
                badgeTitle = "",
                accentColor = new Color(0f, 0.62f, 0.96f)
            };
            _communities[WelcomePavilionDef.id] = WelcomePavilionDef;
        }

        private void AddCommunity(CommunityDefinition def)
        {
            _communities[def.id] = def;
            OrderedCommunities.Add(def);
        }

        public CommunityDefinition GetCommunity(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            _communities.TryGetValue(id, out var def);
            return def;
        }

        public Transform GetFastTravelPoint(string id)
        {
            foreach (var b in bindings)
            {
                if (b.id == id) return b.fastTravelPoint;
            }
            return null;
        }

        public void ResetStationsVisuals()
        {
            foreach (var b in bindings)
            {
                if (b.station != null) b.station.SetCompleted(false);
            }
        }

        public void MarkStationCompleted(string id)
        {
            foreach (var b in bindings)
            {
                if (b.id == id && b.station != null) b.station.SetCompleted(true);
            }
        }
    }
}
