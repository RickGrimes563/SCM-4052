
using ServiceB;

namespace ServiceA.Services;

public class CapacityClientService
{
    private readonly Capacity.CapacityClient _client;

    public CapacityClientService(Capacity.CapacityClient client)
    {
        _client = client;
    }

    public async Task<AvailabilityResponse> GetAvailabilityAsync(string resourceId)
    {
        return await _client.GetAvailabilityAsync(
            new AvailabilityRequest
            {
                ResourceId = resourceId
            });
    }

    public async Task<CapacityChangeResponse> ReserveAsync(string resourceId, int seats)
    {
        return await _client.ReserveAsync(
            new CapacityChangeRequest
            {
                ResourceId = resourceId,
                Seats = seats
            });
    }

    public async Task<CapacityChangeResponse> ReleaseAsync(string resourceId, int seats)
    {
        return await _client.ReleaseAsync(
            new CapacityChangeRequest
            {
                ResourceId = resourceId,
                Seats = seats
            });
    }

    public async Task<CapacityChangeResponse> AdjustAsync(
        string resourceId,
        int oldSeats,
        int newSeats)
    {
        return await _client.AdjustAsync(
            new AdjustRequest
            {
                ResourceId = resourceId,
                OldSeats = oldSeats,
                NewSeats = newSeats
            });
    }
}
