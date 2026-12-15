namespace Eindproject.Models;

public class Category
{
    public int Id { get; set; }

    public int? ParentId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public Category? Parent { get; set; }

    public ICollection<Listing> Listings { get; set; } = new List<Listing>();
}
