using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Services;

public interface IListingReportService
{
    Task<ListingReportResult> SubmitAsync(int reporterId, CreateListingReportRequestDto request);

    Task<List<ListingReportDto>> GetAllAsync();

    Task<ListingReportReviewResult> MarkReviewedAsync(int reportId, string reviewMessage);
}
