using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Events.API.Application.Commands;
using Events.API.DTOs;

namespace Events.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TicketsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TicketsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<TicketDto>> Purchase([FromBody] PurchaseTicketRequest request)
    {
        try
        {
            var userId = request.UserId != Guid.Empty ? request.UserId : GetUserIdFromClaims();
            var ticket = await _mediator.Send(new PurchaseTicketCommand(request.EventId, userId));
            return Ok(ticket);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private Guid GetUserIdFromClaims()
    {
        var subClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        return Guid.TryParse(subClaim, out var userId) ? userId : Guid.Empty;
    }
}

public record PurchaseTicketRequest(Guid EventId, Guid UserId);