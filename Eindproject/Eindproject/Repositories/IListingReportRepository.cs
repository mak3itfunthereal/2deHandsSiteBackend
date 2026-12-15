using Eindproject.DTOs;
using Eindproject.Models;

namespace Eindproject.Repositories;

public interface IListingReportRepository
{
    Task<bool> ListingExistsAsync(int listingId);

    Task<bool> ExistsAsync(int listingId, int reporterId);

    Task<bool> AddAsync(ListingReport report);

    Task<List<ListingReportDto>> GetAllAsync();

    Task<ListingReportReviewTarget?> GetReviewTargetAsync(int reportId);

    Task<bool> MarkReviewedAsync(int reportId, string reviewMessage);

    Task<bool> MarkReviewEmailSentAsync(int reportId);
}
