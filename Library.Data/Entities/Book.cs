using System.ComponentModel.DataAnnotations;

namespace Library.Data.Entities;

public class Book
{
    public int Id { get; set; }

    [Required, MaxLength(200)]
    public string Title { get; set; } = null!;

    [Required, MaxLength(150)]
    public string Author { get; set; } = null!;

    [MaxLength(150)]
    public string? Publisher { get; set; }
    public int? PublishYear { get; set; }

    [MaxLength(20)]
    public string? ISBN { get; set; }

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    /// <summary>VD: /uploads/covers/abc.jpg</summary>
    [MaxLength(300)]
    public string? CoverImageUrl { get; set; }

    [MaxLength(50)]
    public string? ShelfLocation { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<BorrowSlipDetail> BorrowSlipDetails { get; set; } = new List<BorrowSlipDetail>();
}