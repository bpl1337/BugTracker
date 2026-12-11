using BugTracker.Domain.Enums;

namespace BugTracker.Domain.Entities;

public class Developer : ProjectMembership
{
    // Возвращает действия разработчика над багом: взять в работу, передать на проверку (только свой баг), комментировать; для неактивных и чужих проектов пусто.
    public override List<BugAction> GetAllowedActions(Bug bug)
    {
        var actions = new List<BugAction>();
        
        if (!IsActive || bug.ProjectId != ProjectId)
            return actions;

        bool isMine = bug.AssigneeId == Id;    
        bool isFree = bug.AssigneeId is null;  
        
        if (bug.Status == BugStatus.Planned && (isFree || isMine))
        {
            actions.Add(BugAction.TakeInWork);
        }
        
        if (isMine && (bug.Status is BugStatus.InProgress or BugStatus.NeedsRework))
        {
            actions.Add(BugAction.SubmitForReview);
        }
        
        actions.Add(BugAction.AddComment);
        return actions;
    }
}
