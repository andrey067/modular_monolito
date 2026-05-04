using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Events.API.Application.Commands;
using Events.API.DTOs;

namespace Events.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<AttendanceDto>> Register([FromBody] RegisterAttendanceRequest request)
    {
        try
        {
            var userId = request.UserId != Guid.Empty ? request.UserId : GetUserIdFromClaims();
            var attendance = await _mediator.Send(new RegisterAttendanceCommand(request.EventId, userId));
            return Ok(attendance);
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

public record RegisterAttendanceRequest(Guid EventId, Guid UserId);