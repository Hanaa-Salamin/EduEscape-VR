using EduEscape.Api.Data;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EduEscape.Api.Repositories;

// Design Pattern 1: Repository (Structural) - التنفيذ الوحيد الذي يتعامل مع AppDbContext.
public class ComponentRepository(AppDbContext db) : IComponentRepository
{
    public Task<List<Component>> GetAllAsync() =>
        db.Components.AsNoTracking().OrderBy(c => c.Id).ToListAsync();

    public Task<Component?> GetByIdAsync(int id) =>
        db.Components.FirstOrDefaultAsync(c => c.Id == id);

    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
