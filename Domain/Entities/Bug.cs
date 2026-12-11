using BugTracker.Domain.Enums;
using BugTracker.Domain.Exceptions;
using BugTracker.Domain.Validation;

namespace BugTracker.Domain.Entities;

public class Bug
{
    public Guid Id { get; private set; }
    public int Number { get; private init; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string StepsToReproduce { get; private set; } = string.Empty;
    public string ExpectedResult { get; private set; } = string.Empty;
    public string ActualResult { get; private set; } = string.Empty;
    public string? PriorityNote { get; private set; }
    public DateOnly? Deadline { get; private set; }
    public string? RejectionComment { get; private set; }
    public DateTime CreatedAt { get; private init; } = DateTime.UtcNow;

    public BugStatus Status { get; private set; } = BugStatus.New;
    public Severity Severity { get; private set; }
    public BugPriority Priority { get; private set; }
    public PriorityBasis? PriorityBasis { get; private set; }
    public RejectionReason? RejectionReason { get; private set; }

    public Guid ProjectId { get; private set; }
    public Project Project { get; private set; } = null!;

    public Guid AuthorId { get; private set; }
    public Tester Author { get; private set; } = null!;

    public Guid? AssigneeId { get; private set; }
    public Developer? Assignee { get; private set; }

    public Guid? TriagedById { get; private set; }
    public Teamlead? TriagedBy { get; private set; }

    public Guid? FoundInId { get; private set; }
    public Release? FoundIn { get; private set; }

    public Guid? PlannedInId { get; private set; }
    public Release? PlannedIn { get; private set; }

    public Guid? FixedInId { get; private set; }
    public Release? FixedIn { get; private set; }

    public Guid? DuplicateOfId { get; private set; }
    public Bug? DuplicateOf { get; private set; }

    public List<Comment> Comments { get; private set; } = new();
    public List<HistoryEntry> History { get; private set; } = new();
    public List<Attachment> Attachments { get; private set; } = new();
    public List<CodeChange> CodeChanges { get; private set; } = new();
    public List<FixVerification> Verifications { get; private set; } = new();

    // Внутренний конструктор: создаёт новый баг со статусом «Новый», пишет это в историю и уведомляет тимлида проекта; вызывается из Project при создании бага тестировщиком.
    internal Bug(Project project, Tester author, int number, string title, string description,
        string stepsToReproduce, string expectedResult, string actualResult,
        Severity severity, BugPriority priority, Release? foundIn)
    {
        Project = project;
        Author = author;
        Number = number;
        Title = title;
        Description = description;
        StepsToReproduce = stepsToReproduce;
        ExpectedResult = expectedResult;
        ActualResult = actualResult;
        Severity = severity;
        Priority = priority;
        FoundIn = foundIn;

        Record(author, "Status", null, BugStatus.New.ToString());
        Notify(NotificationKind.BugCreated,
            project.Teamlead is null ? new List<ProjectMembership>() : new List<ProjectMembership> { project.Teamlead });
    }

    // Пустой конструктор для EF Core: нужен, чтобы EF мог создать объект при чтении из базы.
    private Bug() { }

    // Предлагает приоритет по критичности (Blocker → P1, Major → P2, остальное → P3); подсказка тимлиду при планировании бага.
    public static BugPriority SuggestPriority(Severity severity) => severity switch
    {
        Severity.Blocker => BugPriority.P1,
        Severity.Major => BugPriority.P2,
        Severity.Minor => BugPriority.P3,
        _ => BugPriority.P3
    };

    // Предлагает дедлайн по приоритету: P1 — 2 дня, P2 — 7 дней, P3 — 14 дней от сегодняшней даты; подсказка при планировании бага.
    public static DateOnly SuggestDeadline(BugPriority priority, DateOnly today) => priority switch
    {
        BugPriority.P1 => today.AddDays(2),
        BugPriority.P2 => today.AddDays(7),
        BugPriority.P3 => today.AddDays(14),
        _ => today.AddDays(14)
    };

    // Проверяет, что дедлайн не в прошлом; бизнес-правило при планировании бага.
    public static bool IsDeadlineValid(DateOnly deadline, DateOnly today)
        => deadline >= today;

    // Определяет, просрочен ли баг: дедлайн задан, уже прошёл, а баг не закрыт и не отклонён; нужен для подсветки просроченных багов в списках.
    public bool IsOverdue(DateOnly today)
        => Deadline is not null
           && today > Deadline
           && Status is not (BugStatus.Closed or BugStatus.Rejected);

    // Возвращает человекочитаемый код бага: ключ проекта плюс номер; используется в уведомлениях, истории и списках.
    public string GetCode() => $"{Project.Key}{Number}";

    // Считает, сколько раз проверка завершилась результатом «Не исправлено», то есть сколько раз баг возвращали на доработку.
    public int GetReturnCount()
        => Verifications.Count(v => v.Result == VerificationResult.NotFixed);

    // Добавляет вложение к багу: только активный автор и только пока баг «Новый»; проверяет имя, путь, тип и размер файла.
    public Attachment AddAttachment(Tester by, AttachmentKind kind, string? fileName,
        long sizeBytes, string? storagePath)
    {
        if (!IsActiveProjectMember(by) || !IsSameMember(Author, by))
            throw new ForbiddenException("Прикреплять файлы может только автор бага.");

        if (Status != BugStatus.New)
            throw new DomainException("Вложения добавляются только при создании бага, после разбора их менять нельзя.");

        var trimmedFileName = TextRules.Required(fileName, 255, "Укажите имя файла.", "Имя файла");
        var trimmedStoragePath = TextRules.Required(storagePath, 1000, "Укажите путь к файлу.", "Путь к файлу");

        if (!Attachment.IsAcceptable(kind, trimmedFileName, sizeBytes))
            throw new DomainException("Недопустимый тип или размер вложения.");

        var attachment = new Attachment(Id, kind, trimmedFileName, sizeBytes, trimmedStoragePath);
        Attachments.Add(attachment);
        return attachment;
    }

    // Планирует новый баг: тимлид задаёт приоритет, основание, релиз, дедлайн и при желании ответственного; статус становится «Запланирован», изменения пишутся в историю.
    public void Plan(Teamlead by, BugPriority priority, PriorityBasis basis,
        string? priorityNote, Release release, DateOnly deadline, Developer? assignee)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Планировать баг может только действующий тимлид этого проекта.");

        if (Status != BugStatus.New)
            throw new DomainException("Запланировать можно только новый баг.");

        if (!Enum.IsDefined(priority))
            throw new ArgumentOutOfRangeException(nameof(priority));

        if (!Enum.IsDefined(basis))
            throw new ArgumentOutOfRangeException(nameof(basis));

        ArgumentNullException.ThrowIfNull(release);
        if (!BelongsToProject(release))
            throw new DomainException("Релиз принадлежит другому проекту.");

        if (release.IsReleased)
            throw new DomainException("Нельзя запланировать баг в уже выпущенный релиз.");

        var today = AppClock.Today;
        if (!IsDeadlineValid(deadline, today))
            throw new DomainException("Дедлайн не может быть в прошлом.");

        if (assignee is not null && !IsActiveProjectMember(assignee))
            throw new DomainException("Ответственным можно назначить только действующего разработчика этого проекта.");

        var normalizedNote = TextRules.Optional(priorityNote, 500, "Пояснение к приоритету");
        if (basis == Enums.PriorityBasis.Other && normalizedNote is null)
            throw new DomainException("При основании «Другое» заполните пояснение.");
        var oldStatus = Status;

        Record(by, nameof(Status), oldStatus.ToString(), BugStatus.Planned.ToString());
        if (Priority != priority)
            Record(by, nameof(Priority), Priority.ToString(), priority.ToString());
        Record(by, nameof(PriorityBasis), PriorityBasis?.ToString(), basis.ToString());
        if (!string.Equals(PriorityNote, normalizedNote, StringComparison.Ordinal))
            Record(by, nameof(PriorityNote), PriorityNote, normalizedNote);
        Record(by, nameof(PlannedIn), PlannedIn?.Version, release.Version);
        Record(by, nameof(Deadline), Deadline?.ToString("yyyy-MM-dd"), deadline.ToString("yyyy-MM-dd"));
        if (assignee is not null)
            Record(by, nameof(Assignee), Assignee is not null ? GetActorDisplay(Assignee) : null, GetActorDisplay(assignee));

        Status = BugStatus.Planned;
        Priority = priority;
        PriorityBasis = basis;
        PriorityNote = normalizedNote;
        PlannedIn = release;
        if (release.Id != Guid.Empty)
            PlannedInId = release.Id;
        Deadline = deadline;
        TriagedBy = by;
        if (by.Id != Guid.Empty)
            TriagedById = by.Id;

        if (assignee is not null)
        {
            Assignee = assignee;
            if (assignee.Id != Guid.Empty)
                AssigneeId = assignee.Id;
        }

        var recipients = new List<ProjectMembership> { Author };
        if (assignee is not null)
            recipients.Add(assignee);
        Notify(NotificationKind.BugPlanned, recipients);
    }

