using MediatR;
using Events.API.DTOs;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure.Data;

namespace Events.API.Application.Commands;

public record RegisterAttendanceCommand(Guid EventId, Guid UserId) : IRequest<AttendanceDto>;

public class RegisterAttendanceCommandHandler : IRequestHandler<RegisterAttendanceCommand, AttendanceDto>
{
    private readonly EventsDbContext _context;

    public RegisterAttendanceCommandHandler(EventsDbContext context)
    {
        _context = context;
    }

    public async Task<AttendanceDto> Handle(RegisterAttendanceCommand request, CancellationToken cancellationToken)
    {
        var existingAttendance = await _context.Attendances
            .FirstOrDefaultAsync(a => a.EventId == request.EventId && a.UserId == request.UserId, cancellationToken);

        if (existingAttendance != null)
            throw new InvalidOperationException("Attendance already registered");

        var ticket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.EventId == request.EventId && t.UserId == request.UserId, cancellationToken);

        if (ticket == null)
            throw new InvalidOperationException("User does not have a ticket for this event");

        var attendance = new Attendance
        {
            EventId = request.EventId,
            UserId = request.UserId,
            CheckInTime = DateTime.UtcNow
        };

        ticket.IsUsed = true;

        _context.Attendances.Add(attendance);
        await _context.SaveChangesAsync(cancellationToken);

        return new AttendanceDto(attendance.Id, attendance.EventId, attendance.UserId, attendance.CheckInTime);
    }
}