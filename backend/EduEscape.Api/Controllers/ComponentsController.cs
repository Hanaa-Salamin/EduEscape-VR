using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Route("api/v1/components")]
public class ComponentsController(IComponentService service) : ControllerBase
{
    // API-01 (Public)
    [HttpGet]
    public async Task<ActionResult<List<ComponentResponseDto>>> GetAll() => Ok(await service.GetAllAsync());

    // API-05 (Admin)
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ComponentResponseDto>> Update(int id, UpdateComponentDto dto) =>
        Ok(await service.UpdateAsync(id, dto));
}
