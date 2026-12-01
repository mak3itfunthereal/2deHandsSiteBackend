namespace Eindproject.DTOs;

public class SellerReviewsDto
{
    public int SellerId { get; set; }

    public double Average { get; set; }

    public int Count { get; set; }

    public List<ReviewDto> Reviews { get; set; } = [];
}
