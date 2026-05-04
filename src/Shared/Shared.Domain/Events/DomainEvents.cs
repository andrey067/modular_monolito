namespace Shared.Domain.Events;

public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
}

public abstract class DomainEvent : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public DateTime OccurredOn { get; } = DateTime.UtcNow;
}

public class UserCreatedEvent : DomainEvent
{
    public Guid UserId { get; }
    public string Email { get; }
    public string Name { get; }

    public UserCreatedEvent(Guid userId, string email, string name)
    {
        UserId = userId;
        Email = email;
        Name = name;
    }
}

public class TicketPurchasedEvent : DomainEvent
{
    public Guid TicketId { get; }
    public new Guid EventId { get; }
    public Guid UserId { get; }

    public TicketPurchasedEvent(Guid ticketId, Guid eventId, Guid userId)
    {
        TicketId = ticketId;
        EventId = eventId;
        UserId = userId;
    }
}

public class AttendanceRegisteredEvent : DomainEvent
{
    public Guid AttendanceId { get; }
    public new Guid EventId { get; }
    public Guid UserId { get; }

    public AttendanceRegisteredEvent(Guid attendanceId, Guid eventId, Guid userId)
    {
        AttendanceId = attendanceId;
        EventId = eventId;
        UserId = userId;
    }
}