using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.Quiz
{
    /// <summary>
    /// Loads external JSON question collections from StreamingAssets/QuestionBank/
    /// and manages session-wide non-repeating randomized question selection.
    /// </summary>
    public class QuestionDatabase : MonoBehaviour
    {
        [SerializeField] private List<QuestionBankAsset> fallbackAssets = new List<QuestionBankAsset>();

        private readonly Dictionary<string, QuestionBankFile> _banks = new Dictionary<string, QuestionBankFile>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, HashSet<string>> _usedIdsPerCommunity = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyDictionary<string, QuestionBankFile> Banks => _banks;

        public void LoadAllBanks()
        {
            _banks.Clear();
            _usedIdsPerCommunity.Clear();

            string dir = Path.Combine(Application.streamingAssetsPath, "QuestionBank");
            if (Directory.Exists(dir))
            {
                foreach (string file in Directory.GetFiles(dir, "*.json"))
                {
                    try
                    {
                        string json = File.ReadAllText(file);
                        var parsed = JsonUtility.FromJson<QuestionBankFile>(json);
                        if (parsed != null && !string.IsNullOrEmpty(parsed.communityId) && parsed.questions != null)
                        {
                            _banks[parsed.communityId] = parsed;
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[QuestionDatabase] Failed to parse {file}: {ex.Message}");
                    }
                }
            }

            // Merge ScriptableObject fallback if any bank wasn't loaded from JSON
            foreach (var asset in fallbackAssets)
            {
                if (asset == null || string.IsNullOrEmpty(asset.communityId)) continue;
                if (!_banks.ContainsKey(asset.communityId))
                {
                    _banks[asset.communityId] = new QuestionBankFile
                    {
                        communityId = asset.communityId,
                        communityTitle = asset.communityTitle,
                        categoryType = asset.categoryType,
                        questions = new List<QuestionData>(asset.questions)
                    };
                }
            }
        }

        public QuestionBankFile GetBank(string communityId)
        {
            if (string.IsNullOrEmpty(communityId)) return null;
            _banks.TryGetValue(communityId, out var bank);
            return bank;
        }

        public List<QuestionData> DrawQuestions(string communityId, int count)
        {
            var result = new List<QuestionData>();
            if (!_banks.TryGetValue(communityId, out var bank) || bank.questions == null || bank.questions.Count == 0)
                return result;

            if (!_usedIdsPerCommunity.TryGetValue(communityId, out var used))
            {
                used = new HashSet<string>();
                _usedIdsPerCommunity[communityId] = used;
            }

            // Prioritize unused questions first
            var unused = new List<QuestionData>();
            var alreadyUsed = new List<QuestionData>();
            foreach (var q in bank.questions)
            {
                if (used.Contains(q.id)) alreadyUsed.Add(q);
                else unused.Add(q);
            }

            Shuffle(unused);
            Shuffle(alreadyUsed);

            // Guarantee the verified founding date question appears in ISIMG_SB sessions
            if (communityId == "ISIMG_SB")
            {
                var required = unused.Find(q => q.id == "SB_01") ?? alreadyUsed.Find(q => q.id == "SB_01");
                if (required != null)
                {
                    result.Add(CloneWithShuffledOptions(required));
                    used.Add(required.id);
                    unused.Remove(required);
                    alreadyUsed.Remove(required);
                }
            }

            foreach (var q in unused)
            {
                if (result.Count >= count) break;
                result.Add(CloneWithShuffledOptions(q));
                used.Add(q.id);
            }

            if (result.Count < count)
            {
                // All questions seen once in this session; reset pool except current selection
                used.Clear();
                foreach (var q in result) used.Add(q.id);
                foreach (var q in alreadyUsed)
                {
                    if (result.Count >= count) break;
                    result.Add(CloneWithShuffledOptions(q));
                    used.Add(q.id);
                }
            }

            return result;
        }

        public void ResetSessionHistory()
        {
            _usedIdsPerCommunity.Clear();
        }

        private static QuestionData CloneWithShuffledOptions(QuestionData src)
        {
            if (src == null) return null;

            string[] clonedOptions = src.options != null ? (string[])src.options.Clone() : Array.Empty<string>();
            int newCorrectIdx = Mathf.Clamp(src.correctAnswerIndex, 0, Mathf.Max(0, clonedOptions.Length - 1));

            if (clonedOptions.Length > 1)
            {
                int[] order = new int[clonedOptions.Length];
                for (int i = 0; i < order.Length; i++) order[i] = i;

                for (int i = order.Length - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }

                int origCorrect = newCorrectIdx;
                string[] shuffled = new string[clonedOptions.Length];
                for (int i = 0; i < order.Length; i++)
                {
                    shuffled[i] = clonedOptions[order[i]];
                }
                clonedOptions = shuffled;
                newCorrectIdx = Array.IndexOf(order, origCorrect);
            }

            return new QuestionData
            {
                id = src.id,
                communityId = src.communityId,
                questionText = src.questionText,
                options = clonedOptions,
                correctAnswerIndex = newCorrectIdx,
                explanation = src.explanation,
                difficulty = src.difficulty,
                hint = src.hint,
                visualReference = src.visualReference,
                sourceNote = src.sourceNote,
                validationStatus = src.validationStatus
            };
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
