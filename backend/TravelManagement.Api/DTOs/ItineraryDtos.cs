using System.ComponentModel.DataAnnotations;

namespace TravelManagement.Api.DTOs;

public class TravelSegmentDto
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public string Mode { get; set; } = string.Empty;
    public string Origin { get; set; } = string.Empty;
    public string Destination { get; set; } = string.Empty;
    public DateTime DepartureAt { get; set; }
    public DateTime ArrivalAt { get; set; }
    public string? Notes { get; set; }
}

public class CreateTravelSegmentDto
{
    [Required]
    [MaxLength(50)]
    public string Mode { get; set; } = string.Empty; // Flight, Train, Bus, Car, Other

    [Required]
    [MaxLength(200)]
    public string Origin { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Destination { get; set; } = string.Empty;

    [Required]
    public DateTime DepartureAt { get; set; }

    [Required]
    public DateTime ArrivalAt { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class UpdateTravelSegmentDto
{
    [Required]
    [MaxLength(50)]
    public string Mode { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Origin { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Destination { get; set; } = string.Empty;

    [Required]
    public DateTime DepartureAt { get; set; }

    [Required]
    public DateTime ArrivalAt { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class StayDetailDto
{
    public int Id { get; set; }
    public int TravelRequestId { get; set; }
    public string AccommodationName { get; set; } = string.Empty;
    public string? Address { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public string? Notes { get; set; }
}

public class CreateStayDetailDto
{
    [Required]
    [MaxLength(200)]
    public string AccommodationName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    [Required]
    public DateOnly CheckInDate { get; set; }

    [Required]
    public DateOnly CheckOutDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class UpdateStayDetailDto
{
    [Required]
    [MaxLength(200)]
    public string AccommodationName { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    [Required]
    public DateOnly CheckInDate { get; set; }

    [Required]
    public DateOnly CheckOutDate { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }
}

public class ItineraryResponseDto
{
    public int TravelRequestId { get; set; }
    public List<TravelSegmentDto> Segments { get; set; } = new();
    public List<StayDetailDto> Stays { get; set; } = new();
}
