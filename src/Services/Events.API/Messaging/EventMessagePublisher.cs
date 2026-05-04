using Shared.Infrastructure.Messaging;

namespace Events.API.Messaging;

public class EventMessagePublisher
{
    private readonly IMessagePublisher _publisher;

    public EventMessagePublisher(IMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task PublishTicketPurchasedAsync(Guid ticketId, Guid eventId, Guid userId)
    {
        var message = new
        {
            TicketId = ticketId,
            EventId = eventId,
            UserId = userId,
            OccurredOn = DateTime.UtcNow
        };

        return _publisher.PublishAsync(message, "ticket_purchased");
    }

    public Task PublishAttendanceRegisteredAsync(Guid attendanceId, Guid eventId, Guid userId)
    {
        var message = new
        {
            AttendanceId = attendanceId,
            EventId = eventId,
            UserId = userId,
            OccurredOn = DateTime.UtcNow
        };

        return _publisher.PublishAsync(message, "attendance_registered");
    }
}