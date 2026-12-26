using System.ComponentModel.DataAnnotations;

namespace EduEscape.Api.DTOs;

// ---- للّاعب: بدون isCorrect نهائياً ----
public record OptionResponseDto(int OptionId, string Text);
public record QuestionResponseDto(int QuestionId, int ComponentId, int ContentVersion,
                                  string QuestionText, List<OptionResponseDto> Options);

// ---- للـ Admin: مع isCorrect ----
public record AdminOptionResponseDto(int OptionId, string Text, bool IsCorrect);
public record AdminQuestionResponseDto(int QuestionId, int ComponentId, int ContentVersion,
                                       string QuestionText, List<AdminOptionResponseDto> Options);

public class UpdateOptionDto
{
    public int OptionId { get; set; }
    [Required, MaxLength(500)] public string Text { get; set; } = "";
    public bool IsCorrect { get; set; }
}

public class UpdateQuestionDto
{
    [Required, MaxLength(1000)] public string QuestionText { get; set; } = "";
    [Required] public List<UpdateOptionDto> Options { get; set; } = new();
}

public record UpdateQuestionResponseDto(int QuestionId, int ContentVersion, string Message);
