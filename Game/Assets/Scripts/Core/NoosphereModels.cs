using System;
using System.Collections.Generic;
using UnityEngine;

namespace IEEE.Noosphere.Core
{
    public enum GameState
    {
        Attract,
        Opening,
        Exploring,
        Quiz,
        Map,
        Paused,
        Settings,
        Badges,
        Finale,
        Results
    }

    public enum CommunityCategory
    {
        TechnicalChapter,
        AffinityGroup,
        StudentBranch
    }

    [Serializable]
    public class QuestionData
    {
        public string id;
        public string communityId;
        public string questionText;
        public string[] options;
        public int correctAnswerIndex;
        public string explanation;
        public string difficulty;
        public string hint;
        public string visualReference;
        public string sourceNote;
        public string validationStatus;
    }

    [Serializable]
    public class QuestionBankFile
    {
        public string communityId;
        public string communityTitle;
        public string categoryType;
        public List<QuestionData> questions = new List<QuestionData>();
    }

    [Serializable]
    public class CommunityDefinition
    {
        public string id;
        public string shortName;
        public string fullName;
        public CommunityCategory category;
        public string destinationName;
        public string summary;
        public string badgeId;
        public string badgeTitle;
        public Color accentColor;
    }

    [Serializable]
    public class BadgeDefinition
    {
        public string id;
        public string title;
        public string communityId;
        public string description;
        public bool isUnlocked;
        public Sprite icon;
    }

    [Serializable]
    public class ExhibitionConfig
    {
        public float inactivityTimeoutSeconds = 120f;
        public bool enableAutoInactivityReset = true;
        public int questionsPerStationVisit = 3;
        public int pointsPerCorrectAnswer = 100;
        public int firstTryBonusPoints = 50;
        public int explorationPointsPerZone = 50;
        public int communityCompletionPoints = 250;
        public int targetWidth = 1920;
        public int targetHeight = 1080;
        public bool fullscreen = true;
        public int defaultQualityPreset = 2;
        public string defaultLanguage = "en";
        public bool showDebugFps = false;
    }

    [Serializable]
    public class LocalizationEntry
    {
        public string key;
        public string value;
    }

    [Serializable]
    public class StudentBranchProfile
    {
        public string studentBranchName = "IEEE ISIMG Student Branch";
        public string foundingDate = "23 December 2023";
        public string eventName = "TSYP 14";
    }
}
