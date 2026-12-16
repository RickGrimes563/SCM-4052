
using ServiceA.Models;
using System.Collections.Concurrent;

namespace ServiceA.Data;

public class BookingRepository
{
    private static readonly ConcurrentDictionary<Guid, Booking> Bookings = new();

    public IEnumerable<Booking> GetAll()
    {
        return Bookings.Values;
    }

    public Booking? GetById(Guid id)
    {
        return Bookings.TryGetValue(id, out var booking) ? booking : null;
    }

    public void Add(Booking booking)
    {
        Bookings[booking.Id] = booking;
    }

    public bool Update(Guid id, Booking booking)
    {
        if (!Bookings.ContainsKey(id))
            return false;

        Bookings[id] = booking;
        return true;
    }

    public bool Delete(Guid id)
    {
        return Bookings.TryRemove(id, out _);
    }
}
