using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;

namespace EduEscape.Api.Services;

public class ComponentService(IComponentRepository repo) : IComponentService
{
    public async Task<List<ComponentResponseDto>> GetAllAsync() =>
        (await repo.GetAllAsync()).Select(ToDto).ToList();

    public async Task<ComponentResponseDto> UpdateAsync(int id, UpdateComponentDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Description) || string.IsNullOrWhiteSpace(dto.Function))
            throw new ValidationAppException("EMPTY_FIELDS", "Description and function cannot be empty.");

        var component = await repo.GetByIdAsync(id)
            ?? throw new NotFoundException($"Component {id} was not found.");

        component.Description = dto.Description.Trim();
        component.Function = dto.Function.Trim();
        await repo.SaveChangesAsync();
        return ToDto(component);
    }

    private static ComponentResponseDto ToDto(Component c) => new(c.Id, c.Name, c.Description, c.Function);
}
