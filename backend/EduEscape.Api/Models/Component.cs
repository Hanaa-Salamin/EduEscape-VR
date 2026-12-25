namespace EduEscape.Api.Models;

public class Component
{
    public int Id { get; set; }                       // component_id
    public string Name { get; set; } = "";            // name VARCHAR(100) UQ
    public string Description { get; set; } = "";     // description TEXT
    public string Function { get; set; } = "";        // function_description TEXT

    public Question? Question { get; set; }           // One-to-One
}
