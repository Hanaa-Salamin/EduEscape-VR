using EduEscape.Api.Models;
namespace EduEscape.Api.Interfaces;

// Design Pattern 1: Repository (Structural) - عقد الوصول للبيانات؛ الـ Services تعتمد عليه ولا تعرف EF Core أو MySQL.
public interface IAdminRepository
{
    Task<Admin?> GetByUsernameAsync(string username);
}
