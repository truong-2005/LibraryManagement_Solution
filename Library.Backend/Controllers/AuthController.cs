using System.Security.Claims;
using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Backend.Services;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Backend.Controllers;

/// <summary>
/// Xác thực &amp; tài khoản. Mỗi vai trò có cổng đăng nhập và cổng đăng ký riêng.
/// - ADMIN:     POST /api/auth/admin/login      | POST /api/auth/admin/register      (chỉ ADMIN tạo)
/// - LIBRARIAN: POST /api/auth/librarian/login  | POST /api/auth/librarian/register  (chỉ ADMIN tạo)
/// - READER:    POST /api/auth/reader/login     | POST /api/auth/reader/register     (mở công khai)
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly JwtTokenService _jwt;

    public AuthController(ApplicationDbContext db, JwtTokenService jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    // ==================== ADMIN ====================

    /// <summary>Đăng nhập ADMIN — POST /api/auth/admin/login</summary>
    [HttpPost("admin/login")]
    [AllowAnonymous]
    public Task<IActionResult> LoginAdmin([FromBody] LoginRequest request)
        => LoginAsync(request, Roles.Admin);

    /// <summary>Tạo tài khoản ADMIN mới — POST /api/auth/admin/register (chỉ ADMIN đang đăng nhập).</summary>
    [HttpPost("admin/register")]
    [Authorize(Roles = Roles.Admin)]
    public Task<IActionResult> RegisterAdmin([FromBody] StaffRegisterRequest request)
        => CreateStaffAsync(request, Roles.Admin);

    // ==================== LIBRARIAN ====================

    /// <summary>Đăng nhập LIBRARIAN — POST /api/auth/librarian/login</summary>
    [HttpPost("librarian/login")]
    [AllowAnonymous]
    public Task<IActionResult> LoginLibrarian([FromBody] LoginRequest request)
        => LoginAsync(request, Roles.Librarian);

    /// <summary>Tạo tài khoản LIBRARIAN mới — POST /api/auth/librarian/register (chỉ ADMIN đang đăng nhập).</summary>
    [HttpPost("librarian/register")]
    [Authorize(Roles = Roles.Admin)]
    public Task<IActionResult> RegisterLibrarian([FromBody] StaffRegisterRequest request)
        => CreateStaffAsync(request, Roles.Librarian);

    // ==================== READER ====================

    /// <summary>Đăng nhập READER — POST /api/auth/reader/login</summary>
    [HttpPost("reader/login")]
    [AllowAnonymous]
    public Task<IActionResult> LoginReader([FromBody] LoginRequest request)
        => LoginAsync(request, Roles.Reader);

    /// <summary>Tự đăng ký tài khoản READER — POST /api/auth/reader/register (mở công khai).</summary>
    [HttpPost("reader/register")]
    [AllowAnonymous]
    public async Task<IActionResult> RegisterReader([FromBody] RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            return BadRequest(ApiResponse<RegisterResponse>.Fail("Vui lòng nhập họ tên."));

        var code = await ResolveCodeAsync(request.MemberCode, prefix: "HV", width: 4);
        if (await _db.Users.AnyAsync(u => u.MemberCode == code))
            return Conflict(ApiResponse<RegisterResponse>.Fail($"Mã hội viên {code} đã tồn tại."));

        var user = new User
        {
            MemberCode = code,
            PasswordHash = PasswordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Email = request.Email?.Trim(),
            Phone = request.Phone?.Trim(),
            Role = Roles.Reader,
            IsActive = true,
            Reader = new Reader
            {
                DateOfBirth = request.DateOfBirth,
                Gender = request.Gender,
                Address = request.Address,
                IdentityNumber = request.IdentityNumber,
                CardIssueDate = DateTime.UtcNow,
                CardExpiryDate = DateTime.UtcNow.AddYears(1),
                MaxBorrowBooks = 3,
                Status = ReaderStatus.Active
            }
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<RegisterResponse>.Ok(ToRegisterResponse(user),
            $"Đăng ký thành công. Mã hội viên của bạn là {user.MemberCode}."));
    }

    // ==================== DÙNG CHUNG ====================

    /// <summary>Thông tin tài khoản đang đăng nhập — GET /api/auth/me</summary>
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var user = await _db.Users
            .Include(u => u.Reader)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user is null) return NotFound(ApiResponse<object>.Fail("Tài khoản không tồn tại."));

        return Ok(ApiResponse<object>.Ok(new
        {
            user.Id,
            user.MemberCode,
            user.FullName,
            user.Email,
            user.Phone,
            user.Role,
            user.IsActive,
            user.LastLoginAt,
            Reader = user.Reader is null ? null : new
            {
                user.Reader.Id,
                user.Reader.DateOfBirth,
                user.Reader.Gender,
                user.Reader.Address,
                user.Reader.CardIssueDate,
                user.Reader.CardExpiryDate,
                user.Reader.MaxBorrowBooks,
                user.Reader.Status
            }
        }));
    }

    /// <summary>Đổi mật khẩu của mình — POST /api/auth/change-password</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);

        if (user is null) return NotFound(ApiResponse<object>.Fail("Tài khoản không tồn tại."));

        if (!PasswordHasher.Verify(request.CurrentPassword, user.PasswordHash))
            return BadRequest(ApiResponse<object>.Fail("Mật khẩu hiện tại không đúng."));

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            return BadRequest(ApiResponse<object>.Fail("Mật khẩu mới phải có ít nhất 6 ký tự."));

        if (request.NewPassword == request.CurrentPassword)
            return BadRequest(ApiResponse<object>.Fail("Mật khẩu mới phải khác mật khẩu hiện tại."));

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { }, "Đổi mật khẩu thành công."));
    }

    // ==================== HÀM DÙNG NỘI BỘ ====================

    private async Task<IActionResult> LoginAsync(LoginRequest request, string requiredRole)
    {
        if (string.IsNullOrWhiteSpace(request.MemberCode) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(ApiResponse<LoginResponse>.Fail("Vui lòng nhập mã hội viên và mật khẩu."));

        var code = request.MemberCode.Trim().ToUpperInvariant();

        var user = await _db.Users
            .Include(u => u.Reader)
            .FirstOrDefaultAsync(u => u.MemberCode == code);

        if (user is null || !PasswordHasher.Verify(request.Password, user.PasswordHash))
            return Unauthorized(ApiResponse<LoginResponse>.Fail("Mã hội viên hoặc mật khẩu không đúng."));

        if (!user.IsActive)
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<LoginResponse>.Fail("Tài khoản đã bị khoá. Vui lòng liên hệ thư viện."));

        // Sai cổng: ví dụ LIB01 đăng nhập ở /api/auth/admin/login
        if (!string.Equals(user.Role, requiredRole, StringComparison.OrdinalIgnoreCase))
            return StatusCode(StatusCodes.Status403Forbidden,
                ApiResponse<LoginResponse>.Fail(
                    $"Tài khoản này là {RoleDisplay(user.Role)}, không phải {RoleDisplay(requiredRole)}. " +
                    $"Hãy đăng nhập ở /api/auth/{user.Role.ToLowerInvariant()}/login."));

        if (requiredRole == Roles.Reader)
        {
            if (user.Reader is null)
                return StatusCode(StatusCodes.Status403Forbidden,
                    ApiResponse<LoginResponse>.Fail("Tài khoản chưa có hồ sơ độc giả."));

            if (user.Reader.Status == ReaderStatus.Locked)
                return StatusCode(StatusCodes.Status403Forbidden,
                    ApiResponse<LoginResponse>.Fail("Thẻ độc giả đang bị khoá."));

            if (user.Reader.CardExpiryDate < DateTime.UtcNow && user.Reader.Status == ReaderStatus.Active)
                user.Reader.Status = ReaderStatus.Expired;
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var (token, expiresAt) = _jwt.CreateToken(user);

        return Ok(ApiResponse<LoginResponse>.Ok(new LoginResponse
        {
            Token = token,
            ExpiresAt = expiresAt,
            UserId = user.Id,
            MemberCode = user.MemberCode,
            FullName = user.FullName,
            Role = user.Role,
            ReaderId = user.Reader?.Id,
            CardStatus = user.Reader?.Status
        }, "Đăng nhập thành công."));
    }

    private async Task<IActionResult> CreateStaffAsync(StaffRegisterRequest request, string role)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
            return BadRequest(ApiResponse<RegisterResponse>.Fail("Vui lòng nhập họ tên."));

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            return BadRequest(ApiResponse<RegisterResponse>.Fail("Mật khẩu phải có ít nhất 6 ký tự."));

        var prefix = role == Roles.Admin ? "AD" : "LIB";
        var code = await ResolveCodeAsync(request.MemberCode, prefix, width: 4);

        if (await _db.Users.AnyAsync(u => u.MemberCode == code))
            return Conflict(ApiResponse<RegisterResponse>.Fail($"Mã hội viên {code} đã tồn tại."));

        var user = new User
        {
            MemberCode = code,
            PasswordHash = PasswordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Email = request.Email?.Trim(),
            Phone = request.Phone?.Trim(),
            Role = role,
            IsActive = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<RegisterResponse>.Ok(ToRegisterResponse(user),
            $"Đã tạo tài khoản {RoleDisplay(role)} {user.MemberCode}."));
    }

    /// <summary>Dùng mã do người dùng nhập, hoặc tự cấp mã theo tiền tố.</summary>
    private async Task<string> ResolveCodeAsync(string? memberCode, string prefix, int width)
    {
        if (!string.IsNullOrWhiteSpace(memberCode))
            return memberCode.Trim().ToUpperInvariant();

        var last = await _db.Users
            .Where(u => u.MemberCode.StartsWith(prefix))
            .OrderByDescending(u => u.MemberCode)
            .Select(u => u.MemberCode)
            .FirstOrDefaultAsync();

        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var n))
            next = n + 1;

        return $"{prefix}{next.ToString($"D{width}")}";
    }

    private static RegisterResponse ToRegisterResponse(User user) => new()
    {
        UserId = user.Id,
        MemberCode = user.MemberCode,
        FullName = user.FullName,
        Role = user.Role,
        ReaderId = user.Reader?.Id
    };

    private static string RoleDisplay(string role) => role switch
    {
        Roles.Admin => "quản trị viên",
        Roles.Librarian => "thủ thư",
        Roles.Reader => "độc giả",
        _ => role
    };
}