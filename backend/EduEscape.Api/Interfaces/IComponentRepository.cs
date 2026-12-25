using EduEscape.Api.Models;
namespace EduEscape.Api.Interfaces;

// Design Pattern 1: Repository (Structural) - عقد الوصول للبيانات؛ الـ Services تعتمد عليه ولا تعرف EF Core أو MySQL.
public interface IComponentRepository
{
    Task<List<Component>> GetAllAsync();
    Task<Component?> GetByIdAsync(int id);
    Task SaveChangesAsync();
}
///
/// 
/// 
/// 
/// 
/// 
/// 