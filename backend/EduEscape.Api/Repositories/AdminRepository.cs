using EduEscape.Api.Data;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EduEscape.Api.Repositories;

// Design Pattern 1: Repository (Structural) - التنفيذ الوحيد الذي يتعامل مع AppDbContext.
public class AdminRepository(AppDbContext db) : IAdminRepository
{
    public Task<Admin?> GetByUsernameAsync(string username) =>
        db.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.Username == username);
}
