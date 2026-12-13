using System.Security.Claims;
using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Backend.Controllers;

[ApiController]
[Route("api/borrow")]
[Authorize]
public class BorrowController : ControllerBase
{
    private const string Staff = Roles.Admin + "," + Roles.Librarian;
    private const int LoanDays = 14;
    private const int RenewDays = 7;
    private const int MaxRenew = 1;

    private readonly ApplicationDbContext _db;

    public BorrowController(ApplicationDbContext db) => _db = db;

    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ================== READER: ĐĂNG KÝ MƯỢN ==================

    /// <summary>Đăng ký mượn sách — POST /api/borrow</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Reader)]
    public async Task<IActionResult> Create([FromBody] CreateBorrowRequest request)
    {
        var reader = await _db.Readers.Include(r => r.User)
            .FirstOrDefaultAsync(r => r.UserId == CurrentUserId);

        if (reader is null)
            return BadRequest(ApiResponse<object>.Fail("Tài khoản chưa có hồ sơ độc giả."));

        if (reader.Status == ReaderStatus.Locked)
            return BadRequest(ApiResponse<object>.Fail("Thẻ độc giả đang bị khoá."));

        if (reader.CardExpiryDate < DateTime.UtcNow || reader.Status == ReaderStatus.Expired)
            return BadRequest(ApiResponse<object>.Fail("Thẻ độc giả đã hết hạn. Vui lòng gia hạn thẻ."));

        var items = request.Items
            .GroupBy(i => i.BookId)
            .Select(g => new BorrowItemRequest { BookId = g.Key, Quantity = g.Sum(x => x.Quantity) })
            .ToList();

        if (items.Count == 0 || items.Any(i => i.Quantity <= 0))
            return BadRequest(ApiResponse<object>.Fail("Vui lòng chọn sách và số lượng hợp lệ."));

        var bookIds = items.Select(i => i.BookId).ToList();
        var books = await _db.Books
            .Where(b => bookIds.Contains(b.Id) && b.IsActive)
            .ToDictionaryAsync(b => b.Id);

        if (books.Count != bookIds.Count)
            return BadRequest(ApiResponse<object>.Fail("Có sách không tồn tại hoặc đã ngừng phục vụ."));

        foreach (var item in items)
        {
            var book = books[item.BookId];
            if (book.AvailableQuantity < item.Quantity)
                return BadRequest(ApiResponse<object>.Fail(
                    $"Sách \"{book.Title}\" chỉ còn {book.AvailableQuantity} cuốn."));
        }

        var holding = await _db.BorrowSlipDetails
            .Where(d => !d.IsReturned
                     && d.BorrowSlip.ReaderId == reader.Id
                     && (d.BorrowSlip.Status == BorrowStatus.Approved
                      || d.BorrowSlip.Status == BorrowStatus.Pending
                      || d.BorrowSlip.Status == BorrowStatus.Overdue))
            .SumAsync(d => (int?)d.Quantity) ?? 0;

        var requested = items.Sum(i => i.Quantity);
        if (holding + requested > reader.MaxBorrowBooks)
            return BadRequest(ApiResponse<object>.Fail(
                $"Thẻ của bạn được mượn tối đa {reader.MaxBorrowBooks} cuốn. Hiện đang giữ {holding} cuốn."));

        var now = DateTime.UtcNow;
        var slip = new BorrowSlip
        {
            Code = await GenerateCodeAsync(),
            ReaderId = reader.Id,
            Status = BorrowStatus.Pending,
            BorrowDate = now,
            DueDate = now.AddDays(LoanDays),
            Note = request.Note,
            Details = items.Select(i => new BorrowSlipDetail { BookId = i.BookId, Quantity = i.Quantity }).ToList()
        };

        _db.BorrowSlips.Add(slip);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { slip.Id, slip.Code, slip.Status, slip.DueDate },
            "Đăng ký mượn thành công. Vui lòng chờ thủ thư duyệt."));
    }

    /// <summary>Phiếu mượn của tôi — GET /api/borrow/my</summary>
    [HttpGet("my")]
    [Authorize(Roles = Roles.Reader)]
    public async Task<IActionResult> My(string? status)
    {
        await MarkOverdueAsync();

        var readerId = await _db.Readers
            .Where(r => r.UserId == CurrentUserId)
            .Select(r => (int?)r.Id)
            .FirstOrDefaultAsync();

        if (readerId is null) return BadRequest(ApiResponse<object>.Fail("Tài khoản chưa có hồ sơ độc giả."));

        var q = _db.BorrowSlips.AsNoTracking()
            .Include(s => s.Reader).ThenInclude(r => r.User)
            .Include(s => s.ProcessedBy)
            .Include(s => s.Details).ThenInclude(d => d.Book)
            .Where(s => s.ReaderId == readerId);

        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(s => s.Status == status);

        var slips = await q.OrderByDescending(s => s.CreatedAt).ToListAsync();

        return Ok(ApiResponse<List<BorrowSlipDto>>.Ok(slips.Select(ToDto).ToList()));
    }

    // ================== STAFF: XEM & XỬ LÝ ==================

    /// <summary>Tất cả phiếu mượn — GET /api/borrow</summary>
    [HttpGet]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> GetAll(string? status, string? search, int page = 1, int pageSize = 10)
    {
        await MarkOverdueAsync();

        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var q = _db.BorrowSlips.AsNoTracking()
            .Include(s => s.Reader).ThenInclude(r => r.User)
            .Include(s => s.ProcessedBy)
            .Include(s => s.Details).ThenInclude(d => d.Book)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
            q = q.Where(s => s.Status == status);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var k = search.Trim();
            q = q.Where(s => s.Code.Contains(k)
                          || s.Reader.User.MemberCode.Contains(k)
                          || s.Reader.User.FullName.Contains(k));
        }

        var total = await q.CountAsync();
        var slips = await q.OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();

        return Ok(ApiResponse<PagedResult<BorrowSlipDto>>.Ok(
            PagedResult<BorrowSlipDto>.Create(slips.Select(ToDto).ToList(), page, pageSize, total)));
    }

    /// <summary>Chi tiết phiếu — GET /api/borrow/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        await MarkOverdueAsync();

        var slip = await _db.BorrowSlips.AsNoTracking()
            .Include(s => s.Reader).ThenInclude(r => r.User)
            .Include(s => s.ProcessedBy)
            .Include(s => s.Details).ThenInclude(d => d.Book)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (slip is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy phiếu mượn."));

        if (User.IsInRole(Roles.Reader) && slip.Reader.UserId != CurrentUserId)
            return Forbid();

        return Ok(ApiResponse<BorrowSlipDto>.Ok(ToDto(slip)));
    }

    /// <summary>Duyệt phiếu — POST /api/borrow/{id}/approve</summary>
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Approve(int id)
    {
        var slip = await _db.BorrowSlips
            .Include(s => s.Reader).ThenInclude(r => r.User)
            .Include(s => s.Details).ThenInclude(d => d.Book)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (slip is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy phiếu mượn."));
        if (slip.Status != BorrowStatus.Pending)
            return BadRequest(ApiResponse<object>.Fail("Chỉ duyệt được phiếu đang chờ."));

        if (slip.Reader.CardExpiryDate < DateTime.UtcNow || slip.Reader.Status != ReaderStatus.Active)
            return BadRequest(ApiResponse<object>.Fail("Thẻ độc giả không còn hiệu lực."));

        foreach (var d in slip.Details)
        {
            if (d.Book.AvailableQuantity < d.Quantity)
                return BadRequest(ApiResponse<object>.Fail(
                    $"Sách \"{d.Book.Title}\" chỉ còn {d.Book.AvailableQuantity} cuốn, không đủ để duyệt."));
        }

        foreach (var d in slip.Details)
            d.Book.AvailableQuantity -= d.Quantity;

        var now = DateTime.UtcNow;
        slip.Status = BorrowStatus.Approved;
        slip.BorrowDate = now;
        slip.DueDate = now.AddDays(LoanDays);
        slip.ProcessedByUserId = CurrentUserId;
        slip.ProcessedAt = now;
        slip.UpdatedAt = now;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { slip.Id, slip.Status, slip.DueDate }, "Đã duyệt phiếu mượn."));
    }

    /// <summary>Từ chối phiếu — POST /api/borrow/{id}/reject</summary>
    [HttpPost("{id:int}/reject")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectBorrowRequest request)
    {
        var slip = await _db.BorrowSlips.FirstOrDefaultAsync(s => s.Id == id);
        if (slip is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy phiếu mượn."));
        if (slip.Status != BorrowStatus.Pending)
            return BadRequest(ApiResponse<object>.Fail("Chỉ từ chối được phiếu đang chờ."));

        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(ApiResponse<object>.Fail("Vui lòng nhập lý do từ chối."));

        slip.Status = BorrowStatus.Rejected;
        slip.RejectReason = request.Reason.Trim();
        slip.ProcessedByUserId = CurrentUserId;
        slip.ProcessedAt = DateTime.UtcNow;
        slip.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { slip.Id, slip.Status }, "Đã từ chối phiếu mượn."));
    }

    /// <summary>Xác nhận trả sách — POST /api/borrow/{id}/return</summary>
    [HttpPost("{id:int}/return")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Return(int id, [FromBody] ReturnBorrowRequest? request)
    {
        var slip = await _db.BorrowSlips
            .Include(s => s.Details).ThenInclude(d => d.Book)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (slip is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy phiếu mượn."));
        if (slip.Status != BorrowStatus.Approved && slip.Status != BorrowStatus.Overdue)
            return BadRequest(ApiResponse<object>.Fail("Chỉ trả được phiếu đang mượn."));

        var condition = string.IsNullOrWhiteSpace(request?.Condition)
            ? BookCondition.Good
            : request!.Condition!.Trim().ToUpperInvariant();

        if (condition != BookCondition.Good && condition != BookCondition.Damaged && condition != BookCondition.Lost)
            return BadRequest(ApiResponse<object>.Fail("Tình trạng sách phải là GOOD, DAMAGED hoặc LOST."));

        var targets = slip.Details.Where(d => !d.IsReturned).ToList();
        if (request?.DetailIds is { Count: > 0 })
            targets = targets.Where(d => request.DetailIds.Contains(d.Id)).ToList();

        if (targets.Count == 0)
            return BadRequest(ApiResponse<object>.Fail("Không có sách nào để trả trong phiếu này."));

        var now = DateTime.UtcNow;

        foreach (var d in targets)
        {
            d.IsReturned = true;
            d.ReturnedAt = now;
            d.Condition = condition;
            if (!string.IsNullOrWhiteSpace(request?.Note)) d.Note = request!.Note;

            if (condition == BookCondition.Good)
                d.Book.AvailableQuantity = Math.Min(d.Book.AvailableQuantity + d.Quantity, d.Book.TotalQuantity);
            else if (condition == BookCondition.Lost)
                d.Book.TotalQuantity = Math.Max(0, d.Book.TotalQuantity - d.Quantity);
        }

        if (slip.Details.All(d => d.IsReturned))
        {
            slip.Status = BorrowStatus.Returned;
            slip.ReturnDate = now;
        }

        slip.UpdatedAt = now;
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new
        {
            slip.Id,
            slip.Status,
            Returned = targets.Count,
            Remaining = slip.Details.Count(d => !d.IsReturned)
        }, "Đã ghi nhận trả sách."));
    }

    /// <summary>Gia hạn phiếu — POST /api/borrow/{id}/renew</summary>
    [HttpPost("{id:int}/renew")]
    public async Task<IActionResult> Renew(int id)
    {
        var slip = await _db.BorrowSlips
            .Include(s => s.Reader)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (slip is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy phiếu mượn."));

        var isStaff = User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Librarian);
        if (!isStaff && slip.Reader.UserId != CurrentUserId) return Forbid();

        if (slip.Status != BorrowStatus.Approved)
            return BadRequest(ApiResponse<object>.Fail("Chỉ gia hạn được phiếu đang mượn."));

        if (slip.DueDate < DateTime.UtcNow)
            return BadRequest(ApiResponse<object>.Fail("Phiếu đã quá hạn, không thể gia hạn."));

        if (slip.RenewCount >= MaxRenew)
            return BadRequest(ApiResponse<object>.Fail($"Mỗi phiếu chỉ được gia hạn {MaxRenew} lần."));

        slip.DueDate = slip.DueDate.AddDays(RenewDays);
        slip.RenewCount += 1;
        slip.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { slip.Id, slip.DueDate, slip.RenewCount }, "Gia hạn thành công."));
    }

    // ================== HÀM HỖ TRỢ ==================

    private async Task MarkOverdueAsync()
    {
        var now = DateTime.UtcNow;
        await _db.BorrowSlips
            .Where(s => s.Status == BorrowStatus.Approved && s.DueDate < now)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, BorrowStatus.Overdue));
    }

    private async Task<string> GenerateCodeAsync()
    {
        var prefix = $"PM{DateTime.UtcNow:yyyyMMdd}";
        var last = await _db.BorrowSlips
            .Where(s => s.Code.StartsWith(prefix))
            .OrderByDescending(s => s.Code)
            .Select(s => s.Code)
            .FirstOrDefaultAsync();

        var next = 1;
        if (last is not null && int.TryParse(last[prefix.Length..], out var n)) next = n + 1;

        return $"{prefix}{next:D3}";
    }

    private static BorrowSlipDto ToDto(BorrowSlip s) => new()
    {
        Id = s.Id,
        Code = s.Code,
        ReaderId = s.ReaderId,
        MemberCode = s.Reader?.User?.MemberCode ?? string.Empty,
        ReaderName = s.Reader?.User?.FullName ?? string.Empty,
        BorrowDate = s.BorrowDate,
        DueDate = s.DueDate,
        ReturnDate = s.ReturnDate,
        Status = s.Status,
        Note = s.Note,
        RejectReason = s.RejectReason,
        RenewCount = s.RenewCount,
        ProcessedByName = s.ProcessedBy?.FullName,
        CreatedAt = s.CreatedAt,
        IsOverdue = s.Status == BorrowStatus.Overdue ||
                    (s.Status == BorrowStatus.Approved && s.DueDate < DateTime.UtcNow),
        TotalBooks = s.Details.Sum(d => d.Quantity),
        Details = s.Details.Select(d => new BorrowSlipItemDto
        {
            DetailId = d.Id,
            BookId = d.BookId,
            BookTitle = d.Book?.Title ?? string.Empty,
            Author = d.Book?.Author ?? string.Empty,
            Quantity = d.Quantity,
            IsReturned = d.IsReturned,
            ReturnedAt = d.ReturnedAt,
            Condition = d.Condition
        }).ToList()
    };
}