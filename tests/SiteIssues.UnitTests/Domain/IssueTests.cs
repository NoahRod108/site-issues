using SiteIssues.Domain;
using SiteIssues.Domain.Issues;

namespace SiteIssues.UnitTests.Domain;

public class IssueTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 15, 0, 0, TimeSpan.Zero);

    private static Issue NewIssue(DateOnly? due = null) =>
        new("Missing ceiling tile", null, "Level 2, Room 214", "Ceilings", IssuePriority.High, due, "Maria", Now);

    [Fact]
    public void New_issue_is_open_and_records_who_created_it()
    {
        var issue = NewIssue();

        //Check if the values differ form the issue object
        Assert.Equal(IssueStatus.Open, issue.Status);
        Assert.Equal("Maria", issue.CreatedBy);
        Assert.Equal(Now, issue.CreatedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_is_required(string title) =>
        Assert.Throws<DomainRuleException>(() =>
            _ = new Issue(title, null, "Lobby", "Electrical", IssuePriority.Low, null, "Maria", Now));

    [Fact]
    public void Unknown_priority_is_rejected() =>
        Assert.Throws<DomainRuleException>(() =>
            _ = new Issue("Tile", null, "Lobby", "Flooring", (IssuePriority)99, null, "Maria", Now)); //cast priority

    [Fact]
    public void Full_workflow_moves_open_to_closed()
    {
        var issue = NewIssue();

        issue.Start("Carl", Now);
        issue.SubmitForReview("Carl", Now);
        issue.Close("Maria", Now.AddHours(1));

        Assert.Equal(IssueStatus.Closed, issue.Status);
        Assert.Equal(Now.AddHours(1), issue.ClosedAtUtc);
        Assert.Equal("Maria", issue.LastChangedBy);
    }

    [Fact]
    public void Closing_an_issue_nobody_fixed_is_rejected_and_nothing_changes()
    {
        var issue = NewIssue();

        var error = Assert.Throws<DomainRuleException>(() => issue.Close("Maria", Now));

        Assert.Contains("must be ReadyForReview", error.Message);
        Assert.Equal(IssueStatus.Open, issue.Status);
    }

    [Fact]
    public void Rejecting_sends_the_issue_back_to_in_progress()
    {
        var issue = NewIssue();
        issue.Start("Carl", Now);
        issue.SubmitForReview("Carl", Now);

        issue.Reject("Maria", Now);

        Assert.Equal(IssueStatus.InProgress, issue.Status);
    }

    [Fact]
    public void A_closed_issue_cannot_be_reassigned()
    {
        var issue = NewIssue();
        issue.Start("Carl", Now);
        issue.SubmitForReview("Carl", Now);
        issue.Close("Maria", Now);

        Assert.Throws<DomainRuleException>(() => issue.Assign("Acme", "Maria", Now));
    }

    [Fact]
    public void Overdue_means_past_due_and_not_closed()
    {
        var today = new DateOnly(2026, 12, 10);
        var issue = NewIssue(due: new DateOnly(2026, 12, 9));

        Assert.True(issue.IsOverdue(today));

        issue.Start("Carl", Now);
        issue.SubmitForReview("Carl", Now);
        issue.Close("Maria", Now);

        Assert.False(issue.IsOverdue(today));
    }
}