using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Backend.Services;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Library.Backend.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = Roles.Admin)]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public UsersController(ApplicationDbContext db) => _db = db;

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Danh sách tài khoản — GET /api/users</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(string? search, string? role, bool? isActive, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var q = _db.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var k = search.Trim();
            q = q.Where(u => u.MemberCode.Contains(k) || u.FullName.Contains(k)
                          || (u.Email != null && u.Email.Contains(k))
                          || (u.Phone != null && u.Phone.Contains(k)));
        }
        if (!string.IsNullOrWhiteSpace(role)) q = q.Where(u => u.Role == role);
        if (isActive.HasValue) q = q.Where(u => u.IsActive == isActive.Value);

        var total = await q.CountAsync();

        var items = await q.OrderByDescending(u => u.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(u => new UserListItem
            {
                Id = u.Id,
                MemberCode = u.MemberCode,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                Role = u.Role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .ToListAsync();

        return Ok(ApiResponse<PagedResult<UserListItem>>.Ok(
            PagedResult<UserListItem>.Create(items, page, pageSize, total)));
    }

    /// <summary>Chi tiết tài khoản — GET /api/users/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserListItem
            {
                Id = u.Id,
                MemberCode = u.MemberCode,
                FullName = u.FullName,
                Email = u.Email,
                Phone = u.Phone,
                Role = u.Role,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LastLoginAt = u.LastLoginAt
            })
            .FirstOrDefaultAsync();

        if (item is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy tài khoản."));
        return Ok(ApiResponse<UserListItem>.Ok(item));
    }

    /// <summary>Tạo tài khoản ADMIN / LIBRARIAN — POST /api/users</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStaffRequest request)
    {
        var role = request.Role.Trim().ToUpperInvariant();
        if (role != Roles.Admin && role != Roles.Librarian)
            return BadRequest(ApiResponse<object>.Fail("Chỉ tạo được tài khoản ADMIN hoặc LIBRARIAN."));

        var code = request.MemberCode.Trim().ToUpperInvariant();
        if (await _db.Users.AnyAsync(u => u.MemberCode == code))
            return Conflict(ApiResponse<object>.Fail($"Mã {code} đã tồn tại."));

        if (request.Password.Length < 6)
            return BadRequest(ApiResponse<object>.Fail("Mật khẩu phải có ít nhất 6 ký tự."));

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

        return Ok(ApiResponse<object>.Ok(new { user.Id, user.MemberCode, user.Role }, "Tạo tài khoản thành công."));
    }

    /// <summary>Đổi vai trò — PUT /api/users/{id}/role</summary>
    [HttpPut("{id:int}/role")]
    public async Task<IActionResult> ChangeRole(int id, [FromBody] ChangeRoleRequest request)
    {
        var user = await _db.Users.Include(u => u.Reader).FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy tài khoản."));

        if (id == CurrentUserId)
            return BadRequest(ApiResponse<object>.Fail("Không thể đổi vai trò của chính mình."));

        var role = request.Role.Trim().ToUpperInvariant();
        if (!Roles.All.Contains(role))
            return BadRequest(ApiResponse<object>.Fail("Vai trò chỉ nhận ADMIN, LIBRARIAN hoặc READER."));

        if (role == Roles.Reader && user.Reader is null)
            return BadRequest(ApiResponse<object>.Fail(
                "Tài khoản này chưa có hồ sơ độc giả. Hãy cấp thẻ trước khi chuyển sang READER."));

        user.Role = role;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { user.Id, user.Role },
            "Đổi vai trò thành công. Người dùng cần đăng nhập lại."));
    }

    /// <summary>Khoá / mở khoá tài khoản — PUT /api/users/{id}/lock</summary>
    [HttpPut("{id:int}/lock")]
    public async Task<IActionResult> Lock(int id, [FromBody] LockUserRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy tài khoản."));

        if (id == CurrentUserId && !request.IsActive)
            return BadRequest(ApiResponse<object>.Fail("Không thể khoá tài khoản của chính mình."));

        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { user.Id, user.IsActive },
            request.IsActive ? "Đã mở khoá tài khoản." : "Đã khoá tài khoản."));
    }

    /// <summary>Đặt lại mật khẩu — PUT /api/users/{id}/reset-password</summary>
    [HttpPut("{id:int}/reset-password")]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetPasswordRequest request)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy tài khoản."));

        if (request.NewPassword.Length < 6)
            return BadRequest(ApiResponse<object>.Fail("Mật khẩu mới phải có ít nhất 6 ký tự."));

        user.PasswordHash = PasswordHasher.Hash(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { user.Id }, "Đặt lại mật khẩu thành công."));
    }
}