    // Назначает ответственного разработчика запланированному багу без исполнителя; нужен тимлиду, если баг планировали без ответственного.
    public void AssignResponsible(Teamlead by, Developer developer)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Назначать ответственного может только действующий тимлид этого проекта.");

        if (Status != BugStatus.Planned)
            throw new DomainException("Назначить ответственного можно только для запланированного бага.");

        if (HasAssignee())
            throw new DomainException("У бага уже назначен ответственный.");

        ArgumentNullException.ThrowIfNull(developer);
        if (!IsActiveProjectMember(developer))
            throw new DomainException("Ответственным можно назначить только действующего разработчика этого проекта.");

        Record(by, nameof(Assignee), null, GetActorDisplay(developer));

        Assignee = developer;
        if (developer.Id != Guid.Empty)
            AssigneeId = developer.Id;

        Notify(NotificationKind.ResponsibleAssigned, new List<ProjectMembership> { developer });
    }

    // Отклоняет новый баг от лица тимлида с указанием причины; для дубликата требует исходный баг того же проекта, для причины «Другое» — комментарий.
    public void Reject(Teamlead by, RejectionReason reason, Bug? original, string? comment)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Отклонить баг может только действующий тимлид этого проекта.");

        if (Status != BugStatus.New)
            throw new DomainException("Отклонить можно только новый баг.");

        if (!Enum.IsDefined(reason))
            throw new ArgumentOutOfRangeException(nameof(reason));

        if (reason == Enums.RejectionReason.Duplicate)
        {
            if (original is null)
                throw new DomainException("Для дубликата необходимо указать исходный баг.");

            if (ReferenceEquals(original, this) || (Id != Guid.Empty && original.Id == Id))
                throw new DomainException("Баг не может быть дубликатом самого себя.");

            if (!BelongsToSameProject(original))
                throw new DomainException("Исходный баг принадлежит другому проекту.");
        }

        var normalizedComment = TextRules.Optional(comment, 1000, "Комментарий");
        if (reason == Enums.RejectionReason.Other && normalizedComment is null)
            throw new DomainException("Укажите комментарий при отклонении с причиной «Другое».");

        var oldStatus = Status;

        Status = BugStatus.Rejected;
        RejectionReason = reason;
        RejectionComment = normalizedComment;
        TriagedBy = by;
        if (by.Id != Guid.Empty)
            TriagedById = by.Id;

        if (reason == Enums.RejectionReason.Duplicate && original is not null)
        {
            DuplicateOf = original;
            if (original.Id != Guid.Empty)
                DuplicateOfId = original.Id;
        }
        else
        {
            DuplicateOf = null;
            DuplicateOfId = null;
        }

        Record(by, nameof(Status), oldStatus.ToString(), BugStatus.Rejected.ToString());
        Record(by, nameof(RejectionReason), null, reason.ToString());
        if (DuplicateOf is not null)
            Record(by, nameof(DuplicateOf), null, DuplicateOf.GetCode());
        if (normalizedComment is not null)
            Record(by, nameof(RejectionComment), null, normalizedComment);

        Notify(NotificationKind.BugRejected, new List<ProjectMembership> { Author });
    }

    // Переводит запланированный баг в статус «В работе»; сценарий «Взять в работу», если баг свободен или назначен именно этому разработчику.
    public void TakeInWork(Developer by)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Взять баг в работу может только действующий разработчик этого проекта.");

        if (Status != BugStatus.Planned)
            throw new DomainException("Взять в работу можно только запланированный баг.");

        if (HasAssignee() && !IsAssignedTo(by))
            throw new DomainException("Баг уже взят другим разработчиком.");

        var oldStatus = Status;

        if (!HasAssignee())
        {
            Record(by, nameof(Assignee), null, GetActorDisplay(by));
            Assignee = by;
            if (by.Id != Guid.Empty)
                AssigneeId = by.Id;
        }

        Status = BugStatus.InProgress;
        Record(by, nameof(Status), oldStatus.ToString(), BugStatus.InProgress.ToString());

        var recipients = new List<ProjectMembership> { Author };
        if (Project?.Teamlead is not null)
            recipients.Add(Project.Teamlead);
        Notify(NotificationKind.BugTaken, recipients);
    }

    // Передаёт исправление на проверку: ответственный разработчик указывает релиз и ссылки на изменения кода, баг уходит в «На проверке», автор получает уведомление.
    public void SubmitForReview(Developer by, Release fixRelease,
        List<CodeChange> changes, string? comment)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Передать исправление на проверку может только действующий разработчик этого проекта.");

        if (!IsAssignedTo(by))
            throw new ForbiddenException("Передать исправление на проверку может только ответственный разработчик.");

        if (Status is not (BugStatus.InProgress or BugStatus.NeedsRework))
            throw new DomainException("Передать на проверку можно только баг в работе или на доработке.");

        ArgumentNullException.ThrowIfNull(fixRelease);
        if (!BelongsToProject(fixRelease))
            throw new DomainException("Релиз принадлежит другому проекту.");

        if (changes is null || changes.Count == 0 || changes.Any(c => c is null))
            throw new DomainException("Укажите хотя бы одну ссылку на изменение кода.");

        var newChanges = changes
            .Where(c => !CodeChanges.Any(existing => existing.Url == c.Url))
            .DistinctBy(c => c.Url)
            .ToList();

        if (string.Join(", ", newChanges.Select(c => c.Url)).Length > 1000)
            throw new DomainException("Ссылок на изменения слишком много: вместе они не длиннее 1000 символов.");

        var oldStatus = Status;
        var oldFixedIn = FixedIn?.Version;

        FixedIn = fixRelease;
        if (fixRelease.Id != Guid.Empty)
            FixedInId = fixRelease.Id;

        CodeChanges.AddRange(newChanges);

        if (!string.IsNullOrWhiteSpace(comment))
            AddComment(by, comment);

        Status = BugStatus.InReview;

        Record(by, nameof(Status), oldStatus.ToString(), BugStatus.InReview.ToString());
        if (!string.Equals(oldFixedIn, fixRelease.Version, StringComparison.Ordinal))
            Record(by, nameof(FixedIn), oldFixedIn, fixRelease.Version);
        if (newChanges.Count > 0)
            Record(by, nameof(CodeChanges), null, string.Join(", ", newChanges.Select(c => c.Url)));

        Notify(NotificationKind.SentForReview, new List<ProjectMembership> { Author });
    }

    // Фиксирует проверку исправления тестировщиком: «Исправлено» закрывает баг, «Не исправлено» возвращает на доработку с обязательной причиной.
    public void Verify(Tester by, VerificationResult result,
        Release? fixRelease, string? returnReason)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Проверять исправление может только действующий тестировщик этого проекта.");

        if (Status != BugStatus.InReview)
            throw new DomainException("Проверить можно только баг, переданный на проверку.");

        if (!Enum.IsDefined(result))
            throw new ArgumentOutOfRangeException(nameof(result));

        var oldStatus = Status;

        if (result == VerificationResult.Fixed)
        {
            var resolvedRelease = fixRelease ?? FixedIn;
            if (resolvedRelease is null)
                throw new DomainException("Укажите релиз исправления.");

            if (!BelongsToProject(resolvedRelease))
                throw new DomainException("Релиз принадлежит другому проекту.");

            if (!ReferenceEquals(FixedIn, resolvedRelease))
            {
                var oldFixedIn = FixedIn?.Version;
                FixedIn = resolvedRelease;
                if (resolvedRelease.Id != Guid.Empty)
                    FixedInId = resolvedRelease.Id;

                if (!string.Equals(oldFixedIn, resolvedRelease.Version, StringComparison.Ordinal))
                    Record(by, nameof(FixedIn), oldFixedIn, resolvedRelease.Version);
            }

            Verifications.Add(new FixVerification(Id, by, VerificationResult.Fixed, null));

            Status = BugStatus.Closed;
            Record(by, nameof(Status), oldStatus.ToString(), BugStatus.Closed.ToString());

            var recipients = new List<ProjectMembership>();
            if (Assignee is not null)
                recipients.Add(Assignee);
            if (Project?.Teamlead is not null)
                recipients.Add(Project.Teamlead);
            if (!IsSameMember(Author, by))
                recipients.Add(Author);
            Notify(NotificationKind.BugClosed, recipients);
            return;
        }

        var trimmedReason = TextRules.Required(returnReason, 1000,
            "Укажите причину возврата на доработку.", "Причина возврата");

        Verifications.Add(new FixVerification(Id, by, VerificationResult.NotFixed, trimmedReason));

        Status = BugStatus.NeedsRework;
        Record(by, nameof(Status), oldStatus.ToString(), BugStatus.NeedsRework.ToString());
        Record(by, "ReturnReason", null, trimmedReason);

        if (Assignee is not null)
            Notify(NotificationKind.ReturnedForRework, new List<ProjectMembership> { Assignee });
    }

    // Добавляет комментарий к багу от действующего участника проекта; вызывается также при передаче исправления на проверку.
    public Comment AddComment(ProjectMembership by, string? text)
    {
        if (!IsActiveProjectMember(by))
            throw new ForbiddenException("Комментировать баг могут только действующие участники этого проекта.");

        var comment = new Comment(Id, by, Comment.NormalizeText(text));
        Comments.Add(comment);
        return comment;
    }

    // Проверяет, что участник активен и состоит в том же проекте, что и баг; основа проверок прав во всех операциях.
    private bool IsActiveProjectMember(ProjectMembership member)
        => member.IsActive && BelongsToCurrentProject(member.ProjectId, member.Project);

    // Проверяет, что релиз принадлежит тому же проекту, что и баг; не даёт планировать и исправлять баги в чужих релизах.
    private bool BelongsToProject(Release release)
        => BelongsToCurrentProject(release.ProjectId, release.Project);

    // Проверяет, что другой баг из того же проекта; нужен при отклонении как дубликата, чтобы исходный баг был из этого проекта.
    private bool BelongsToSameProject(Bug other)
        => BelongsToCurrentProject(other.ProjectId, other.Project);

    // Сравнивает проект бага с чужим проектом по Id, а если Id ещё не заданы (объекты не сохранены) — по ссылке; общий помощник проверок принадлежности проекту.
    private bool BelongsToCurrentProject(Guid otherProjectId, Project? otherProject)
    {
        var currentId = ProjectId != Guid.Empty ? ProjectId : Project?.Id ?? Guid.Empty;
        var targetId = otherProjectId != Guid.Empty ? otherProjectId : otherProject?.Id ?? Guid.Empty;

        if (currentId != Guid.Empty && targetId != Guid.Empty)
            return currentId == targetId;

        return Project is not null && ReferenceEquals(otherProject, Project);
    }

    // Проверяет, что это один и тот же участник проекта (по ссылке или по Id); нужен, например, чтобы убедиться, что автор бага — тот, кто действует.
    private static bool IsSameMember(ProjectMembership first, ProjectMembership second)
        => ReferenceEquals(first, second) || (first.Id != Guid.Empty && first.Id == second.Id);

    // Проверяет, назначен ли у бага ответственный разработчик; используется при назначении и при взятии в работу.
    private bool HasAssignee() => AssigneeId is not null || Assignee is not null;

    // Проверяет, что именно этот разработчик назначен ответственным по багу (по Id или по ссылке); нужен для взятия в работу и передачи на проверку.
    private bool IsAssignedTo(Developer developer)
        => (AssigneeId is not null && AssigneeId == developer.Id) || ReferenceEquals(Assignee, developer);

    // Формирует имя участника для истории изменений: имя и фамилия, при их отсутствии — email, без пользователя — Id участника.
    private static string GetActorDisplay(ProjectMembership member)
    {
        if (member.User is null)
            return member.Id.ToString();

        var fullName = $"{member.User.Name} {member.User.Surname}".Trim();
        return string.IsNullOrEmpty(fullName) ? member.User.Email : fullName;
    }
    
    // Добавляет запись в историю изменений бага: кто, какое поле и как изменил; вызывается при каждой смене статуса и других полей.
    private void Record(ProjectMembership actor, string field, string? oldValue, string? newValue)
    {
        History.Add(new HistoryEntry(Id, actor, field, oldValue, newValue));
    }
    
    // Рассылает уведомление указанным получателям с текстом по виду события; получатели без привязанного пользователя пропускаются.
    private void Notify(NotificationKind kind, List<ProjectMembership> recipients)
    {
        foreach (var recipient in recipients)
        {
            if (recipient.User is null)
                continue;

            var userId = recipient.User.Id != Guid.Empty ? recipient.User.Id : recipient.UserId;
            recipient.User.Notifications.Add(new Notification(userId, this, kind, BuildNotificationText(kind)));
        }
    }

    // Строит текст уведомления по виду события с кодом бага; для неизвестных событий возвращает общий текст «Изменение в баге».
    private string BuildNotificationText(NotificationKind kind)
    {
        var code = GetCode();
        return kind switch
        {
            NotificationKind.BugCreated => $"Создан баг {code}: {Title}",
            NotificationKind.BugPlanned => $"Баг {code} запланирован",
            NotificationKind.ResponsibleAssigned => $"Вы назначены ответственным за баг {code}",
            NotificationKind.BugTaken => $"Баг {code} взят в работу",
            NotificationKind.SentForReview => $"Баг {code} передан на проверку",
            NotificationKind.ReturnedForRework => $"Баг {code} возвращён на доработку",
            NotificationKind.BugClosed => $"Баг {code} закрыт",
            NotificationKind.BugRejected => $"Баг {code} отклонён",
            _ => $"Изменение в баге {code}"
        };
    }
}
