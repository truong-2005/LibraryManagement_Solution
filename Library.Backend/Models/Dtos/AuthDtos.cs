using System.ComponentModel.DataAnnotations;

namespace Library.Backend.Models.Dtos;

/// <summary>Dùng chung cho 3 cổng đăng nhập.</summary>
public class LoginRequest
{
    /// <summary>Mã hội viên dùng để đăng nhập (VD: ADMIN01, LIB01, HV0001)</summary>
    [Required(ErrorMessage = "Vui lòng nhập mã hội viên")]
    [MaxLength(20)]
    public string MemberCode { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int UserId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? ReaderId { get; set; }
    public string? CardStatus { get; set; }
}

/// <summary>Tạo tài khoản ADMIN hoặc LIBRARIAN (chỉ ADMIN được gọi).</summary>
public class StaffRegisterRequest
{
    /// <summary>Để trống thì hệ thống tự cấp (AD0001 cho ADMIN, LIB0001 cho LIBRARIAN).</summary>
    [MaxLength(20)]
    public string? MemberCode { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }
}

/// <summary>Tự đăng ký tài khoản READER (mở công khai).</summary>
public class RegisterRequest
{
    /// <summary>Để trống thì hệ thống tự cấp HV0001, HV0002...</summary>
    [MaxLength(20)]
    public string? MemberCode { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
    [MinLength(6, ErrorMessage = "Mật khẩu phải có ít nhất 6 ký tự")]
    [MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập họ tên")]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "Email không hợp lệ")]
    [MaxLength(100)]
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

/// <summary>Kết quả trả về khi tạo tài khoản.</summary>
public class RegisterResponse
{
    public int UserId { get; set; }
    public string MemberCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? ReaderId { get; set; }
}

public class ChangePasswordRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu mới")]
    [MinLength(6, ErrorMessage = "Mật khẩu mới phải có ít nhất 6 ký tự")]
    public string NewPassword { get; set; } = string.Empty;
}