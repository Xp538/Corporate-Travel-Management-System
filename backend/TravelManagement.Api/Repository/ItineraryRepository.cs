using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IItineraryRepository
{
    Task<List<TravelSegment>> GetSegmentsByRequestIdAsync(int travelRequestId);
    Task<List<StayDetail>> GetStaysByRequestIdAsync(int travelRequestId);
    Task<TravelSegment?> GetSegmentByIdAsync(int segmentId, int travelRequestId);
    Task<StayDetail?> GetStayByIdAsync(int stayId, int travelRequestId);
    Task AddSegmentAsync(TravelSegment segment);
    void DeleteSegment(TravelSegment segment);
    Task AddStayAsync(StayDetail stay);
    void DeleteStay(StayDetail stay);
    Task SaveChangesAsync();
}

public class ItineraryRepository : IItineraryRepository
{
    private readonly ApplicationDbContext _context;

    public ItineraryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<TravelSegment>> GetSegmentsByRequestIdAsync(int travelRequestId)
    {
        return await _context.TravelSegments
            .Where(s => s.TravelRequestId == travelRequestId)
            .OrderBy(s => s.DepartureAt)
            .ToListAsync();
    }

    public async Task<List<StayDetail>> GetStaysByRequestIdAsync(int travelRequestId)
    {
        return await _context.StayDetails
            .Where(s => s.TravelRequestId == travelRequestId)
            .OrderBy(s => s.CheckInDate)
            .ToListAsync();
    }

    public async Task<TravelSegment?> GetSegmentByIdAsync(int segmentId, int travelRequestId)
    {
        return await _context.TravelSegments
            .FirstOrDefaultAsync(s => s.Id == segmentId && s.TravelRequestId == travelRequestId);
    }

    public async Task<StayDetail?> GetStayByIdAsync(int stayId, int travelRequestId)
    {
        return await _context.StayDetails
            .FirstOrDefaultAsync(s => s.Id == stayId && s.TravelRequestId == travelRequestId);
    }

    public async Task AddSegmentAsync(TravelSegment segment)
    {
        await _context.TravelSegments.AddAsync(segment);
    }

    public void DeleteSegment(TravelSegment segment)
    {
        _context.TravelSegments.Remove(segment);
    }

    public async Task AddStayAsync(StayDetail stay)
    {
        await _context.StayDetails.AddAsync(stay);
    }

    public void DeleteStay(StayDetail stay)
    {
        _context.StayDetails.Remove(stay);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
