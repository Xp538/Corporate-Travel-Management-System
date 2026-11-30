using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IItineraryService
{
    Task<ServiceResult<ItineraryResponseDto>> GetItineraryAsync(int travelRequestId, string currentUserId, bool isManagerOrFinanceOrAdmin);
    Task<ServiceResult<TravelSegmentDto>> AddSegmentAsync(int travelRequestId, string currentUserId, CreateTravelSegmentDto dto);
    Task<ServiceResult<TravelSegmentDto>> UpdateSegmentAsync(int travelRequestId, int segmentId, string currentUserId, UpdateTravelSegmentDto dto);
    Task<ServiceResult> DeleteSegmentAsync(int travelRequestId, int segmentId, string currentUserId);
    Task<ServiceResult<StayDetailDto>> AddStayAsync(int travelRequestId, string currentUserId, CreateStayDetailDto dto);
    Task<ServiceResult<StayDetailDto>> UpdateStayAsync(int travelRequestId, int stayId, string currentUserId, UpdateStayDetailDto dto);
    Task<ServiceResult> DeleteStayAsync(int travelRequestId, int stayId, string currentUserId);
}

public class ItineraryService : IItineraryService
{
    private const int TripDateBufferDays = 2;

    private readonly IItineraryRepository _itineraryRepository;
    private readonly ITravelRequestRepository _travelRequestRepository;
    private readonly IAuditService _auditService;

    public ItineraryService(
        IItineraryRepository itineraryRepository,
        ITravelRequestRepository travelRequestRepository,
        IAuditService auditService)
    {
        _itineraryRepository = itineraryRepository;
        _travelRequestRepository = travelRequestRepository;
        _auditService = auditService;
    }

    public async Task<ServiceResult<ItineraryResponseDto>> GetItineraryAsync(int travelRequestId, string currentUserId, bool isManagerOrFinanceOrAdmin)
    {
        var request = await _travelRequestRepository.GetByIdAsync(travelRequestId);
        if (request == null)
        {
            return ServiceResult<ItineraryResponseDto>.NotFound($"Travel request #{travelRequestId} not found.");
        }

        if (!isManagerOrFinanceOrAdmin && request.EmployeeId != currentUserId)
        {
            return ServiceResult<ItineraryResponseDto>.Forbidden();
        }

        var segments = await _itineraryRepository.GetSegmentsByRequestIdAsync(travelRequestId);
        var stays = await _itineraryRepository.GetStaysByRequestIdAsync(travelRequestId);

        var segmentDtos = segments.Select(s => new TravelSegmentDto
        {
            Id = s.Id,
            TravelRequestId = s.TravelRequestId,
            Mode = s.Mode,
            Origin = s.Origin,
            Destination = s.Destination,
            DepartureAt = s.DepartureAt,
            ArrivalAt = s.ArrivalAt,
            Notes = s.Notes
        }).ToList();

        var stayDtos = stays.Select(s => new StayDetailDto
        {
            Id = s.Id,
            TravelRequestId = s.TravelRequestId,
            AccommodationName = s.AccommodationName,
            Address = s.Address,
            CheckInDate = s.CheckInDate,
            CheckOutDate = s.CheckOutDate,
            Notes = s.Notes
        }).ToList();

        return ServiceResult<ItineraryResponseDto>.Success(new ItineraryResponseDto
        {
            TravelRequestId = travelRequestId,
            Segments = segmentDtos,
            Stays = stayDtos
        });
    }

