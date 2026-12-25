using System.Linq;

namespace EduEscape
{
    /// <summary>Checks replies against the SRS before the game uses them (BR-02, BR-07, BR-08, BR-12).</summary>
    public static class ResponseValidator
    {
        public const int DeviceCount = 5;
        public const int OptionCount = 4;

        public static bool IsValid(ComponentDto[] components) =>
            components != null && components.Length == DeviceCount
            && components.All(c => c != null && HasText(c.name, c.description, c.function))
            && components.Select(c => c.name).Distinct().Count() == DeviceCount;

        public static bool IsValid(QuestionDto[] questions) =>
            questions != null && questions.Length == DeviceCount
            && questions.All(q => q != null && HasText(q.questionText)
                && q.options != null && q.options.Length == OptionCount
                && q.options.All(o => o != null && HasText(o.text))
                && q.options.Select(o => o.optionId).Distinct().Count() == OptionCount)
            && questions.Select(q => q.questionId).Distinct().Count() == DeviceCount;

        /// <summary>"passed" must agree with the score, so a damaged reply can never open the door.</summary>
        public static bool IsValid(EvaluateResponse result, int answered) =>
            result != null && answered > 0 && result.totalQuestions == answered
            && result.score >= 0 && result.score <= answered
            && result.passed == (result.score == answered);

        private static bool HasText(params string[] values) => values.All(v => !string.IsNullOrWhiteSpace(v));
    }
}
