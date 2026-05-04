using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Events.API.Application.Commands;
using Events.API.Application.Queries;
using Events.API.DTOs;

namespace Events.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly IMediator _mediator;

    public EventsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<EventDto>>> GetAll()
    {
        var events = await _mediator.Send(new GetEventsQuery());
        return Ok(events);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<EventDto>> GetById(Guid id)
    {
        var evt = await _mediator.Send(new GetEventByIdQuery(id));

        if (evt == null)
            return NotFound();

        return Ok(evt);
    }

    [HttpPost]
    public async Task<ActionResult<EventDto>> Create([FromBody] CreateEventRequest request)
    {
        var userId = GetUserIdFromClaims();
        var evt = await _mediator.Send(new CreateEventCommand(
            request.Title, request.Description, request.Date, userId, request.MaxAttendees));
        return CreatedAtAction(nameof(GetById), new { id = evt.Id }, evt);
    }

    private Guid GetUserIdFromClaims()
    {
        var subClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        return Guid.TryParse(subClaim, out var userId) ? userId : Guid.Empty;
    }
}

public record CreateEventRequest(string Title, string Description, DateTime Date, int MaxAttendees = 100);