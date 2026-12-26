using EduEscape.Api.Documentation;
using EduEscape.Api.DTOs;
using EduEscape.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduEscape.Api.Controllers;

[ApiController]
[Produces("application/json")]
[Route("api/v1/components")]
public class ComponentsController(IComponentService service) : ControllerBase
{
    // API-01 (Public)
    /// <summary>API-01: the five networking devices</summary>
    /// <response code="200">Name, description and function of each device</response>
    [HttpGet]
    [ProducesResponseType(200)]

    public async Task<ActionResult<List<ComponentResponseDto>>> GetAll() => Ok(await service.GetAllAsync());

    // API-05 (Admin)
    /// <summary>API-05: change the description and function of a device</summary>
    /// <remarks>Devices cannot be added or deleted (BR-20). The game shows the new text without a rebuild.</remarks>
    /// <response code="200">The saved device</response>
    /// <response code="400">Empty or longer than 2000 characters</response>
    /// <response code="404">No device has this id: NOT_FOUND</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType<ErrorResponse>(400)]
    [ProducesResponseType<ErrorResponse>(404)]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ComponentResponseDto>> Update(int id, UpdateComponentDto dto) =>
        Ok(await service.UpdateAsync(id, dto));
}
