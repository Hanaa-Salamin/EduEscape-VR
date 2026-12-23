using System.ComponentModel.DataAnnotations;

namespace EduEscape.Api.DTOs;

public record ComponentResponseDto(int ComponentId, string Name, string Description, string Function);

public class UpdateComponentDto
{
    [Required] public string Description { get; set; } = "";
    [Required] public string Function { get; set; } = "";
}
