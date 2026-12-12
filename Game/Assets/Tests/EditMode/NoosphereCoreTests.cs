using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using IEEE.Noosphere.Core;
using IEEE.Noosphere.Quiz;
using IEEE.Noosphere.World;

namespace IEEE.Noosphere.Tests
{
    public class NoosphereCoreTests
    {
        [Test]
        public void QuestionBank_LoadsAllSevenCollections_WithMinimumCountsAndValidIndices()
        {
            var go = new GameObject("TestQuestionDB");
            try
            {
                var db = go.AddComponent<QuestionDatabase>();
                db.LoadAllBanks();

                string[] communities = { "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT" };
                foreach (string id in communities)
                {
                    var bank = db.GetBank(id);
                    Assert.IsNotNull(bank, $"Missing question bank for {id}");
                    Assert.GreaterOrEqual(bank.questions.Count, 8, $"Expected >= 8 questions for {id}");
                    ValidateQuestions(bank.questions, id);
                }

                var sbBank = db.GetBank("ISIMG_SB");
                Assert.IsNotNull(sbBank, "Missing ISIMG_SB bank");
                Assert.GreaterOrEqual(sbBank.questions.Count, 5, "Expected >= 5 general SB questions");
                ValidateQuestions(sbBank.questions, "ISIMG_SB");

                bool hasFoundingDateQuestion = sbBank.questions.Exists(q =>
                    q.questionText.Contains("established") &&
                    q.options != null &&
                    q.correctAnswerIndex >= 0 &&
                    q.correctAnswerIndex < q.options.Length &&
                    q.options[q.correctAnswerIndex].Contains("23 December 2023"));
                Assert.IsTrue(hasFoundingDateQuestion, "Required founding date (23 December 2023) question missing or invalid.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void ValidateQuestions(List<QuestionData> questions, string expectedCommunity)
        {
            var ids = new HashSet<string>();
            foreach (var q in questions)
            {
                Assert.IsFalse(string.IsNullOrEmpty(q.id), "Question id missing");
                Assert.IsTrue(ids.Add(q.id), $"Duplicate question id {q.id}");
                Assert.AreEqual(expectedCommunity, q.communityId, $"Mismatched communityId on {q.id}");
                Assert.IsNotNull(q.options, $"Options null on {q.id}");
                Assert.AreEqual(4, q.options.Length, $"Expected 4 options on {q.id}");
                Assert.GreaterOrEqual(q.correctAnswerIndex, 0, $"Invalid index on {q.id}");
                Assert.Less(q.correctAnswerIndex, 4, $"Invalid index on {q.id}");
                Assert.IsFalse(string.IsNullOrEmpty(q.explanation), $"Missing explanation on {q.id}");
            }
        }

        [Test]
        public void QuestionDatabase_DrawQuestions_AvoidsDuplicatesInSession()
        {
            var go = new GameObject("TestDrawDB");
            try
            {
                var db = go.AddComponent<QuestionDatabase>();
                db.LoadAllBanks();

                var draw1 = db.DrawQuestions("CIS", 3);
                var draw2 = db.DrawQuestions("CIS", 3);
                Assert.AreEqual(3, draw1.Count);
                Assert.AreEqual(3, draw2.Count);

                var seen = new HashSet<string>();
                foreach (var q in draw1) Assert.IsTrue(seen.Add(q.id));
                foreach (var q in draw2) Assert.IsTrue(seen.Add(q.id), "Repeated question across consecutive visits!");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void OrganizationStructure_DistinguishesTechnicalChaptersAndAffinityGroups()
        {
            var go = new GameObject("TestDestinations");
            try
            {
                var dm = go.AddComponent<DestinationManager>();
                dm.InitializeDefaults();

                Assert.AreEqual(6, dm.OrderedCommunities.Count);
                Assert.AreEqual(CommunityCategory.TechnicalChapter, dm.GetCommunity("CIS").category);
                Assert.AreEqual(CommunityCategory.TechnicalChapter, dm.GetCommunity("CS").category);
                Assert.AreEqual(CommunityCategory.TechnicalChapter, dm.GetCommunity("RAS").category);
                Assert.AreEqual(CommunityCategory.TechnicalChapter, dm.GetCommunity("IAS").category);
                Assert.AreEqual(CommunityCategory.AffinityGroup, dm.GetCommunity("WIE").category);
                Assert.AreEqual(CommunityCategory.AffinityGroup, dm.GetCommunity("SIGHT").category);
                Assert.IsTrue(dm.GetCommunity("ISIMG_SB").summary.Contains("23 December 2023"));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ProgressionScoreAndBadges_UnlockAllSevenAndTriggerFinaleAtSix()
        {
            var go = new GameObject("TestProgression");
            try
            {
                var score = go.AddComponent<ScoreManager>();
                var badges = go.AddComponent<BadgeManager>();
                var prog = go.AddComponent<ProgressionManager>();

                score.Configure(new ExhibitionConfig());
                badges.InitializeDefaults();
                prog.Bind(score, badges);

                bool finaleFired = false;
                prog.OnAllCommunitiesCompleted += () => finaleFired = true;

                score.RecordAnswer(true, true); // 150
                Assert.AreEqual(150, score.TotalScore);

                string[] six = { "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT" };
                foreach (string id in six)
                {
                    prog.MarkChallengeCompleted(id);
                }

                Assert.IsTrue(finaleFired, "Finale should fire after all 6 communities complete");
                Assert.AreEqual(6, prog.CompletedCommunityCount);
                Assert.AreEqual(100f, prog.CompletionPercentage, 0.01f);
                Assert.AreEqual(7, badges.UnlockedCount, "All 7 badges should unlock");

                // Session reset clears transient state cleanly
                prog.ResetSession();
                score.ResetSession();
                badges.ResetSession();
                Assert.AreEqual(0, score.TotalScore);
                Assert.AreEqual(0, prog.CompletedCommunityCount);
                Assert.AreEqual(0, badges.UnlockedCount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Localization_LoadsEnglishWithCoreKeys()
        {
            var go = new GameObject("TestLoc");
            try
            {
                var loc = go.AddComponent<LocalizationManager>();
                loc.LoadLanguage("en");

                Assert.IsTrue(loc.HasKey("game_title"));
                Assert.IsTrue(loc.HasKey("game_tagline"));
                Assert.IsTrue(loc.HasKey("core_message"));
                Assert.IsTrue(loc.HasKey("org_founded_label"));
                Assert.IsTrue(loc.Get("org_founded_label").Contains("23 December 2023"));
                Assert.IsTrue(loc.Get("core_message").Contains("Different disciplines. One connected community. One shared future."));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void QuestionDatabase_DrawQuestions_RandomizesOptionsAndPreservesCorrectAnswer()
        {
            var go = new GameObject("TestShuffleDB");
            try
            {
                var db = go.AddComponent<QuestionDatabase>();
                db.LoadAllBanks();

                var bank = db.GetBank("CIS");
                var originalById = new Dictionary<string, string>();
                foreach (var q in bank.questions)
                    originalById[q.id] = q.options[q.correctAnswerIndex];

                var seenIndices = new HashSet<int>();
                for (int round = 0; round < 12; round++)
                {
                    db.ResetSessionHistory();
                    var drawn = db.DrawQuestions("CIS", 5);
                    foreach (var q in drawn)
                    {
                        Assert.IsNotNull(q.options);
                        Assert.AreEqual(4, q.options.Length);
                        Assert.GreaterOrEqual(q.correctAnswerIndex, 0);
                        Assert.Less(q.correctAnswerIndex, 4);
                        Assert.AreEqual(originalById[q.id], q.options[q.correctAnswerIndex], $"Correct answer text shifted for {q.id}");
                        seenIndices.Add(q.correctAnswerIndex);
                    }
                }
                Assert.Greater(seenIndices.Count, 1, "Options should shuffle across multiple indices, not stay fixed at index 0.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void OfficialLogoFiles_ExistInBrandingFolder()
        {
            string logoDir = Path.Combine(Application.dataPath, "Branding", "OfficialLogo");
            Assert.IsTrue(Directory.Exists(logoDir), "Assets/Branding/OfficialLogo directory missing");
            Assert.IsTrue(File.Exists(Path.Combine(logoDir, "sb logo.png")), "Official white logo missing");
            Assert.IsTrue(File.Exists(Path.Combine(logoDir, "BLEU IEEE.png")), "Official IEEE blue logo missing");
        }
    }
}
