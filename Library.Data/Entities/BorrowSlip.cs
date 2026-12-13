using System.ComponentModel.DataAnnotations;

namespace Library.Data.Entities;

public static class BorrowStatus
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Returned = "RETURNED";
    public const string Overdue = "OVERDUE";
}

public class BorrowSlip
{
    public int Id { get; set; }

    /// <summary>Mã phiếu, VD: PM20261208001. Duy nhất.</summary>
    [Required, MaxLength(30)]
    public string Code { get; set; } = null!;

    public int ReaderId { get; set; }
    public Reader Reader { get; set; } = null!;

    public DateTime BorrowDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; } = DateTime.UtcNow.AddDays(14);
    public DateTime? ReturnDate { get; set; }

    [Required, MaxLength(20)]
    public string Status { get; set; } = BorrowStatus.Pending;

    [MaxLength(500)]
    public string? Note { get; set; }

    [MaxLength(500)]
    public string? RejectReason { get; set; }

    public int RenewCount { get; set; }

    public int? ProcessedByUserId { get; set; }
    public User? ProcessedBy { get; set; }
    public DateTime? ProcessedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<BorrowSlipDetail> Details { get; set; } = new List<BorrowSlipDetail>();
}