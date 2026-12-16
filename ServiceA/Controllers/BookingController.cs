
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ServiceA.Data;
using ServiceA.Models;
using ServiceA.Services;
using Grpc.Core;

namespace ServiceA.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingController : ControllerBase
{
    private readonly BookingRepository _repository;
    private readonly CapacityClientService _capacityClient;
    private readonly WebSocketConnectionManager _webSocketManager;

    public BookingController(
        BookingRepository repository,
        CapacityClientService capacityClient,
        WebSocketConnectionManager webSocketManager)
    {
        _repository = repository;
        _capacityClient = capacityClient;
        _webSocketManager = webSocketManager;
    }

    [HttpGet]
    public IActionResult GetAll()
    {
        return Ok(_repository.GetAll());
    }

    [HttpGet("{id:guid}")]
    public IActionResult GetById(Guid id)
    {
        var booking = _repository.GetById(id);

        if (booking == null)
            return NotFound("Booking not found.");

        return Ok(booking);
    }

    [HttpPost]
    public async Task<IActionResult> Create(BookingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ResourceId))
            return BadRequest("Resource ID is required.");

        if (request.Seats < 1 || request.Seats > 3)
            return BadRequest("A booking must contain between 1 and 3 seats.");

        var booking = new Booking
        {
            ResourceId = request.ResourceId,
            Seats = request.Seats
        };

        try
        {
            var result = await _capacityClient.ReserveAsync(
                booking.ResourceId,
                booking.Seats,
                booking.Id.ToString());

            if (!result.Success)
                return BadRequest(result.Message);

            _repository.Add(booking);

            await _webSocketManager.BroadcastAsync(new
            {
                TransactionId = booking.Id,
                ResourceId = booking.ResourceId,
                EventType = "BookingCreated",
                RemainingCapacity = result.RemainingCapacity
            });

            return CreatedAtAction(
                nameof(GetById),
                new { id = booking.Id },
                booking);
        }
        catch (RpcException)
        {
            return StatusCode(503, "Capacity service is unavailable.");
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid id, BookingRequest request)
    {
        var booking = _repository.GetById(id);

        if (booking == null)
            return NotFound("Booking not found.");

        if (string.IsNullOrWhiteSpace(request.ResourceId))
            return BadRequest("Resource ID is required.");

        if (request.ResourceId != booking.ResourceId)
            return BadRequest("Changing the resource ID is not allowed.");

        if (request.Seats < 1 || request.Seats > 3)
            return BadRequest("A booking must contain between 1 and 3 seats.");

        try
        {
            var result = await _capacityClient.AdjustAsync(
                booking.ResourceId,
                booking.Seats,
                request.Seats,
                booking.Id.ToString());

            if (!result.Success)
                return BadRequest(result.Message);

            booking.Seats = request.Seats;
            _repository.Update(id, booking);

            await _webSocketManager.BroadcastAsync(new
            {
                TransactionId = booking.Id,
                ResourceId = booking.ResourceId,
                EventType = "BookingUpdated",
                RemainingCapacity = result.RemainingCapacity
            });

            return Ok(booking);
        }
        catch (RpcException)
        {
            return StatusCode(503, "Capacity service is unavailable.");
        }
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var booking = _repository.GetById(id);

        if (booking == null)
            return NotFound("Booking not found.");

        try
        {
            var result = await _capacityClient.ReleaseAsync(
                booking.ResourceId,
                booking.Seats,
                booking.Id.ToString());

            if (!result.Success)
                return BadRequest(result.Message);

            _repository.Delete(id);

            await _webSocketManager.BroadcastAsync(new
            {
                TransactionId = booking.Id,
                ResourceId = booking.ResourceId,
                EventType = "BookingCancelled",
                RemainingCapacity = result.RemainingCapacity
            });

            return Ok("Booking cancelled successfully.");
        }
        catch (RpcException)
        {
            return StatusCode(503, "Capacity service is unavailable.");
        }
    }
}
