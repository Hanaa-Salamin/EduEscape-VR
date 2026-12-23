using EduEscape.Api.Data;
using EduEscape.Api.Interfaces;
using EduEscape.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EduEscape.Api.Repositories;

// Design Pattern 1: Repository (Structural) - التنفيذ الوحيد الذي يتعامل مع AppDbContext.
public class QuestionRepository(AppDbContext db) : IQuestionRepository
{
    public Task<List<Question>> GetAllWithOptionsAsync() =>
        db.Questions.AsNoTracking().Include(q => q.Options).OrderBy(q => q.Id).ToListAsync();

    public Task<Question?> GetByIdWithOptionsAsync(int id) =>
        db.Questions.Include(q => q.Options).FirstOrDefaultAsync(q => q.Id == id);

    // SaveChanges في EF Core ينفَّذ داخل Transaction واحدة: السؤال + الخيارات + content_version
    public Task SaveChangesAsync() => db.SaveChangesAsync();
}
