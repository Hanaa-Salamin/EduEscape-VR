using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;

namespace EduEscape.Api.Services;

// Design Pattern 2: Strategy (Behavioral) - هذا الـ Context: يفوّض قرار النجاح إلى IPassPolicy.
// Design Pattern 1: Repository - يقرأ الأسئلة عبر IQuestionRepository فقط.
public class QuizService(IQuestionRepository repo, IPassPolicy passPolicy) : IQuizService
{
    public async Task<EvaluateQuizResponseDto> EvaluateAsync(EvaluateQuizRequestDto request)
    {
        var questions = await repo.GetAllWithOptionsAsync();
        var answers = request.Answers;

        // 1) عدد الإجابات = عدد الأسئلة (5)
        if (answers.Count != questions.Count || answers.Any(a => a is null))
            throw new ValidationAppException("INVALID_ANSWER_COUNT", $"Exactly {questions.Count} answers are required.");

        // 2) كل إجابة لسؤال مختلف، وكل سؤال موجود
        if (answers.Select(a => a.QuestionId).Distinct().Count() != answers.Count)
            throw new ValidationAppException("DUPLICATE_QUESTION", "Each question must be answered exactly once.");

        var byId = questions.ToDictionary(q => q.Id);
        if (answers.Any(a => !byId.ContainsKey(a.QuestionId)))
            throw new ValidationAppException("UNKNOWN_QUESTION", "One or more questions do not exist.");

        // 3) Content Version (BR-22) -> 409
        if (answers.Any(a => byId[a.QuestionId].ContentVersion != a.ContentVersion))
            throw new ConflictAppException("QUIZ_CONTENT_CHANGED", "The quiz content has changed. Please reload the quiz.");

        // 4) الخيار يتبع السؤال + حساب النتيجة (BR-10)
        var score = 0;
        foreach (var answer in answers)
        {
            var option = byId[answer.QuestionId].Options.FirstOrDefault(o => o.Id == answer.OptionId)
                ?? throw new ValidationAppException("INVALID_OPTION", "A selected option does not belong to its question.");
            if (option.IsCorrect) score++;
        }

        // 5) لا يتم حفظ أي شيء ولا تسجيل الإجابات (NFR-11)
        return new EvaluateQuizResponseDto(score, questions.Count, passPolicy.IsPassed(score, questions.Count));
    }
}
