using System.ComponentModel.DataAnnotations;

namespace Library.Backend.Models.Dtos;

public class BorrowItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Sách không hợp lệ")]
    public int BookId { get; set; }

    [Range(1, 10, ErrorMessage = "Số lượng mỗi sách từ 1 đến 10")]
    public int Quantity { get; set; } = 1;
}

public class CreateBorrowRequest
{
    [Required(ErrorMessage = "Vui lòng chọn sách")]
    [MinLength(1, ErrorMessage = "Phiếu mượn phải có ít nhất 1 sách")]
    public List<BorrowItemRequest> Items { get; set; } = new();

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class RejectBorrowRequest
{
    [Required(ErrorMessage = "Vui lòng nhập lý do từ chối")]
    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class ReturnBorrowRequest
{
    /// <summary>Để trống = trả toàn bộ sách còn lại trong phiếu.</summary>
    public List<int>? DetailIds { get; set; }

    /// <summary>GOOD | DAMAGED | LOST (áp dụng cho sách được trả).</summary>
    [MaxLength(20)]
    public string? Condition { get; set; }

    [MaxLength(300)]
    public string? Note { get; set; }
}

public class BorrowSlipItemDto
{
    public int DetailId { get; set; }
    public int BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public bool IsReturned { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? Condition { get; set; }
}

public class BorrowSlipDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public int ReaderId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string ReaderName { get; set; } = string.Empty;
    public DateTime BorrowDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string? RejectReason { get; set; }
    public int RenewCount { get; set; }
    public string? ProcessedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsOverdue { get; set; }
    public int TotalBooks { get; set; }
    public List<BorrowSlipItemDto> Details { get; set; } = new();
}