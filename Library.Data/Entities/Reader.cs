using System.ComponentModel.DataAnnotations;

namespace Library.Data.Entities;

public static class ReaderStatus
{
    public const string Active = "ACTIVE";
    public const string Expired = "EXPIRED";
    public const string Locked = "LOCKED";
}

public class Reader
{
    public int Id { get; set; }

    /// <summary>1-1 với User; mã thẻ chính là User.MemberCode.</summary>
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(10)]
    public string? Gender { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? IdentityNumber { get; set; }

    public DateTime CardIssueDate { get; set; } = DateTime.UtcNow;
    public DateTime CardExpiryDate { get; set; } = DateTime.UtcNow.AddYears(1);

    public int MaxBorrowBooks { get; set; } = 3;

    [Required, MaxLength(20)]
    public string Status { get; set; } = ReaderStatus.Active;

    [MaxLength(500)]
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public ICollection<BorrowSlip> BorrowSlips { get; set; } = new List<BorrowSlip>();
}