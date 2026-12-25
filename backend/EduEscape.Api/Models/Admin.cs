namespace EduEscape.Api.Models;

public class Admin
{
    public int Id { get; set; }                       // admin_id
    public string Username { get; set; } = "";        // username VARCHAR(50) UQ
    public string PasswordHash { get; set; } = "";    // password_hash VARCHAR(255)
}
