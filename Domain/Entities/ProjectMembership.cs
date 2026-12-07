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

    internal void Join(User user, Project project)
    {
        User = user;
        UserId = user.Id;
        Project = project;
        ProjectId = project.Id;
        IsActive = true;
    }

    internal void Activate()
    {
        IsActive = true;
    }

    public void Deactivate(Teamlead by)
    {
        if (!by.IsActive || by.ProjectId != ProjectId)
            throw new ForbiddenException(
                "Деактивировать участника может только действующий тимлид этого проекта.");
        
        if (this is Teamlead)
            throw new DomainException("Нельзя деактивировать тимлида проекта.");

        IsActive = false;
    }

    public abstract List<BugAction> GetAllowedActions(Bug bug);
}
