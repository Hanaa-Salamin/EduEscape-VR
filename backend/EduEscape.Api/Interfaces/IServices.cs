using EduEscape.Api.DTOs;
using EduEscape.Api.Models;

namespace EduEscape.Api.Interfaces;

public interface IComponentService
{
    Task<List<ComponentResponseDto>> GetAllAsync();
    Task<ComponentResponseDto> UpdateAsync(int id, UpdateComponentDto dto);
}

public interface IQuestionService
{
    Task<List<QuestionResponseDto>> GetPlayerQuestionsAsync();
    Task<List<AdminQuestionResponseDto>> GetAdminQuestionsAsync();
    Task<UpdateQuestionResponseDto> UpdateAsync(int id, UpdateQuestionDto dto);
}

public interface IQuizService
{
    Task<EvaluateQuizResponseDto> EvaluateAsync(EvaluateQuizRequestDto request);
}

public interface IAuthService
{
    Task<LoginResponseDto> LoginAsync(AdminLoginDto dto);
}

public interface IJwtTokenService
{
    (string Token, int ExpiresInSeconds) Generate(Admin admin);
}

/// <summary>Strategy: قاعدة النجاح في الاختبار (BR-12) قابلة للتبديل بدون لمس QuizService.</summary>
public interface IPassPolicy
{
    bool IsPassed(int score, int totalQuestions);
}
