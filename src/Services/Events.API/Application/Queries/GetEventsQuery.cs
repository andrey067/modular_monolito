using MediatR;
using Events.API.DTOs;
using Shared.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Events.API.Application.Queries;

public record GetEventsQuery : IRequest<IEnumerable<EventDto>>;

public class GetEventsQueryHandler : IRequestHandler<GetEventsQuery, IEnumerable<EventDto>>
{
    private readonly EventsDbContext _context;

    public GetEventsQueryHandler(EventsDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<EventDto>> Handle(GetEventsQuery request, CancellationToken cancellationToken)
    {
        var events = await _context.Events
            .AsNoTracking()
            .OrderBy(e => e.Date)
            .Select(e => new EventDto(e.Id, e.Title, e.Description, e.Date, e.CreatedByUserId, e.MaxAttendees))
            .ToListAsync(cancellationToken);

        return events;
    }
}

public record GetEventByIdQuery(Guid Id) : IRequest<EventDto?>;

public class GetEventByIdQueryHandler : IRequestHandler<GetEventByIdQuery, EventDto?>
{
    private readonly EventsDbContext _context;

    public GetEventByIdQueryHandler(EventsDbContext context)
    {
        _context = context;
    }

    public async Task<EventDto?> Handle(GetEventByIdQuery request, CancellationToken cancellationToken)
    {
        var evt = await _context.Events.FindAsync(new object[] { request.Id }, cancellationToken);

        if (evt == null)
            return null;

        return new EventDto(evt.Id, evt.Title, evt.Description, evt.Date, evt.CreatedByUserId, evt.MaxAttendees);
    }
}