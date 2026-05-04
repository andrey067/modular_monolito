using MediatR;
using Events.API.DTOs;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;
using Shared.Infrastructure.Data;

namespace Events.API.Application.Commands;

public record CreateEventCommand(string Title, string Description, DateTime Date, Guid CreatedByUserId, int MaxAttendees = 100) : IRequest<EventDto>;

public class CreateEventCommandHandler : IRequestHandler<CreateEventCommand, EventDto>
{
    private readonly EventsDbContext _context;

    public CreateEventCommandHandler(EventsDbContext context)
    {
        _context = context;
    }

    public async Task<EventDto> Handle(CreateEventCommand request, CancellationToken cancellationToken)
    {
        var evt = new Event
        {
            Title = request.Title,
            Description = request.Description,
            Date = request.Date,
            CreatedByUserId = request.CreatedByUserId,
            MaxAttendees = request.MaxAttendees
        };

        _context.Events.Add(evt);
        await _context.SaveChangesAsync(cancellationToken);

        return new EventDto(evt.Id, evt.Title, evt.Description, evt.Date, evt.CreatedByUserId, evt.MaxAttendees);
    }
}