using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Backend.Services;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Library.Backend.Controllers;

[ApiController]
[Route("api/readers")]
[Authorize]
public class ReadersController : ControllerBase
{
    private const string Staff = Roles.Admin + "," + Roles.Librarian;

    private readonly ApplicationDbContext _db;

    public ReadersController(ApplicationDbContext db) => _db = db;

    /// <summary>Danh sách độc giả — GET /api/readers</summary>
    [HttpGet]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> GetAll(string? search, string? status, int page = 1, int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var q = _db.Readers.AsNoTracking().Include(r => r.User).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var k = search.Trim();
            q = q.Where(r => r.User.MemberCode.Contains(k) || r.User.FullName.Contains(k)
                          || (r.User.Phone != null && r.User.Phone.Contains(k)));
        }
        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(r => r.Status == status);

        var total = await q.CountAsync();

        var items = await q
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReaderListItem
            {
                Id = r.Id,
                UserId = r.UserId,
                MemberCode = r.User.MemberCode,
                FullName = r.User.FullName,
                Email = r.User.Email,
                Phone = r.User.Phone,
                DateOfBirth = r.DateOfBirth,
                Gender = r.Gender,
                Address = r.Address,
                CardIssueDate = r.CardIssueDate,
                CardExpiryDate = r.CardExpiryDate,
                MaxBorrowBooks = r.MaxBorrowBooks,
                Status = r.Status,
                IsActive = r.User.IsActive
            })
            .ToListAsync();

        var ids = items.Select(i => i.Id).ToList();
        var counts = await _db.BorrowSlipDetails
            .Where(d => !d.IsReturned
                     && ids.Contains(d.BorrowSlip.ReaderId)
                     && (d.BorrowSlip.Status == BorrowStatus.Approved || d.BorrowSlip.Status == BorrowStatus.Overdue))
            .GroupBy(d => d.BorrowSlip.ReaderId)
            .Select(g => new { ReaderId = g.Key, Count = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.ReaderId, x => x.Count);

        foreach (var item in items)
            item.BorrowingCount = counts.TryGetValue(item.Id, out var c) ? c : 0;

        return Ok(ApiResponse<PagedResult<ReaderListItem>>.Ok(
            PagedResult<ReaderListItem>.Create(items, page, pageSize, total)));
    }

    /// <summary>Hồ sơ của độc giả đang đăng nhập — GET /api/readers/me</summary>
    [HttpGet("me")]
    [Authorize(Roles = Roles.Reader)]
    public async Task<IActionResult> Me()
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var dto = await _db.Readers.AsNoTracking()
            .Where(r => r.UserId == userId)
            .Select(r => new ReaderListItem
            {
                Id = r.Id,
                UserId = r.UserId,
                MemberCode = r.User.MemberCode,
                FullName = r.User.FullName,
                Email = r.User.Email,
                Phone = r.User.Phone,
                DateOfBirth = r.DateOfBirth,
                Gender = r.Gender,
                Address = r.Address,
                CardIssueDate = r.CardIssueDate,
                CardExpiryDate = r.CardExpiryDate,
                MaxBorrowBooks = r.MaxBorrowBooks,
                Status = r.Status,
                IsActive = r.User.IsActive
            })
            .FirstOrDefaultAsync();

        if (dto is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy hồ sơ độc giả."));

        dto.BorrowingCount = await _db.BorrowSlipDetails
            .Where(d => !d.IsReturned
                     && d.BorrowSlip.ReaderId == dto.Id
                     && (d.BorrowSlip.Status == BorrowStatus.Approved || d.BorrowSlip.Status == BorrowStatus.Overdue))
            .SumAsync(d => (int?)d.Quantity) ?? 0;

        return Ok(ApiResponse<ReaderListItem>.Ok(dto));
    }

    /// <summary>Update signed-in reader profile - PUT /api/readers/me</summary>
    [HttpPut("me")]
    [Authorize(Roles = Roles.Reader)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateMyReaderProfileRequest request)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var reader = await _db.Readers.Include(r => r.User).FirstOrDefaultAsync(r => r.UserId == userId);

        if (reader is null) return NotFound(ApiResponse<object>.Fail("Reader profile not found."));

        reader.User.FullName = request.FullName.Trim();
        reader.User.Email = request.Email?.Trim();
        reader.User.Phone = request.Phone?.Trim();
        reader.User.UpdatedAt = DateTime.UtcNow;
        reader.DateOfBirth = request.DateOfBirth;
        reader.Gender = request.Gender;
        reader.Address = request.Address;
        reader.IdentityNumber = request.IdentityNumber;
        reader.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { reader.Id }, "Reader profile updated."));
    }
    /// <summary>Get reader details - GET /api/readers/{id}</summary>
    [HttpGet("{id:int}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> GetById(int id)
    {
        var dto = await _db.Readers.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ReaderListItem
            {
                Id = r.Id,
                UserId = r.UserId,
                MemberCode = r.User.MemberCode,
                FullName = r.User.FullName,
                Email = r.User.Email,
                Phone = r.User.Phone,
                DateOfBirth = r.DateOfBirth,
                Gender = r.Gender,
                Address = r.Address,
                CardIssueDate = r.CardIssueDate,
                CardExpiryDate = r.CardExpiryDate,
                MaxBorrowBooks = r.MaxBorrowBooks,
                Status = r.Status,
                IsActive = r.User.IsActive
            })
            .FirstOrDefaultAsync();

        if (dto is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy độc giả."));

        dto.BorrowingCount = await _db.BorrowSlipDetails
            .Where(d => !d.IsReturned
                     && d.BorrowSlip.ReaderId == id
                     && (d.BorrowSlip.Status == BorrowStatus.Approved || d.BorrowSlip.Status == BorrowStatus.Overdue))
            .SumAsync(d => (int?)d.Quantity) ?? 0;

        return Ok(ApiResponse<ReaderListItem>.Ok(dto));
    }

    /// <summary>Cấp thẻ độc giả mới — POST /api/readers</summary>
    [HttpPost]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Create([FromBody] CreateReaderRequest request)
    {
        var code = string.IsNullOrWhiteSpace(request.MemberCode)
            ? await GenerateReaderCodeAsync()
            : request.MemberCode.Trim().ToUpperInvariant();

        if (await _db.Users.AnyAsync(u => u.MemberCode == code))
            return Conflict(ApiResponse<object>.Fail($"Mã hội viên {code} đã tồn tại."));

        if (request.Password.Length < 6)
            return BadRequest(ApiResponse<object>.Fail("Mật khẩu phải có ít nhất 6 ký tự."));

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
                MaxBorrowBooks = request.MaxBorrowBooks,
                CardIssueDate = DateTime.UtcNow,
                CardExpiryDate = DateTime.UtcNow.AddMonths(request.ValidMonths),
                Status = ReaderStatus.Active
            }
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            ReaderId = user.Reader!.Id,
            user.Id,
            user.MemberCode,
            user.FullName
        }, $"Cấp thẻ thành công. Mã hội viên: {user.MemberCode}."));
    }

    /// <summary>Cập nhật hồ sơ độc giả — PUT /api/readers/{id}</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateReaderRequest request)
    {
        var reader = await _db.Readers.Include(r => r.User).FirstOrDefaultAsync(r => r.Id == id);
        if (reader is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy độc giả."));

        reader.User.FullName = request.FullName.Trim();
        reader.User.Email = request.Email?.Trim();
        reader.User.Phone = request.Phone?.Trim();
        reader.User.UpdatedAt = DateTime.UtcNow;

        reader.DateOfBirth = request.DateOfBirth;
        reader.Gender = request.Gender;
        reader.Address = request.Address;
        reader.IdentityNumber = request.IdentityNumber;
        reader.MaxBorrowBooks = request.MaxBorrowBooks;
        reader.Note = request.Note;
        reader.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { reader.Id }, "Cập nhật hồ sơ thành công."));
    }

    /// <summary>Gia hạn thẻ — PUT /api/readers/{id}/renew-card</summary>
    [HttpPut("{id:int}/renew-card")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> RenewCard(int id, [FromBody] RenewCardRequest request)
    {
        var reader = await _db.Readers.FirstOrDefaultAsync(r => r.Id == id);
        if (reader is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy độc giả."));

        var start = reader.CardExpiryDate > DateTime.UtcNow ? reader.CardExpiryDate : DateTime.UtcNow;
        reader.CardExpiryDate = start.AddMonths(request.Months);
        reader.Status = ReaderStatus.Active;
        reader.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { reader.CardExpiryDate, reader.Status }, "Gia hạn thẻ thành công."));
    }

    /// <summary>Khoá / mở khoá thẻ — PUT /api/readers/{id}/lock</summary>
    [HttpPut("{id:int}/lock")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Lock(int id, [FromBody] LockReaderRequest request)
    {
        var reader = await _db.Readers.FirstOrDefaultAsync(r => r.Id == id);
        if (reader is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy độc giả."));

        reader.Status = request.IsLocked ? ReaderStatus.Locked : ReaderStatus.Active;
        if (!string.IsNullOrWhiteSpace(request.Reason)) reader.Note = request.Reason;
        reader.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { reader.Status },
            request.IsLocked ? "Đã khoá thẻ độc giả." : "Đã mở khoá thẻ độc giả."));
    }

    private async Task<string> GenerateReaderCodeAsync()
    {
        const string prefix = "HV";
        var last = await _db.Users
            .Where(u => u.MemberCode.StartsWith(prefix))
            .OrderByDescending(u => u.MemberCode)
            .Select(u => u.MemberCode)
            .FirstOrDefaultAsync();

        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var n)) next = n + 1;

        return $"{prefix}{next:D4}";
    }
}
