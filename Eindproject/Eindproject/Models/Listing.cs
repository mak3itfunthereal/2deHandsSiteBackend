namespace Eindproject.Models;

public class Listing
{
    public int Id { get; set; }

    public int SellerId { get; set; }

    public string Status { get; set; } = "active";
}