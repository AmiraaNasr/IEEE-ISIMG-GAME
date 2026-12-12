using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.Tests.PlayMode
{
    public class NoospherePlayModeTests
    {
        [UnityTest]
        public IEnumerator FullVisitorJourney_RunsCleanlyFromAttractToFinaleAndReset()
        {
            SceneManager.LoadScene("NoosphereMain");
            yield return null;
            yield return null;

            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            Assert.IsNotNull(bootstrap, "GameBootstrap missing in NoosphereMain");
            Assert.AreEqual(GameState.Attract, bootstrap.stateManager.CurrentState);
            Assert.IsTrue(bootstrap.uiManager.attractPanel.activeSelf, "Attract panel should be active initially");
            Assert.IsFalse(bootstrap.uiManager.hudPanel.activeSelf, "HUD panel should be hidden in Attract state");
            Assert.IsFalse(bootstrap.uiManager.quizPanel.activeSelf, "Quiz panel should be hidden in Attract state");
            Assert.IsFalse(bootstrap.uiManager.openingPanel.activeSelf, "Opening panel should be hidden in Attract state");

            // Simulate Opening -> Exploring
            bootstrap.uiManager.OnOpeningAccepted?.Invoke();
            yield return null;
            yield return new WaitForSeconds(0.15f);
            Assert.AreEqual(GameState.Exploring, bootstrap.stateManager.CurrentState);
            Assert.IsTrue(bootstrap.uiManager.hudPanel.activeSelf);
            Assert.GreaterOrEqual(bootstrap.playerController.transform.position.y, -0.05f, "Player fell through plaza floor!");
            Assert.LessOrEqual(bootstrap.playerController.transform.position.y, 0.5f, "Player is floating abnormally high!");

            // Verify all 6 communities + Welcome Pavilion stations are registered and reachable
            string[] allIds = { "ISIMG_SB", "CIS", "CS", "RAS", "IAS", "WIE", "SIGHT" };
            foreach (string id in allIds)
            {
                var binding = bootstrap.destinationManager.bindings.Find(b => b.id == id);
                Assert.IsNotNull(binding, $"Missing station binding for {id}");
                Assert.IsNotNull(binding.station, $"Missing DestinationStation component for {id}");

                // Interact with station
                binding.station.Interact();
                yield return null;
                Assert.AreEqual(GameState.Quiz, bootstrap.stateManager.CurrentState, $"Station {id} failed to open Quiz");

                // Begin questions
                bootstrap.quizManager.BeginQuestions();
                yield return null;

                // Answer each question: test wrong answer once on first question of CIS, then answer correctly
                int safety = 0;
                while (!bootstrap.quizManager.IsSessionFinished && safety < 12)
                {
                    safety++;
                    var q = bootstrap.quizManager.CurrentQuestion;
                    Assert.IsNotNull(q);

                    if (id == "CIS" && bootstrap.quizManager.CurrentQuestionNumber == 1)
                    {
                        int wrongIdx = (q.correctAnswerIndex + 1) % 4;
                        bootstrap.quizManager.SubmitAnswer(wrongIdx);
                        yield return null;
                        Assert.IsTrue(bootstrap.uiManager.quizFeedbackBox.activeSelf, "Wrong feedback box did not appear");
                    }

                    bootstrap.quizManager.SubmitAnswer(q.correctAnswerIndex);
                    yield return null;
                    bootstrap.quizManager.AdvanceAfterCorrectAnswer();
                    yield return null;
                }

                Assert.IsTrue(bootstrap.quizManager.IsSessionFinished, $"Quiz for {id} did not finish");
            }

            // Wait one frame for Finale trigger
            yield return null;
            Assert.AreEqual(6, bootstrap.progressionManager.CompletedCommunityCount);
            Assert.IsTrue(bootstrap.progressionManager.WelcomePavilionCompleted);
            Assert.AreEqual(7, bootstrap.badgeManager.UnlockedCount);
            Assert.Greater(bootstrap.scoreManager.TotalScore, 2000);
            Assert.AreEqual(GameState.Finale, bootstrap.stateManager.CurrentState);

            // Reset cleanly back to Attract
            bootstrap.ResetToAttractMode();
            yield return null;
            Assert.AreEqual(GameState.Attract, bootstrap.stateManager.CurrentState);
            Assert.AreEqual(0, bootstrap.scoreManager.TotalScore);
            Assert.AreEqual(0, bootstrap.progressionManager.CompletedCommunityCount);
            Assert.AreEqual(0, bootstrap.badgeManager.UnlockedCount);
        }
    }
}
