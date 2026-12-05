namespace SiteIssues.Domain.Issues;

/// <summary>How urgent an issue is. Stored as a number</summary>
public enum IssuePriority
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

/// <summary>Where an issue is in its life. Stored as a number</summary>
public enum IssueStatus
{
    Open = 1,
    InProgress = 2,
    ReadyForReview = 3,
    Closed = 4
}