namespace EduEscape.Api.Models;

public class Question
{
    public int Id { get; set; }                       // question_id
    public int ComponentId { get; set; }              // component_id FK, UQ
    public string QuestionText { get; set; } = "";    // question_text TEXT
    public int ContentVersion { get; set; } = 1;      // content_version INT default 1

    public Component? Component { get; set; }
    public List<Option> Options { get; set; } = new(); // One-to-Many (exactly 4)
}
