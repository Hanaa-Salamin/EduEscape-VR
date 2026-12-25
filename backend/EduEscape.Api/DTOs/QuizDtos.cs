using System.ComponentModel.DataAnnotations;

namespace EduEscape.Api.DTOs;

public class AnswerDto
{
    public int QuestionId { get; set; }
    public int OptionId { get; set; }
    public int ContentVersion { get; set; }
}

public class EvaluateQuizRequestDto
{
    [Required] public List<AnswerDto> Answers { get; set; } = new();
}

public record EvaluateQuizResponseDto(int Score, int TotalQuestions, bool Passed);
