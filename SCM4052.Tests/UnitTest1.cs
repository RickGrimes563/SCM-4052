
using ServiceB;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SCM4052.Tests;

public class CapacityGrpcServiceTests
{
    private readonly CapacityGrpcService _service = new();

    [Fact]
    public async Task Reserve_ValidBooking_ReducesCapacity()
    {
        CapacityGrpcService.Reset();

        var before = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R1" }, null!);

        var result = await _service.Reserve(
            new CapacityChangeRequest
            {
                ResourceId = "4052-R1",
                Seats = 2,
                BookingId = Guid.NewGuid().ToString()
            }, null!);

        var after = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R1" }, null!);

        Assert.True(result.Success);
        Assert.Equal(before.RemainingCapacity - 2, after.RemainingCapacity);
    }

    [Fact]
    public async Task Reserve_InsufficientCapacity_DoesNotChangeCapacity()
    {
        CapacityGrpcService.Reset();

        var before = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R2" }, null!);

        var result = await _service.Reserve(
            new CapacityChangeRequest
            {
                ResourceId = "4052-R2",
                Seats = 5000,
                BookingId = Guid.NewGuid().ToString()
            }, null!);

        var after = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R2" }, null!);

        Assert.False(result.Success);
        Assert.Equal(before.RemainingCapacity, after.RemainingCapacity);
    }

    [Fact]
    public async Task Release_SameBookingTwice_SecondReleaseFails()
    {
        CapacityGrpcService.Reset();

        string bookingId = Guid.NewGuid().ToString();

        await _service.Reserve(new CapacityChangeRequest
        {
            ResourceId = "4052-R3",
            Seats = 2,
            BookingId = bookingId
        }, null!);

        var first = await _service.Release(new CapacityChangeRequest
        {
            ResourceId = "4052-R3",
            Seats = 2,
            BookingId = bookingId
        }, null!);

        var beforeSecond = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R3" }, null!);

        var second = await _service.Release(new CapacityChangeRequest
        {
            ResourceId = "4052-R3",
            Seats = 2,
            BookingId = bookingId
        }, null!);

        var afterSecond = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R3" }, null!);

        Assert.True(first.Success);
        Assert.False(second.Success);
        Assert.Equal(beforeSecond.RemainingCapacity, afterSecond.RemainingCapacity);
    }

    [Fact]
    public async Task Adjust_ValidBooking_UpdatesCapacity()
    {
        CapacityGrpcService.Reset();

        string bookingId = Guid.NewGuid().ToString();

        await _service.Reserve(new CapacityChangeRequest
        {
            ResourceId = "4052-R1",
            Seats = 2,
            BookingId = bookingId
        }, null!);

        var before = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R1" }, null!);

        var result = await _service.Adjust(new AdjustRequest
        {
            ResourceId = "4052-R1",
            OldSeats = 2,
            NewSeats = 3,
            BookingId = bookingId
        }, null!);

        var after = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R1" }, null!);

        Assert.True(result.Success);
        Assert.Equal(before.RemainingCapacity - 1, after.RemainingCapacity);
    }

    [Fact]
    public async Task Adjust_InsufficientCapacity_DoesNotChangeCapacity()
    {
        CapacityGrpcService.Reset();

        string bookingId = Guid.NewGuid().ToString();

        await _service.Reserve(new CapacityChangeRequest
        {
            ResourceId = "4052-R2",
            Seats = 1,
            BookingId = bookingId
        }, null!);

        var before = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R2" }, null!);

        var result = await _service.Adjust(new AdjustRequest
        {
            ResourceId = "4052-R2",
            OldSeats = 1,
            NewSeats = 5000,
            BookingId = bookingId
        }, null!);

        var after = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R2" }, null!);

        Assert.False(result.Success);
        Assert.Equal(before.RemainingCapacity, after.RemainingCapacity);
    }

    [Fact]
    public async Task Reset_RestoresAllInitialCapacities()
    {
        CapacityGrpcService.Reset();

        await _service.Reserve(new CapacityChangeRequest
        {
            ResourceId = "4052-R1",
            Seats = 2,
            BookingId = Guid.NewGuid().ToString()
        }, null!);

        await _service.Reserve(new CapacityChangeRequest
        {
            ResourceId = "4052-R2",
            Seats = 3,
            BookingId = Guid.NewGuid().ToString()
        }, null!);

        CapacityGrpcService.Reset();

        var r1 = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R1" }, null!);

        var r2 = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R2" }, null!);

        var r3 = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R3" }, null!);

        Assert.Equal(4072, r1.RemainingCapacity);
        Assert.Equal(4077, r2.RemainingCapacity);
        Assert.Equal(4082, r3.RemainingCapacity);
    }

    [Fact]
    public async Task Reset_ClearsPreviousReservations()
    {
        CapacityGrpcService.Reset();

        string bookingId = Guid.NewGuid().ToString();

        await _service.Reserve(new CapacityChangeRequest
        {
            ResourceId = "4052-R1",
            Seats = 2,
            BookingId = bookingId
        }, null!);

        CapacityGrpcService.Reset();

        var release = await _service.Release(new CapacityChangeRequest
        {
            ResourceId = "4052-R1",
            Seats = 2,
            BookingId = bookingId
        }, null!);

        var availability = await _service.GetAvailability(
            new AvailabilityRequest { ResourceId = "4052-R1" }, null!);

        Assert.False(release.Success);
        Assert.Equal(4072, availability.RemainingCapacity);
    }
}
