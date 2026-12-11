using BugTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BugTracker.Data;

public class AppDbContext : DbContext
{
    // Конструктор контекста: принимает параметры подключения (PostgreSQL) из DI и передаёт их базовому DbContext; без этого контекст не знает, к какой БД идти.
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<ProjectMembership> ProjectMemberships => Set<ProjectMembership>();
    public DbSet<Bug> Bugs => Set<Bug>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<CodeChange> CodeChanges => Set<CodeChange>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<FixVerification> FixVerifications => Set<FixVerification>();
    public DbSet<HistoryEntry> HistoryEntries => Set<HistoryEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // Строит модель БД: автоматически подключает все классы конфигураций сущностей из сборки, чтобы не регистрировать каждую вручную.
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}