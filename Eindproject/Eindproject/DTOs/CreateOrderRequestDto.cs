using System.ComponentModel.DataAnnotations;

namespace Eindproject.DTOs;

public class CreateOrderRequestDto
{
    [Range(1, int.MaxValue)]
    public int ListingId { get; set; }
}
