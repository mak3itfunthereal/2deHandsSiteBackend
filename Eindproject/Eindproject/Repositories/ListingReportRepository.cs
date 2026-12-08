using Eindproject.Data;
using Eindproject.DTOs;
using Eindproject.Models;
using Microsoft.EntityFrameworkCore;

namespace Eindproject.Repositories;

public class ListingReportRepository(ApplicationDbContext context) : IListingReportRepository
{
    public async Task<bool> ListingExistsAsync(int listingId)
    {
        var count = await context.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM listings WHERE id = {listingId}")
            .SingleAsync();
        return count > 0;
    }

    public Task<bool> ExistsAsync(int listingId, int reporterId)
    {
        return context.Set<ListingReport>()
            .AnyAsync(report => report.ListingId == listingId && report.ReporterId == reporterId);
    }

    public async Task<bool> AddAsync(ListingReport report)
    {
        context.Set<ListingReport>().Add(report);

        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            context.Entry(report).State = EntityState.Detached;
            return false;
        }
    }

    public Task<List<ListingReportDto>> GetAllAsync()
    {
        return context.Set<ListingReport>()
            .AsNoTracking()
            .OrderByDescending(report => report.CreatedAt)
            .Join(
                context.Users,
                report => report.ReporterId,
                user => user.Id,
                (report, user) => new ListingReportDto
                {
                    Id = report.Id,
                    ListingId = report.ListingId,
                    ReporterId = report.ReporterId,
                    ReporterName = user.Username,
                    Reason = report.Reason,
                    Status = report.Status,
                    CreatedAt = DateTime.SpecifyKind(report.CreatedAt, DateTimeKind.Utc),
                    ReviewMessage = report.ReviewMessage,
                    ReviewEmailSent = report.ReviewEmailSent
                })
            .ToListAsync();
    }

    public async Task<ListingReportReviewTarget?> GetReviewTargetAsync(int reportId)
    {
        return await context.Set<ListingReport>()
            .Where(report => report.Id == reportId)
            .Join(
                context.Users,
                report => report.ReporterId,
                user => user.Id,
                (report, user) => new ListingReportReviewTarget(
                    report.ListingId,
                    user.Email,
                    report.Status,
                    report.ReviewMessage,
                    report.ReviewEmailSent))
            .SingleOrDefaultAsync();
    }

    public async Task<bool> MarkReviewedAsync(int reportId, string reviewMessage)
    {
        var report = await context.Set<ListingReport>().SingleOrDefaultAsync(item => item.Id == reportId);
        if (report is null)
        {
            return false;
        }

        report.Status = "reviewed";
        report.ReviewMessage = reviewMessage;
        await context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> MarkReviewEmailSentAsync(int reportId)
    {
        var report = await context.Set<ListingReport>().SingleOrDefaultAsync(item => item.Id == reportId);
        if (report is null)
        {
            return false;
        }

        report.ReviewEmailSent = true;
        await context.SaveChangesAsync();
        return true;
    }
}
