using System.Globalization;
using System.Text.RegularExpressions;
using Eindproject.DTOs;
using Eindproject.Models;
using Eindproject.Repositories;

namespace Eindproject.Services;

public partial class ChatService(
    IChatRepository chatRepository,
    IProductRepository productRepository,
    IImageStorageService imageStorageService,
    IOutbidNotificationService outbidNotificationService)
    : IChatService
{
    private const int MaxMessageLength = 4000;

    public async Task<IReadOnlyList<ConversationDto>> GetConversationsAsync(
        int? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        await productRepository.EnsureSeedDataAsync(cancellationToken);
        await chatRepository.EnsureSeedConversationsAsync(cancellationToken);

        int? resolvedParticipantId = currentUserId.HasValue
            ? await chatRepository.ResolveUserIdAsync(currentUserId, cancellationToken)
            : null;

        var conversations = await chatRepository.GetAllAsync(resolvedParticipantId, cancellationToken);
        var viewerId = resolvedParticipantId ?? await chatRepository.ResolveUserIdAsync(null, cancellationToken);
        var activeOrders = await chatRepository.GetActiveOrdersByListingAsync(
            conversations.Select(c => c.ListingId),
            cancellationToken);

        return conversations
            .Select(c => MapToDto(c, viewerId, activeOrders.GetValueOrDefault(c.ListingId)))
            .ToList();
    }

    public async Task<ConversationDto?> GetConversationByIdAsync(
        int conversationId,
        int? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        var conversation = await chatRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        var viewerId = currentUserId ?? conversation.BuyerId;
        var orders = await chatRepository.GetActiveOrdersByListingAsync([conversation.ListingId], cancellationToken);
        return MapToDto(conversation, viewerId, orders.GetValueOrDefault(conversation.ListingId));
    }

    public async Task<ConversationDto?> StartOrGetConversationAsync(
        CreateConversationRequestDto request,
        int? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.ListingId <= 0)
        {
            throw new ArgumentException("ListingId must be a valid positive integer.", nameof(request));
        }

        await productRepository.EnsureSeedDataAsync(cancellationToken);
        var buyerId = await chatRepository.ResolveUserIdAsync(currentUserId, cancellationToken);
        var conversation = await chatRepository.GetOrCreateForListingAsync(
            request.ListingId,
            buyerId,
            cancellationToken);

        if (conversation is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(request.InitialMessage))
        {
            return await SendMessageAsync(
                conversation.Id,
                new SendMessageRequestDto
                {
                    Text = request.InitialMessage,
                    Sender = "me",
                    OfferAmount = request.OfferAmount
                },
                buyerId,
                cancellationToken);
        }

        var orders = await chatRepository.GetActiveOrdersByListingAsync([conversation.ListingId], cancellationToken);
        return MapToDto(conversation, buyerId, orders.GetValueOrDefault(conversation.ListingId));
    }

    public async Task<ConversationDto?> SendMessageAsync(
        int conversationId,
        SendMessageRequestDto request,
        int? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var body = (request.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Message text cannot be empty.", nameof(request));
        }

        if (body.Length > MaxMessageLength)
        {
            body = body[..MaxMessageLength];
        }

        var existing = await chatRepository.GetByIdAsync(conversationId, cancellationToken);
        if (existing is null)
        {
            return null;
        }

        var viewerId = await chatRepository.ResolveUserIdAsync(currentUserId, cancellationToken);
        int senderId;
        if (string.Equals(request.Sender, "them", StringComparison.OrdinalIgnoreCase))
        {
            // When simulating the counterparty, pick the opposite party when distinct
            senderId = existing.Listing != null && existing.Listing.SellerId != viewerId
                ? existing.Listing.SellerId
                : existing.BuyerId;
        }
        else
        {
            senderId = viewerId;
        }

        var offerAmount = ResolveOfferAmount(request.OfferAmount, body);

        var updated = await chatRepository.AddMessageAsync(
            conversationId,
            senderId,
            body,
            offerAmount,
            cancellationToken);

        if (updated is null)
        {
            return null;
        }

        // Persist formal offer in dbo.bids if not already added in the last few seconds and trigger outbid detection
        if (offerAmount.HasValue && offerAmount.Value > 0 && existing.Listing is not null)
        {
            await EnsureOfferRecordedAsBidAsync(existing.Listing, senderId, offerAmount.Value, cancellationToken);
        }

        var orders = await chatRepository.GetActiveOrdersByListingAsync([updated.ListingId], cancellationToken);
        return MapToDto(updated, viewerId, orders.GetValueOrDefault(updated.ListingId));
    }

    public async Task<ConversationDto?> UpdateOfferStatusAsync(
        int conversationId,
        UpdateOfferStatusRequestDto request,
        int? actorUserId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var status = (request.Status ?? string.Empty).Trim().ToLowerInvariant();
        if (status is not ("accepted" or "rejected"))
        {
            throw new ArgumentException("Offer status must be either 'accepted' or 'rejected'.", nameof(request));
        }

        var conversation = await chatRepository.GetByIdAsync(conversationId, cancellationToken);
        if (conversation is null)
        {
            return null;
        }

        if (actorUserId.HasValue && conversation.Listing != null && conversation.Listing.SellerId != actorUserId.Value)
        {
            throw new UnauthorizedAccessException("Only the seller of this listing can accept or decline offers.");
        }

        var resolvedAmount = request.Amount;
        if (!resolvedAmount.HasValue || resolvedAmount.Value <= 0)
        {
            resolvedAmount = conversation.Messages
                .Where(m => m.OfferAmount.HasValue && m.OfferAmount.Value > 0)
                .OrderByDescending(m => m.SentAt)
                .Select(m => m.OfferAmount)
                .FirstOrDefault()
                ?? conversation.Listing?.Bids
                    .Where(b => b.Status == "active")
                    .OrderByDescending(b => b.Amount)
                    .Select(b => (decimal?)b.Amount)
                    .FirstOrDefault();
        }

        if (!resolvedAmount.HasValue || resolvedAmount.Value <= 0)
        {
            throw new ArgumentException("No valid offer amount found to accept or reject.");
        }

        var actorId = actorUserId ?? conversation.Listing?.SellerId ?? conversation.BuyerId;
        var viewerId = actorUserId ?? conversation.BuyerId;
        var priceText = resolvedAmount.Value == Math.Truncate(resolvedAmount.Value)
            ? $"{(int)resolvedAmount.Value}"
            : $"{resolvedAmount.Value:0.00}";

        if (status == "accepted")
        {
            await chatRepository.LockAcceptedOfferAsync(
                conversation.ListingId,
                conversation.BuyerId,
                resolvedAmount.Value,
                cancellationToken);

            await chatRepository.AddMessageAsync(
                conversationId,
                actorId,
                $"Agreed! I accept your offer of €{priceText}. You can now check out safely with Buyer Protection.",
                resolvedAmount.Value,
                cancellationToken);
        }
        else
        {
            await chatRepository.RejectOfferAsync(
                conversation.ListingId,
                conversation.BuyerId,
                resolvedAmount.Value,
                cancellationToken);

            await chatRepository.AddMessageAsync(
                conversationId,
                actorId,
                $"Thanks for your offer of €{priceText}, however I have declined it for now.",
                null,
                cancellationToken);
        }

        var reloaded = await chatRepository.GetByIdAsync(conversationId, cancellationToken);
        if (reloaded is null)
        {
            return null;
        }

        var orders = await chatRepository.GetActiveOrdersByListingAsync([reloaded.ListingId], cancellationToken);
        return MapToDto(reloaded, viewerId, orders.GetValueOrDefault(reloaded.ListingId));
    }

    private async Task EnsureOfferRecordedAsBidAsync(
        Listing listing,
        int bidderId,
        decimal offerAmount,
        CancellationToken cancellationToken)
    {
        if (string.Equals(listing.Status, "sold", StringComparison.OrdinalIgnoreCase) || !listing.AllowBidding)
        {
            return;
        }

        var duplicateRecent = listing.Bids.Any(b =>
            b.BidderId == bidderId &&
            b.Amount == offerAmount &&
            (DateTime.UtcNow - DateTime.SpecifyKind(b.CreatedAt, DateTimeKind.Utc)).TotalSeconds < 20);

        if (duplicateRecent)
        {
            return;
        }

        var previousTopBid = listing.Bids
            .Where(b => string.Equals(b.Status, "active", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(b => b.Amount)
            .ThenBy(b => b.CreatedAt)
            .FirstOrDefault();

        await productRepository.AddBidAsync(listing.Id, bidderId, offerAmount, cancellationToken);
        await outbidNotificationService.NotifyIfOutbidAsync(
            listing,
            previousTopBid,
            offerAmount,
            bidderId,
            cancellationToken);
    }

    private ConversationDto MapToDto(Conversation conversation, int viewerUserId, Order? activeOrder)
    {
        var listing = conversation.Listing;
        var orderedMessages = conversation.Messages
            .OrderBy(m => m.SentAt)
            .ThenBy(m => m.Id)
            .ToList();

        var isSellerViewer = listing != null && listing.SellerId == viewerUserId && conversation.BuyerId != viewerUserId;
        var counterpartName = isSellerViewer
            ? conversation.Buyer?.Username ?? "Buyer"
            : listing?.Seller?.Username ?? "Seller";

        var mainImage = listing?.Images
            .OrderBy(i => i.DisplayOrder)
            .Select(i => i.ImageUrl)
            .FirstOrDefault();

        var thumbImage = !string.IsNullOrWhiteSpace(mainImage)
            ? imageStorageService.GetThumbnailUrl(mainImage)
            : null;

        var lastMessage = orderedMessages.LastOrDefault();
        var acceptedBid = listing?.Bids
            .Where(b => b.BidderId == conversation.BuyerId &&
                        string.Equals(b.Status, "accepted", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(b => b.CreatedAt)
            .FirstOrDefault();

        var buyerOrder = activeOrder != null && activeOrder.BuyerId == conversation.BuyerId
            ? activeOrder
            : null;
        var acceptedPrice = buyerOrder?.AgreedPrice ?? acceptedBid?.Amount;
        var hasActiveBid = listing?.Bids.Any(b => b.BidderId == conversation.BuyerId && b.Status == "active") ?? false;
        var hasOfferMessage = orderedMessages.Any(m => m.OfferAmount.HasValue && m.OfferAmount.Value > 0);
        var hasRejected = listing?.Bids.Any(b => b.BidderId == conversation.BuyerId && b.Status == "rejected") ?? false;

        var offerStatus = acceptedPrice.HasValue
            ? "accepted"
            : hasActiveBid
                ? "pending"
                : hasRejected
                    ? "rejected"
                    : hasOfferMessage
                        ? "pending"
                        : "none";

        var isSameUserDemo = listing != null && listing.SellerId == conversation.BuyerId;
        var isSellerActor = listing != null && listing.SellerId == viewerUserId;

        return new ConversationDto
        {
            Id = conversation.Id.ToString(CultureInfo.InvariantCulture),
            ProductId = listing?.Id,
            ProductTitle = listing?.Title,
            ProductImage = thumbImage,
            ProductPrice = listing is not null ? FormatPrice(listing.AskingPrice) : null,
            Initials = BuildInitials(counterpartName),
            Name = counterpartName,
            Msg = lastMessage?.Body ?? (listing != null ? $"Interested in {listing.Title}" : "Start conversation"),
            Time = FormatMessageTime(lastMessage?.SentAt ?? conversation.CreatedAt),
            Unread = orderedMessages.Count(m => !m.IsRead && m.SenderId != viewerUserId),
            IsSeller = isSellerActor,
            AcceptedPrice = acceptedPrice,
            OfferStatus = offerStatus,
            Messages = orderedMessages.Select(m =>
            {
                var isSystemWelcome = isSameUserDemo &&
                    m.Body.StartsWith("Hello! You're viewing my listing", StringComparison.Ordinal);

                var senderSide = isSystemWelcome
                    ? "them"
                    : m.SenderId == viewerUserId ? "me" : "them";

                return new ChatMessageDto
                {
                    Id = m.Id.ToString(CultureInfo.InvariantCulture),
                    Sender = senderSide,
                    Text = m.Body,
                    Time = FormatMessageTime(m.SentAt),
                    OfferAmount = m.OfferAmount
                };
            }).ToList()
        };
    }

    private static decimal? ResolveOfferAmount(decimal? explicitAmount, string body)
    {
        if (explicitAmount.HasValue && explicitAmount.Value > 0)
        {
            return explicitAmount.Value;
        }

        var match = OfferMessagePattern().Match(body);
        if (match.Success &&
            decimal.TryParse(
                match.Groups["amount"].Value.Replace(',', '.'),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out var parsed) &&
            parsed > 0)
        {
            return parsed;
        }

        return null;
    }

    private static string FormatPrice(decimal amount)
    {
        return amount == Math.Truncate(amount)
            ? $"€ {(int)amount}"
            : $"€ {amount:0.00}";
    }

    private static string BuildInitials(string name)
    {
        var parts = name.Split([' ', '-', '_'], StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
        {
            return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[1][0])}";
        }
        return name.Length >= 2 ? name[..2].ToUpperInvariant() : name.ToUpperInvariant();
    }

    private static string FormatMessageTime(DateTime utcTime)
    {
        var dt = DateTime.SpecifyKind(utcTime, DateTimeKind.Utc);
        var age = DateTime.UtcNow - dt;
        if (age.TotalMinutes < 2) return "Just now";
        if (dt.Date == DateTime.UtcNow.Date) return dt.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
        if (dt.Date == DateTime.UtcNow.AddDays(-1).Date) return "Yesterday";
        return dt.ToLocalTime().ToString("dd MMM", CultureInfo.InvariantCulture);
    }

    [GeneratedRegex(@"I offer €\s*(?<amount>\d+(?:[.,]\d{1,2})?)", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex OfferMessagePattern();
}
