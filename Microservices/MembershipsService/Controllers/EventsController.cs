using BuildingBlocks.Messaging;
using MembershipsService.Events;
using Microsoft.AspNetCore.Mvc;

namespace MembershipsService.Controllers;

/// <summary>
/// Receives integration events from the outboxes of UsersService and GroupsService.
/// Internal: the API gateway does not route /internal, so clients cannot call it.
/// </summary>
[ApiController]
[Route("internal/events")]
[Tags("Internal events")]
public class EventsController : ControllerBase
{
    private readonly MembershipEventHandler _handler;

    public EventsController(MembershipEventHandler handler)
    {
        _handler = handler;
    }

    /// <summary>Handles one event (UserDeleted, GroupCreated, GroupDeleted). Repeated deliveries are ignored.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Receive(EventEnvelope envelope)
    {
        if (!await _handler.HandleAsync(envelope))
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Unknown event",
                detail: $"Event type {envelope.Type} is not supported.");
        }

        return Accepted();
    }
}
