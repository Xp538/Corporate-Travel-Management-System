namespace TravelManagement.Api.Entities;

public class TravelSegment
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public TravelRequest TravelRequest { get; set; } = null!;
    public string Mode { get; set; } = string.Empty; // Flight, Train, Bus, Car, Other
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime DepartureAt { get; set; }
    public DateTime ArrivalAt { get; set; }
    public string? Notes { get; set; }
}

public class StayDetail
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public TravelRequest TravelRequest { get; set; } = null!;
    public string AccommodationName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public string? Notes { get; set; }
}
