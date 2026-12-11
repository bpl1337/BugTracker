using BugTracker.Domain.Enums;
using BugTracker.Domain.Exceptions;

namespace BugTracker.Domain.Entities;
public abstract class ProjectMembership
{
    public Guid Id { get; private set; }
    public bool IsActive { get; private set; } = true;
    
    public Guid UserId { get; private set; }
    public User User { get; private set; } = null!;

    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;

    // Привязывает участника к пользователю и проекту и делает активным; вызывается при добавлении в проект и при создании проекта.
    internal void Join(User user, Project project)
    {
        User = user;
        UserId = user.Id;
        Project = project;
        ProjectId = project.Id;
        IsActive = true;
    }

    // Возвращает ранее деактивированного участника в проект, сохраняя его историю; нужен при повторном добавлении.
    internal void Activate()
    {
        IsActive = true;
    }

    // Деактивирует участника проекта; доступно только действующему тимлиду этого проекта, самого тимлида деактивировать нельзя.
    public void Deactivate(Teamlead by)
    {
        if (!by.IsActive || by.ProjectId != ProjectId)
            throw new ForbiddenException(
                "Деактивировать участника может только действующий тимлид этого проекта.");
        
        if (this is Teamlead)
            throw new DomainException("Нельзя деактивировать тимлида проекта.");

        IsActive = false;
    }

    // Возвращает список действий над багом, доступных участнику по его роли; каждая роль реализует свои правила.
    public abstract List<BugAction> GetAllowedActions(Bug bug);
}
