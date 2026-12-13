using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Backend.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = Roles.Admin + "," + Roles.Librarian)]
public class ReportsController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsController(ApplicationDbContext db) => _db = db;

    /// <summary>Thống kê tổng quan — GET /api/reports/overview</summary>
    [HttpGet("overview")]
    public async Task<IActionResult> Overview()
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var dto = new OverviewDto
        {
            TotalBooks = await _db.Books.CountAsync(b => b.IsActive),
            TotalCopies = await _db.Books.Where(b => b.IsActive).SumAsync(b => (int?)b.TotalQuantity) ?? 0,
            AvailableCopies = await _db.Books.Where(b => b.IsActive).SumAsync(b => (int?)b.AvailableQuantity) ?? 0,
            TotalCategories = await _db.Categories.CountAsync(c => c.IsActive),
            TotalReaders = await _db.Readers.CountAsync(),
            ActiveReaders = await _db.Readers.CountAsync(r => r.Status == ReaderStatus.Active),
            LockedReaders = await _db.Readers.CountAsync(r => r.Status == ReaderStatus.Locked),
            PendingSlips = await _db.BorrowSlips.CountAsync(s => s.Status == BorrowStatus.Pending),
            BorrowingSlips = await _db.BorrowSlips.CountAsync(s => s.Status == BorrowStatus.Approved),
            OverdueSlips = await _db.BorrowSlips.CountAsync(s => s.DueDate < now
                && (s.Status == BorrowStatus.Approved || s.Status == BorrowStatus.Overdue)),
            BorrowedThisMonth = await _db.BorrowSlips.CountAsync(s => s.BorrowDate >= monthStart
                && (s.Status == BorrowStatus.Approved || s.Status == BorrowStatus.Returned || s.Status == BorrowStatus.Overdue))
        };

        dto.BorrowingCopies = dto.TotalCopies - dto.AvailableCopies;

        return Ok(ApiResponse<OverviewDto>.Ok(dto));
    }

    /// <summary>Phiếu quá hạn — GET /api/reports/overdue</summary>
    [HttpGet("overdue")]
    public async Task<IActionResult> Overdue()
    {
        var now = DateTime.UtcNow;

        var slips = await _db.BorrowSlips.AsNoTracking()
            .Include(s => s.Reader).ThenInclude(r => r.User)
            .Include(s => s.Details)
            .Where(s => s.DueDate < now
                     && (s.Status == BorrowStatus.Approved || s.Status == BorrowStatus.Overdue))
            .OrderBy(s => s.DueDate)
            .ToListAsync();

        var items = slips.Select(s => new OverdueItemDto
        {
            SlipId = s.Id,
            Code = s.Code,
            MemberCode = s.Reader.User.MemberCode,
            ReaderName = s.Reader.User.FullName,
            Phone = s.Reader.User.Phone,
            DueDate = s.DueDate,
            DaysLate = (int)(now - s.DueDate).TotalDays,
            TotalBooks = s.Details.Where(d => !d.IsReturned).Sum(d => d.Quantity)
        }).ToList();

        return Ok(ApiResponse<List<OverdueItemDto>>.Ok(items));
    }

    /// <summary>Sách được mượn nhiều — GET /api/reports/top-books</summary>
    [HttpGet("top-books")]
    public async Task<IActionResult> TopBooks(int take = 10)
    {
        if (take < 1 || take > 50) take = 10;

        var data = await _db.BorrowSlipDetails
            .Where(d => d.BorrowSlip.Status == BorrowStatus.Approved
                     || d.BorrowSlip.Status == BorrowStatus.Returned
                     || d.BorrowSlip.Status == BorrowStatus.Overdue)
            .GroupBy(d => new { d.BookId, d.Book.Title, d.Book.Author })
            .Select(g => new
            {
                BookId = g.Key.BookId,
                Title = g.Key.Title,
                Author = g.Key.Author,
                BorrowCount = g.Sum(x => x.Quantity)
            })
            .OrderByDescending(x => x.BorrowCount)
            .Take(take)
            .ToListAsync();

        var items = data.Select(x => new TopBookDto
        {
            BookId = x.BookId,
            Title = x.Title,
            Author = x.Author,
            BorrowCount = x.BorrowCount
        }).ToList();

        return Ok(ApiResponse<List<TopBookDto>>.Ok(items));
    }

    /// <summary>Tồn kho theo sách — GET /api/reports/inventory</summary>
    [HttpGet("inventory")]
    public async Task<IActionResult> Inventory(string? search)
    {
        var q = _db.Books.AsNoTracking().Include(b => b.Category).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var k = search.Trim();
            q = q.Where(b => b.Title.Contains(k) || b.Author.Contains(k));
        }

        var items = await q.OrderBy(b => b.Title)
            .Select(b => new InventoryItemDto
            {
                BookId = b.Id,
                Title = b.Title,
                CategoryName = b.Category.Name,
                TotalQuantity = b.TotalQuantity,
                AvailableQuantity = b.AvailableQuantity,
                BorrowingQuantity = b.TotalQuantity - b.AvailableQuantity
            })
            .ToListAsync();

        return Ok(ApiResponse<List<InventoryItemDto>>.Ok(items));
    }
}