    public async Task<ServiceResult<TravelSegmentDto>> AddSegmentAsync(int travelRequestId, string currentUserId, CreateTravelSegmentDto dto)
    {
        if (dto.ArrivalAt < dto.DepartureAt)
        {
            return ServiceResult<TravelSegmentDto>.BadRequest("Arrival date/time cannot be earlier than departure date/time.");
        }

        var validateResult = await ValidateEditableRequestAsync(travelRequestId, currentUserId);
        if (!validateResult.IsSuccess)
        {
            return MapFailure<TravelSegmentDto>(validateResult);
        }

        var dateError = ValidateWithinTripDates(
            validateResult.Data!,
            DateOnly.FromDateTime(dto.DepartureAt),
            DateOnly.FromDateTime(dto.ArrivalAt),
            "Segment");
        if (dateError != null)
        {
            return ServiceResult<TravelSegmentDto>.BadRequest(dateError);
        }

        var segment = new TravelSegment
        {
            TravelRequestId = travelRequestId,
            Mode = dto.Mode.Trim(),
            Origin = dto.Origin.Trim(),
            Destination = dto.Destination.Trim(),
            DepartureAt = dto.DepartureAt,
            ArrivalAt = dto.ArrivalAt,
            Notes = dto.Notes?.Trim()
        };

        await _itineraryRepository.AddSegmentAsync(segment);
        await _itineraryRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "ADD_SEGMENT",
            "TravelSegment",
            segment.Id.ToString(),
            $"Added {segment.Mode} segment from {segment.Origin} to {segment.Destination} for request #{travelRequestId}");

        var resultDto = new TravelSegmentDto
        {
            Id = segment.Id,
            TravelRequestId = segment.TravelRequestId,
            Mode = segment.Mode,
            Origin = segment.Origin,
            Destination = segment.Destination,
            DepartureAt = segment.DepartureAt,
            ArrivalAt = segment.ArrivalAt,
            Notes = segment.Notes
        };

