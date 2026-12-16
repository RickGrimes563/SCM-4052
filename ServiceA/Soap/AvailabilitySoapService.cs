
using CoreWCF;
using ServiceA.Services;

namespace ServiceA.Soap;

[ServiceContract]
public interface IAvailabilitySoapService
{
    [OperationContract]
    Task<int> GetAvailability(string resourceId);
}

public class AvailabilitySoapService : IAvailabilitySoapService
{
    private readonly CapacityClientService _capacityClient;

    public AvailabilitySoapService(CapacityClientService capacityClient)
    {
        _capacityClient = capacityClient;
    }

    public async Task<int> GetAvailability(string resourceId)
    {
        if (string.IsNullOrWhiteSpace(resourceId))
        {
            throw new FaultException("Resource ID is required.");
        }

        try
        {
            var result = await _capacityClient.GetAvailabilityAsync(resourceId);
            return result.RemainingCapacity;
        }
        catch (Grpc.Core.RpcException ex)
        {
            if (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
                throw new FaultException("Invalid resource ID.");

            throw new FaultException("Capacity service is unavailable.");
        }
    }
}
