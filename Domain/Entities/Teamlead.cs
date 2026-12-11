using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;
public class Teamlead : ProjectMembership
{
    // Возвращает действия тимлида над багом: планирование и отклонение новых, назначение ответственного на незанятые запланированные, комментарии.
    public override List<BugAction> GetAllowedActions(Bug bug)
    {
        var actions = new List<BugAction>();
        
        if (!IsActive || bug.ProjectId != ProjectId)
            return actions;
        
        if (bug.Status == BugStatus.New)
        {
            actions.Add(BugAction.Plan);
            actions.Add(BugAction.Reject);
        }
        
        if (bug.Status == BugStatus.Planned && bug.AssigneeId is null)
        {
            actions.Add(BugAction.AssignResponsible);
        }
        
        actions.Add(BugAction.AddComment);
        return actions;
    }
}
