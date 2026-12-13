using System.ComponentModel.DataAnnotations;

namespace Library.Backend.Models.Dtos;

public class BookListItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string? Publisher { get; set; }
    public int? PublishYear { get; set; }
    public string? ISBN { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool IsActive { get; set; }
}

public class BookDetailDto : BookListItem
{
    public string? Description { get; set; }
    public string? ShelfLocation { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class BookUpsertRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên sách")]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tác giả")]
    [MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    [MaxLength(150)]
    public string? Publisher { get; set; }

    [Range(1000, 2100, ErrorMessage = "Năm xuất bản không hợp lệ")]
    public int? PublishYear { get; set; }

    [MaxLength(20)]
    public string? ISBN { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn thể loại")]
    public int CategoryId { get; set; }

    [Range(0, 100000, ErrorMessage = "Tổng số lượng không hợp lệ")]
    public int TotalQuantity { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    [MaxLength(50)]
    public string? ShelfLocation { get; set; }

    public bool IsActive { get; set; } = true;
}