        return ServiceResult<TravelSegmentDto>.Success(resultDto);
    }

    public async Task<ServiceResult<TravelSegmentDto>> UpdateSegmentAsync(int travelRequestId, int segmentId, string currentUserId, UpdateTravelSegmentDto dto)
    {
        if (dto.ArrivalAt < dto.DepartureAt)
        {
            return ServiceResult<TravelSegmentDto>.BadRequest("Arrival date/time cannot be earlier than departure date/time.");
        }

        var validateResult = await ValidateEditableRequestAsync(travelRequestId, currentUserId);
        if (!validateResult.IsSuccess)
        {
            return MapFailure<TravelSegmentDto>(validateResult);
        }

        var dateError = ValidateWithinTripDates(
            validateResult.Data!,
            DateOnly.FromDateTime(dto.DepartureAt),
            DateOnly.FromDateTime(dto.ArrivalAt),
            "Segment");
        if (dateError != null)
        {
            return ServiceResult<TravelSegmentDto>.BadRequest(dateError);
        }

        var segment = await _itineraryRepository.GetSegmentByIdAsync(segmentId, travelRequestId);
        if (segment == null)
        {
            return ServiceResult<TravelSegmentDto>.NotFound($"Travel segment #{segmentId} not found for request #{travelRequestId}.");
        }

        segment.Mode = dto.Mode.Trim();
        segment.Origin = dto.Origin.Trim();
        segment.Destination = dto.Destination.Trim();
        segment.DepartureAt = dto.DepartureAt;
        segment.ArrivalAt = dto.ArrivalAt;
        segment.Notes = dto.Notes?.Trim();

        await _itineraryRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "UPDATE_SEGMENT",
            "TravelSegment",
            segment.Id.ToString(),
            $"Updated {segment.Mode} segment from {segment.Origin} to {segment.Destination} for request #{travelRequestId}");

        var resultDto = new TravelSegmentDto
        {
            Id = segment.Id,
            TravelRequestId = segment.TravelRequestId,
            Mode = segment.Mode,
            Origin = segment.Origin,
            Destination = segment.Destination,
            DepartureAt = segment.DepartureAt,
            ArrivalAt = segment.ArrivalAt,
            Notes = segment.Notes
        };

        return ServiceResult<TravelSegmentDto>.Success(resultDto);
    }

    public async Task<ServiceResult> DeleteSegmentAsync(int travelRequestId, int segmentId, string currentUserId)
    {
        var validateResult = await ValidateEditableRequestAsync(travelRequestId, currentUserId);
        if (!validateResult.IsSuccess)
        {
            return ToFailureResult(validateResult);
        }

        var segment = await _itineraryRepository.GetSegmentByIdAsync(segmentId, travelRequestId);
        if (segment == null)
        {
            return ServiceResult.NotFound($"Travel segment #{segmentId} not found for request #{travelRequestId}.");
        }

        _itineraryRepository.DeleteSegment(segment);
        await _itineraryRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "DELETE_SEGMENT",
            "TravelSegment",
            segmentId.ToString(),
            $"Deleted segment #{segmentId} from request #{travelRequestId}");

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<StayDetailDto>> AddStayAsync(int travelRequestId, string currentUserId, CreateStayDetailDto dto)
    {
        if (dto.CheckOutDate < dto.CheckInDate)
        {
            return ServiceResult<StayDetailDto>.BadRequest("Check-out date cannot be earlier than check-in date.");
        }

        var validateResult = await ValidateEditableRequestAsync(travelRequestId, currentUserId);
        if (!validateResult.IsSuccess)
        {
            return MapFailure<StayDetailDto>(validateResult);
        }

        var dateError = ValidateWithinTripDates(
            validateResult.Data!,
            dto.CheckInDate,
            dto.CheckOutDate,
            "Stay");
        if (dateError != null)
        {
            return ServiceResult<StayDetailDto>.BadRequest(dateError);
        }

        var stay = new StayDetail
        {
            TravelRequestId = travelRequestId,
            AccommodationName = dto.AccommodationName.Trim(),
            Address = dto.Address?.Trim(),
            CheckInDate = dto.CheckInDate,
            CheckOutDate = dto.CheckOutDate,
            Notes = dto.Notes?.Trim()
        };

        await _itineraryRepository.AddStayAsync(stay);
        await _itineraryRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "ADD_STAY",
            "StayDetail",
            stay.Id.ToString(),
            $"Added stay at {stay.AccommodationName} for request #{travelRequestId}");

        var resultDto = new StayDetailDto
        {
            Id = stay.Id,
            TravelRequestId = stay.TravelRequestId,
            AccommodationName = stay.AccommodationName,
            Address = stay.Address,
            CheckInDate = stay.CheckInDate,
            CheckOutDate = stay.CheckOutDate,
            Notes = stay.Notes
        };

        return ServiceResult<StayDetailDto>.Success(resultDto);
    }

    public async Task<ServiceResult<StayDetailDto>> UpdateStayAsync(int travelRequestId, int stayId, string currentUserId, UpdateStayDetailDto dto)
    {
        if (dto.CheckOutDate < dto.CheckInDate)
        {
            return ServiceResult<StayDetailDto>.BadRequest("Check-out date cannot be earlier than check-in date.");
        }

        var validateResult = await ValidateEditableRequestAsync(travelRequestId, currentUserId);
        if (!validateResult.IsSuccess)
        {
            return MapFailure<StayDetailDto>(validateResult);
        }

        var dateError = ValidateWithinTripDates(
            validateResult.Data!,
            dto.CheckInDate,
            dto.CheckOutDate,
            "Stay");
        if (dateError != null)
        {
            return ServiceResult<StayDetailDto>.BadRequest(dateError);
        }

        var stay = await _itineraryRepository.GetStayByIdAsync(stayId, travelRequestId);
        if (stay == null)
        {
            return ServiceResult<StayDetailDto>.NotFound($"Stay detail #{stayId} not found for request #{travelRequestId}.");
        }

        stay.AccommodationName = dto.AccommodationName.Trim();
        stay.Address = dto.Address?.Trim();
        stay.CheckInDate = dto.CheckInDate;
        stay.CheckOutDate = dto.CheckOutDate;
        stay.Notes = dto.Notes?.Trim();

        await _itineraryRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "UPDATE_STAY",
            "StayDetail",
            stay.Id.ToString(),
            $"Updated stay at {stay.AccommodationName} for request #{travelRequestId}");

        var resultDto = new StayDetailDto
        {
            Id = stay.Id,
            TravelRequestId = stay.TravelRequestId,
            AccommodationName = stay.AccommodationName,
            Address = stay.Address,
            CheckInDate = stay.CheckInDate,
            CheckOutDate = stay.CheckOutDate,
            Notes = stay.Notes
        };

        return ServiceResult<StayDetailDto>.Success(resultDto);
    }

    public async Task<ServiceResult> DeleteStayAsync(int travelRequestId, int stayId, string currentUserId)
    {
        var validateResult = await ValidateEditableRequestAsync(travelRequestId, currentUserId);
        if (!validateResult.IsSuccess)
        {
            return ToFailureResult(validateResult);
        }

        var stay = await _itineraryRepository.GetStayByIdAsync(stayId, travelRequestId);
        if (stay == null)
        {
            return ServiceResult.NotFound($"Stay detail #{stayId} not found for request #{travelRequestId}.");
        }

        _itineraryRepository.DeleteStay(stay);
        await _itineraryRepository.SaveChangesAsync();

        await _auditService.LogAsync(
            currentUserId,
            "DELETE_STAY",
            "StayDetail",
            stayId.ToString(),
            $"Deleted stay #{stayId} from request #{travelRequestId}");

        return ServiceResult.Success();
    }


    // Shared guard used by all Add/Update/Delete methods: checks that the travel request exists, belongs to currentUserId, and is in Approved status.
    private async Task<ServiceResult<TravelRequest>> ValidateEditableRequestAsync(int travelRequestId, string currentUserId)
    {
        var request = await _travelRequestRepository.GetByIdAsync(travelRequestId);
        if (request == null)
        {
            return ServiceResult<TravelRequest>.NotFound($"Travel request #{travelRequestId} not found.");
        }

        if (request.EmployeeId != currentUserId)
        {
            return ServiceResult<TravelRequest>.Forbidden();
        }

        if (request.Status != RequestStatuses.Approved)
        {
            return ServiceResult<TravelRequest>.BadRequest($"Itinerary items can only be managed for approved travel requests. Current status is '{request.Status}'.");
        }

        return ServiceResult<TravelRequest>.Success(request);
    }

    private static string? ValidateWithinTripDates(TravelRequest request, DateOnly startDate, DateOnly endDate, string itemLabel)
    {
        var minAllowedDate = request.DepartureDate.AddDays(-TripDateBufferDays);
        var maxAllowedDate = request.ReturnDate.AddDays(TripDateBufferDays);

        if (startDate < minAllowedDate || endDate > maxAllowedDate)
        {
            return $"{itemLabel} dates ({startDate:yyyy-MM-dd} to {endDate:yyyy-MM-dd}) must fall within the approved travel request dates ({minAllowedDate:yyyy-MM-dd} to {maxAllowedDate:yyyy-MM-dd}, including a {TripDateBufferDays}-day buffer on both ends).";
        }

        return null;
    }

    private static ServiceResult<T> MapFailure<T>(ServiceResult<TravelRequest> result) =>
        result.ResultType switch
        {
            ServiceResultType.NotFound => ServiceResult<T>.NotFound(result.ErrorMessage ?? string.Empty),
            ServiceResultType.Forbidden => ServiceResult<T>.Forbidden(result.ErrorMessage),
            _ => ServiceResult<T>.BadRequest(result.ErrorMessage ?? string.Empty)
        };

    private static ServiceResult ToFailureResult(ServiceResult<TravelRequest> result) =>
        result.ResultType switch
        {
            ServiceResultType.NotFound => ServiceResult.NotFound(result.ErrorMessage ?? string.Empty),
            ServiceResultType.Forbidden => ServiceResult.Forbidden(result.ErrorMessage),
            _ => ServiceResult.BadRequest(result.ErrorMessage ?? string.Empty)
        };
}
