using System.ComponentModel.DataAnnotations;

namespace Library.Backend.Models.Dtos;

public class UserListItem
{
    public int Id { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class RegisterStaffRequest
{
    [Required, MaxLength(20)]
    public string MemberCode { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }
}

public class CreateStaffRequest
{
    [Required, MaxLength(20)]
    public string MemberCode { get; set; } = string.Empty;

    [Required, MinLength(6), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [Required]
    public string Role { get; set; } = string.Empty;
}

public class ChangeRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}

public class LockUserRequest
{
    public bool IsActive { get; set; }
}

public class ResetPasswordRequest
{
    [Required, MinLength(6), MaxLength(100)]
    public string NewPassword { get; set; } = string.Empty;
}

public class ReaderListItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Address { get; set; }
    public DateTime CardIssueDate { get; set; }
    public DateTime CardExpiryDate { get; set; }
    public int MaxBorrowBooks { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int BorrowingCount { get; set; }
}

public class CreateReaderRequest
{
    [MaxLength(20)]
    public string? MemberCode { get; set; }

    [Required, MinLength(6), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(10)]
    public string? Gender { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? IdentityNumber { get; set; }

    [Range(1, 100)]
    public int MaxBorrowBooks { get; set; } = 3;

    [Range(1, 120)]
    public int ValidMonths { get; set; } = 12;
}

public class UpdateMyReaderProfileRequest
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(10)]
    public string? Gender { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? IdentityNumber { get; set; }
}
public class UpdateReaderRequest
{
    [Required, MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress, MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [MaxLength(10)]
    public string? Gender { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? IdentityNumber { get; set; }

    [Range(1, 100)]
    public int MaxBorrowBooks { get; set; } = 3;

    [MaxLength(500)]
    public string? Note { get; set; }
}

public class RenewCardRequest
{
    [Range(1, 120)]
    public int Months { get; set; }
}

public class LockReaderRequest
{
    public bool IsLocked { get; set; }

    [MaxLength(500)]
    public string? Reason { get; set; }
}

public class OverviewDto
{
    public int TotalBooks { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public int BorrowingCopies { get; set; }
    public int TotalCategories { get; set; }
    public int TotalReaders { get; set; }
    public int ActiveReaders { get; set; }
    public int LockedReaders { get; set; }
    public int PendingSlips { get; set; }
    public int BorrowingSlips { get; set; }
    public int OverdueSlips { get; set; }
    public int BorrowedThisMonth { get; set; }
}

public class OverdueItemDto
{
    public int SlipId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string MemberCode { get; set; } = string.Empty;
    public string ReaderName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public DateTime DueDate { get; set; }
    public int DaysLate { get; set; }
    public int TotalBooks { get; set; }
}

public class TopBookDto
{
    public int BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int BorrowCount { get; set; }
}

public class InventoryItemDto
{
    public int BookId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public int TotalQuantity { get; set; }
    public int AvailableQuantity { get; set; }
    public int BorrowingQuantity { get; set; }
}
