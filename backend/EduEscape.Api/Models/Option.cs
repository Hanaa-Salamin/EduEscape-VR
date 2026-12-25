namespace EduEscape.Api.Models;

public class Option
{
    public int Id { get; set; }                       // option_id
    public int QuestionId { get; set; }               // question_id FK
    public string OptionText { get; set; } = "";      // option_text TEXT
    public bool IsCorrect { get; set; }               // is_correct BOOLEAN

    public Question? Question { get; set; }
}
