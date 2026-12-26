using System.ComponentModel.DataAnnotations;

namespace EduEscape.Api.DTOs;

public record ComponentResponseDto(int ComponentId, string Name, string Description, string Function);

public class UpdateComponentDto
{
    [Required, MaxLength(2000)] public string Description { get; set; } = "";
    [Required, MaxLength(2000)] public string Function { get; set; } = "";
}
