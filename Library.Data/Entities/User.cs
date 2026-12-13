using System.ComponentModel.DataAnnotations;
using System.Reflection.PortableExecutable;

namespace Library.Data.Entities;

public static class Roles
{
    public const string Admin = "ADMIN";
    public const string Librarian = "LIBRARIAN";
    public const string Reader = "READER";
    public static readonly string[] All = { Admin, Librarian, Reader };
}

public class User
{
    public int Id { get; set; }

    /// <summary>Mã hội viên - DÙNG ĐỂ ĐĂNG NHẬP (thay cho Username). Duy nhất.</summary>
    [Required, MaxLength(20)]
    public string MemberCode { get; set; } = null!;

    /// <summary>PBKDF2: "soLanBam.saltBase64.hashBase64"</summary>
    [Required, MaxLength(200)]
    public string PasswordHash { get; set; } = null!;

    [Required, MaxLength(100)]
    public string FullName { get; set; } = null!;

    [MaxLength(100), EmailAddress]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    /// <summary>Cột Role trong SQL: ADMIN | LIBRARIAN | READER (có CHECK constraint)</summary>
    [Required, MaxLength(20)]
    public string Role { get; set; } = Roles.Reader;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    public Reader? Reader { get; set; }
    public ICollection<BorrowSlip> ProcessedSlips { get; set; } = new List<BorrowSlip>();
}