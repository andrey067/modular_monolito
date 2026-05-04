using MediatR;
using Events.API.DTOs;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure.Data;

namespace Events.API.Application.Commands;

public record PurchaseTicketCommand(Guid EventId, Guid UserId) : IRequest<TicketDto>;

public class PurchaseTicketCommandHandler : IRequestHandler<PurchaseTicketCommand, TicketDto>
{
    private readonly EventsDbContext _context;

    public PurchaseTicketCommandHandler(EventsDbContext context)
    {
        _context = context;
    }

    public async Task<TicketDto> Handle(PurchaseTicketCommand request, CancellationToken cancellationToken)
    {
        var existingTicket = await _context.Tickets
            .FirstOrDefaultAsync(t => t.EventId == request.EventId && t.UserId == request.UserId, cancellationToken);

        if (existingTicket != null)
            throw new InvalidOperationException("User already has a ticket for this event");

        var eventEntity = await _context.Events.FindAsync(new object[] { request.EventId }, cancellationToken);
        if (eventEntity == null)
            throw new InvalidOperationException("Event not found");

        var soldTickets = await _context.Tickets.CountAsync(t => t.EventId == request.EventId, cancellationToken);
        if (soldTickets >= eventEntity.MaxAttendees)
            throw new InvalidOperationException("Event is sold out");

        var ticket = new Ticket
        {
            EventId = request.EventId,
            UserId = request.UserId,
            PurchasedAt = DateTime.UtcNow
        };

        _context.Tickets.Add(ticket);
        await _context.SaveChangesAsync(cancellationToken);

        return new TicketDto(ticket.Id, ticket.EventId, ticket.UserId, ticket.PurchasedAt, false);
    }
}