using EduEscape.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EduEscape.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Component> Components => Set<Component>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Option> Options => Set<Option>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Admin>(e =>
        {
            e.ToTable("Admins");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("admin_id");
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(50).IsRequired();
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
            e.HasIndex(x => x.Username).IsUnique();
        });

        b.Entity<Component>(e =>
        {
            e.ToTable("Components");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("component_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasColumnName("description").HasColumnType("text").IsRequired();
            e.Property(x => x.Function).HasColumnName("function_description").HasColumnType("text").IsRequired();
            e.HasIndex(x => x.Name).IsUnique();
        });

        b.Entity<Question>(e =>
        {
            e.ToTable("Questions");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("question_id");
            e.Property(x => x.ComponentId).HasColumnName("component_id");
            e.Property(x => x.QuestionText).HasColumnName("question_text").HasColumnType("text").IsRequired();
            e.Property(x => x.ContentVersion).HasColumnName("content_version").HasDefaultValue(1);

            // Components 1 — 1 Questions  (يُنشئ Unique Index على component_id تلقائياً)
            e.HasOne(x => x.Component)
             .WithOne(c => c.Question)
             .HasForeignKey<Question>(x => x.ComponentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Option>(e =>
        {
            e.ToTable("Options");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("option_id");
            e.Property(x => x.QuestionId).HasColumnName("question_id");
            e.Property(x => x.OptionText).HasColumnName("option_text").HasColumnType("text").IsRequired();
            e.Property(x => x.IsCorrect).HasColumnName("is_correct");

            // Questions 1 — 4 Options
            e.HasOne(x => x.Question)
             .WithMany(q => q.Options)
             .HasForeignKey(x => x.QuestionId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
