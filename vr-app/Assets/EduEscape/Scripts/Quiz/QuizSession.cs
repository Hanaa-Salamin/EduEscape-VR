using System;
using System.Collections.Generic;
using System.Linq;

namespace EduEscape
{
    /// <summary>One quiz attempt: the questions and the player's selections. It does not know the correct answers.</summary>
    public class QuizSession
    {
        private readonly Dictionary<int, int> _selected = new Dictionary<int, int>();   // questionId -> optionId

        public QuizSession(QuestionDto[] questions) => Questions = questions;

        public QuestionDto[] Questions { get; }
        public int AnsweredCount => _selected.Count;
        public bool IsComplete => _selected.Count == Questions.Length;

        public bool IsSelected(int questionId, int optionId) => _selected.TryGetValue(questionId, out var o) && o == optionId;
        public bool IsAnswered(int questionId) => _selected.ContainsKey(questionId);

        /// <summary>Selects one option; choosing again replaces the earlier choice. Unknown ids are ignored.</summary>
        public bool Select(int questionId, int optionId)
        {
            var question = Questions.FirstOrDefault(q => q.questionId == questionId);
            if (question == null || question.options.All(o => o.optionId != optionId)) return false;
            _selected[questionId] = optionId;
            return true;
        }

        public void Clear() => _selected.Clear();

        public EvaluateRequest BuildRequest()
        {
            if (!IsComplete) throw new InvalidOperationException("All questions must be answered first.");   // BR-09
            return new EvaluateRequest
            {
                answers = Questions.Select(q => new AnswerDto
                {
                    questionId = q.questionId,
                    optionId = _selected[q.questionId],
                    contentVersion = q.contentVersion
                }).ToArray()
            };
        }
    }
}
