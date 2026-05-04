namespace Events.API.DTOs;

public record EventDto(Guid Id, string Title, string Description, DateTime Date, Guid CreatedByUserId, int MaxAttendees);

public record TicketDto(Guid Id, Guid EventId, Guid UserId, DateTime PurchasedAt, bool IsUsed);

public record AttendanceDto(Guid Id, Guid EventId, Guid UserId, DateTime CheckInTime);