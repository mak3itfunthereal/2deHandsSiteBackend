using Eindproject.DTOs;

namespace Eindproject.Models;

public enum OrderCreateStatus
{
    Created,
    ListingNotFound,
    ListingUnavailable,
    CannotBuyOwnListing
}

public record OrderCreateResult(OrderCreateStatus Status, OrderDto? Order = null);
