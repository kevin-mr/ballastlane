namespace Domain.Leave;

public sealed class LeaveRequest
{
    private LeaveRequest()
    {
    }

    public Guid Id { get; private set; }
    public string EmployeeId { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public LeaveStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public int BusinessDays => CountBusinessDays(StartDate, EndDate);

    public static LeaveRequest Create(
        string employeeId, DateOnly startDate, DateOnly endDate, string reason,
        DateOnly today, DateTimeOffset createdAt)
    {
        if (startDate < today)
        {
            throw new ArgumentException("Start date must be today or later.");
        }

        if (endDate < startDate)
        {
            throw new ArgumentException("End date must be on or after the start date.");
        }

        if (startDate.Year != today.Year || endDate.Year != today.Year)
        {
            throw new ArgumentException("The request must stay within the current calendar year.");
        }

        if (CountBusinessDays(startDate, endDate) == 0)
        {
            throw new ArgumentException("The request must include at least one business day.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length is 0 or > 500)
        {
            throw new ArgumentException("Enter a reason between 1 and 500 characters.");
        }

        return new LeaveRequest
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            StartDate = startDate,
            EndDate = endDate,
            Reason = trimmedReason,
            Status = LeaveStatus.Pending,
            CreatedAt = createdAt
        };
    }

    private static int CountBusinessDays(DateOnly startDate, DateOnly endDate)
    {
        var result = 0;
        for (var day = startDate.DayNumber; day <= endDate.DayNumber; day++)
        {
            var dayOfWeek = DateOnly.FromDayNumber(day).DayOfWeek;
            if (dayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
            {
                result++;
            }
        }

        return result;
    }
}
