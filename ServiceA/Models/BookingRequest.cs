
namespace ServiceA.Models;

public class BookingRequest
{
    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }
}
