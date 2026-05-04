namespace Shared.Domain.Entities;

public class Event : EntityAudit
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime Date { get; set; }
    public Guid CreatedByUserId { get; set; }
    public int MaxAttendees { get; set; } = 100;
}

public class Ticket : Entity
{
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public DateTime PurchasedAt { get; set; } = DateTime.UtcNow;
    public bool IsUsed { get; set; }

    public Event? Event { get; set; }
}

public class Attendance : Entity
{
    public Guid EventId { get; set; }
    public Guid UserId { get; set; }
    public DateTime CheckInTime { get; set; } = DateTime.UtcNow;

    public Event? Event { get; set; }
}
