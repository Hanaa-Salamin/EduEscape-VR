using EduEscape.Api.DTOs;
using EduEscape.Api.Exceptions;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using EduEscape.Api.Services;
using Moq;

namespace EduEscape.Api.Tests.Unit;

/// <summary>Editing a device without a database (the repository is mocked).</summary>
public class ComponentServiceTests
{
    private readonly Component _router = new() { Id = 1, Name = "Router", Description = "Old", Function = "Old" };
    private readonly Mock<IComponentRepository> _repo = new();
    private readonly ComponentService _service;

    public ComponentServiceTests()
    {
        _repo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(_router);
        _service = new ComponentService(_repo.Object);
    }

    private static UpdateComponentDto Dto(string description, string function) => new() { Description = description, Function = function };

    [Fact]
    public async Task Valid_update_is_trimmed_and_saved_and_the_name_stays()
    {
        var result = await _service.UpdateAsync(1, Dto(" New text ", " New use "));
        Assert.Equal(new ComponentResponseDto(1, "Router", "New text", "New use"), result);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Theory]
    [InlineData("", "x")]
    [InlineData("x", "   ")]
    public async Task Empty_text_is_rejected_and_nothing_is_saved(string description, string function)
    {
        var ex = await Assert.ThrowsAsync<ValidationAppException>(() => _service.UpdateAsync(1, Dto(description, function)));
        Assert.Equal("EMPTY_FIELDS", ex.Code);
        Assert.Equal("Old", _router.Description);
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Unknown_component_is_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(2, Dto("x", "x")));
        _repo.Verify(r => r.SaveChangesAsync(), Times.Never);
    }
}
