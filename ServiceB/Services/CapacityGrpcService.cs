
using Grpc.Core;

namespace ServiceB;

public class CapacityGrpcService : Capacity.CapacityBase
{
    private static readonly object _lock = new();

    private static readonly Dictionary<string, int> InitialCapacities = new()
    {
        ["4052-R1"] = 4072,
        ["4052-R2"] = 4077,
        ["4052-R3"] = 4082
    };

    private static readonly Dictionary<string, int> Capacities =
        new(InitialCapacities);

    public override Task<AvailabilityResponse> GetAvailability(
        AvailabilityRequest request,
        ServerCallContext context)
    {
        lock (_lock)
        {
            if (!Capacities.TryGetValue(request.ResourceId, out int remaining))
                throw new RpcException(new Status(
                    StatusCode.NotFound, "Resource not found."));

            return Task.FromResult(new AvailabilityResponse
            {
                ResourceId = request.ResourceId,
                RemainingCapacity = remaining
            });
        }
    }

    public override Task<CapacityChangeResponse> Reserve(
        CapacityChangeRequest request,
        ServerCallContext context)
    {
        lock (_lock)
        {
            if (request.Seats <= 0)
                return Task.FromResult(Failure("Seats must be positive."));

            if (!Capacities.TryGetValue(request.ResourceId, out int remaining))
                return Task.FromResult(Failure("Resource not found."));

            if (request.Seats > remaining)
                return Task.FromResult(Failure("Insufficient capacity."));

            Capacities[request.ResourceId] -= request.Seats;

            return Task.FromResult(Success(
                "Reservation successful.", Capacities[request.ResourceId]));
        }
    }

    public override Task<CapacityChangeResponse> Release(
        CapacityChangeRequest request,
        ServerCallContext context)
    {
        lock (_lock)
        {
            if (request.Seats <= 0)
                return Task.FromResult(Failure("Seats must be positive."));

            if (!Capacities.TryGetValue(request.ResourceId, out int remaining))
                return Task.FromResult(Failure("Resource not found."));

            if (request.Seats > InitialCapacities[request.ResourceId] - remaining)
                return Task.FromResult(Failure("Release exceeds reserved capacity."));

            Capacities[request.ResourceId] += request.Seats;

            return Task.FromResult(Success(
                "Capacity released.", Capacities[request.ResourceId]));
        }
    }

    public override Task<CapacityChangeResponse> Adjust(
        AdjustRequest request,
        ServerCallContext context)
    {
        lock (_lock)
        {
            if (request.OldSeats <= 0 || request.NewSeats <= 0)
                return Task.FromResult(Failure("Seat counts must be positive."));

            if (!Capacities.TryGetValue(request.ResourceId, out int remaining))
                return Task.FromResult(Failure("Resource not found."));

            int difference = request.NewSeats - request.OldSeats;

            if (difference > remaining)
                return Task.FromResult(Failure("Insufficient capacity."));

            int updated = remaining - difference;

            if (updated > InitialCapacities[request.ResourceId])
                return Task.FromResult(Failure("Invalid capacity adjustment."));

            Capacities[request.ResourceId] = updated;

            return Task.FromResult(Success(
                "Capacity adjusted.", updated));
        }
    }

    private static CapacityChangeResponse Success(string message, int remaining)
    {
        return new CapacityChangeResponse
        {
            Success = true,
            Message = message,
            RemainingCapacity = remaining
        };
    }

    private static CapacityChangeResponse Failure(string message)
    {
        return new CapacityChangeResponse
        {
            Success = false,
            Message = message
        };
    }
}
