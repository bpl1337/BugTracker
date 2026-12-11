using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;
public class Tester : ProjectMembership
{
    // Возвращает действия тестировщика над багом: проверка исправления, когда баг на проверке, и комментарии; для неактивных и чужих проектов пусто.
    public override List<BugAction> GetAllowedActions(Bug bug)
    {
        var actions = new List<BugAction>();
        
        if (!IsActive || bug.ProjectId != ProjectId)
            return actions;
        
        if (bug.Status == BugStatus.InReview)
        {
            actions.Add(BugAction.Verify);
        }
        
        actions.Add(BugAction.AddComment);
        return actions;
    }
}
