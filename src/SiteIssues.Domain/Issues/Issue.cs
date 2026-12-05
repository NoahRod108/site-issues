namespace SiteIssues.Domain.Issues;

/// <summary>
/// Every change goes through a method, so the workflow rules cannot be skipped.
/// </summary>
public sealed class Issue
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int LocationMaxLength = 100;
    public const int TradeMaxLength = 50;
    public const int PersonMaxLength = 200;

    // EF Core uses this private constructor when it loads rows from the database.
    private Issue() { }

    public Issue(
        string title,
        string? description,
        string location,
        string trade,
        IssuePriority priority,
        DateOnly? dueDate,
        string createdBy,
        DateTimeOffset nowUtc)
    {
        if (!Enum.IsDefined(priority))
        {
            throw new DomainRuleException($"Priority '{priority}' is not valid.");
        }

        if (priority == IssuePriority.Critical && dueDate is null)
        {
            throw new DomainRuleException("A Critical issue must have a due date.");
        }

        Title = Require(title, nameof(title), TitleMaxLength);
        Description = Optional(description, nameof(description), DescriptionMaxLength);
        Location = Require(location, nameof(location), LocationMaxLength);
        Trade = Require(trade, nameof(trade), TradeMaxLength);
        Priority = priority;
        DueDate = dueDate;
        Status = IssueStatus.Open;
        CreatedBy = Require(createdBy, nameof(createdBy), PersonMaxLength);
        CreatedAtUtc = nowUtc;
        Touch(createdBy, nowUtc);
    }

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public string Trade { get; private set; } = string.Empty;
    public IssuePriority Priority { get; private set; }
    public IssueStatus Status { get; private set; }
    public string? AssignedTo { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public string LastChangedBy { get; private set; } = string.Empty;
    public DateTimeOffset LastChangedAtUtc { get; private set; }
    public DateTimeOffset? ClosedAtUtc { get; private set; }

    /// <summary>Changes on every save. Used to detect two people editing at once.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public bool IsOverdue(DateOnly today) =>
        Status != IssueStatus.Closed && DueDate is { } due && due < today;

    public void Assign(string assignee, string by, DateTimeOffset nowUtc)
    {
        EnsureNotClosed();
        AssignedTo = Require(assignee, nameof(assignee), PersonMaxLength);
        Touch(by, nowUtc);
    }

    /// <summary>A contractor starts work. Open → In progress.</summary>
    public void Start(string by, DateTimeOffset nowUtc) =>
        MoveTo(IssueStatus.InProgress, from: IssueStatus.Open, by, nowUtc);

    /// <summary>A contractor says the work is done. In progress → Ready for review.</summary>
    public void SubmitForReview(string by, DateTimeOffset nowUtc) =>
        MoveTo(IssueStatus.ReadyForReview, from: IssueStatus.InProgress, by, nowUtc);

    /// <summary>A manager checked the work and accepts it. Ready for review → Closed.</summary>
    public void Close(string by, DateTimeOffset nowUtc)
    {
        MoveTo(IssueStatus.Closed, from: IssueStatus.ReadyForReview, by, nowUtc);
        ClosedAtUtc = nowUtc;
    }

    /// <summary>A manager checked the work and it is not fixed. Ready for review → In progress.</summary>
    public void Reject(string by, DateTimeOffset nowUtc) =>
        MoveTo(IssueStatus.InProgress, from: IssueStatus.ReadyForReview, by, nowUtc);

    private void MoveTo(IssueStatus target, IssueStatus from, string by, DateTimeOffset nowUtc)
    {
        if (Status != from)
        {
            throw new DomainRuleException(
                $"Issue {Id} is {Status}. It must be {from} to move to {target}.");
        }

        Status = target;
        Touch(by, nowUtc);
    }

    private void EnsureNotClosed()
    {
        if (Status == IssueStatus.Closed)
        {
            throw new DomainRuleException($"Issue {Id} is closed and cannot be changed.");
        }
    }

    private void Touch(string by, DateTimeOffset nowUtc)
    {
        LastChangedBy = Require(by, nameof(by), PersonMaxLength);
        LastChangedAtUtc = nowUtc;
    }

    private static string Require(string value, string field, int maxLength) =>
        Optional(value, field, maxLength) ?? throw new DomainRuleException($"{field} is required.");

    private static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new DomainRuleException($"{field} must be {maxLength} characters or fewer.");
        }
        return trimmed;
    }
}