using System.Text.Json;

namespace EduEscape.Api.Tests.Integration;

[Collection("api")]
public class DocumentationTests(ApiFixture api)
{
    [Fact]
    public async Task Swagger_lists_all_seven_endpoints_and_marks_the_admin_ones()
    {
        var json = JsonDocument.Parse(await api.Player().GetStringAsync("/swagger/v1/swagger.json"));
        var operations = json.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject().Select(o => (Name: $"{o.Name} {path.Name}", o.Value))).ToList();

        Assert.Equal(7, operations.Count);
        Assert.All(operations, o => Assert.False(string.IsNullOrEmpty(o.Value.GetProperty("summary").GetString())));
        Assert.Equal(
            ["get /api/v1/admin/questions", "put /api/v1/components/{id}", "put /api/v1/questions/{id}"],
            operations.Where(o => o.Value.TryGetProperty("security", out _)).Select(o => o.Name).Order());
        Assert.All(operations.Where(o => o.Value.TryGetProperty("security", out _)),
            o => Assert.True(o.Value.GetProperty("responses").TryGetProperty("401", out _)));
    }

    [Fact]
    public async Task Replies_have_security_headers()
    {
        var reply = await api.Player().GetAsync("/api/v1/components");
        Assert.Equal("nosniff", reply.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", reply.Headers.GetValues("X-Frame-Options").Single());
    }
}
