using System.Collections.Generic;
using UnityEngine;
using IEEE.Noosphere.Core;

namespace IEEE.Noosphere.Quiz
{
    /// <summary>
    /// Optional ScriptableObject representation of a community question collection for Unity Inspector editing.
    /// </summary>
    [CreateAssetMenu(fileName = "QuestionBank", menuName = "IEEE Noosphere/Question Bank")]
    public class QuestionBankAsset : ScriptableObject
    {
        public string communityId;
        public string communityTitle;
        public string categoryType;
        public List<QuestionData> questions = new List<QuestionData>();
    }
}
