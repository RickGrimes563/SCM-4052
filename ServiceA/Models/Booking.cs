
namespace ServiceA.Models;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string ResourceId { get; set; } = string.Empty;

    public int Seats { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string Status { get; set; } = "Confirmed";
}
