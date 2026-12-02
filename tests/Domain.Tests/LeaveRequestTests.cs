using System.Globalization;
using Domain.Leave;
using Xunit;

namespace Domain.Tests;

public sealed class LeaveRequestTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 9, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("2026-01-09", "2026-01-12", 2)]
    [InlineData("2026-01-12", "2026-01-16", 5)]
    [InlineData("2026-01-10", "2026-01-12", 1)]
    [InlineData("2026-01-09", "2026-01-10", 1)]
    [InlineData("2026-01-09", "2026-01-09", 1)]
    public void CountsBusinessDaysInclusively(string start, string end, int expected)
    {
        var request = Create(start, end, "  Family visit  ");
        Assert.Equal(expected, request.BusinessDays);
        Assert.Equal("Family visit", request.Reason);
        Assert.Equal(LeaveStatus.Pending, request.Status);
    }

    [Theory]
    [InlineData("2026-01-08", "2026-01-09")]
    [InlineData("2026-01-12", "2026-01-09")]
    [InlineData("2026-01-10", "2026-01-11")]
    [InlineData("2026-12-31", "2027-01-01")]
    [InlineData("2027-01-04", "2027-01-05")]
    public void RejectsInvalidDateRanges(string start, string end)
        => Assert.Throws<ArgumentException>(() => Create(start, end, "Leave"));

    [Fact]
    public void ValidatesReasonAfterTrimming()
    {
        var reason = new string('x', 500);
        Assert.Equal(reason, Create("2026-01-09", "2026-01-09", " " + reason + " ").Reason);
        Assert.Throws<ArgumentException>(() => Create("2026-01-09", "2026-01-09", reason + "x"));
        Assert.Throws<ArgumentException>(() => Create("2026-01-09", "2026-01-09", "  "));
    }

    [Theory]
    [InlineData(LeaveDecision.Approve, LeaveStatus.Approved)]
    [InlineData(LeaveDecision.Reject, LeaveStatus.Rejected)]
    public void RecordsOneFinalDecision(LeaveDecision decision, LeaveStatus expected)
    {
        var request = Create("2026-01-09", "2026-01-12", "Leave");
        var reviewedAt = Now.AddHours(1);

        request.Decide(decision, "manager", reviewedAt);

        Assert.Equal(expected, request.Status);
        Assert.Equal("manager", request.ReviewerId);
        Assert.Equal(reviewedAt, request.ReviewedAt);
        Assert.Equal(2, request.Version);
        Assert.Throws<InvalidOperationException>(() => request.Decide(decision, "another manager", reviewedAt));
        Assert.Equal("manager", request.ReviewerId);
        Assert.Equal(2, request.Version);
    }

    private static LeaveRequest Create(string start, string end, string reason)
        => LeaveRequest.Create("employee", DateOnly.Parse(start, CultureInfo.InvariantCulture),
            DateOnly.Parse(end, CultureInfo.InvariantCulture), reason, new DateOnly(2026, 1, 9), Now);
}
