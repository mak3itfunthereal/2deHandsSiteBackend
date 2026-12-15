using Eindproject.Models;

namespace Eindproject.Services;

public interface IOrderService
{
    Task<OrderCreateResult> CreateAsync(int buyerId, int listingId);
}
