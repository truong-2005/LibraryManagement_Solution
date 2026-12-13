using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Backend.Services;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Backend.Controllers;

[ApiController]
[Route("api/books")]
[Authorize]
public class BooksController : ControllerBase
{
    private const string Staff = Roles.Admin + "," + Roles.Librarian;

    private readonly ApplicationDbContext _db;
    private readonly FileStorageService _files;

    public BooksController(ApplicationDbContext db, FileStorageService files)
    {
        _db = db;
        _files = files;
    }

    /// <summary>Danh sách + tìm kiếm + phân trang — GET /api/books</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        string? search,
        int? categoryId,
        bool? onlyAvailable,
        bool includeInactive = false,
        string? sort = "newest",
        int page = 1,
        int pageSize = 10)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        var q = _db.Books.AsNoTracking().Include(b => b.Category).AsQueryable();

        if (!includeInactive) q = q.Where(b => b.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var k = search.Trim();
            q = q.Where(b => b.Title.Contains(k) || b.Author.Contains(k) || (b.ISBN != null && b.ISBN.Contains(k)));
        }
        if (categoryId is > 0) q = q.Where(b => b.CategoryId == categoryId);
        if (onlyAvailable == true) q = q.Where(b => b.AvailableQuantity > 0);

        var total = await q.CountAsync();

        q = sort switch
        {
            "title" => q.OrderBy(b => b.Title),
            "available" => q.OrderByDescending(b => b.AvailableQuantity),
            "oldest" => q.OrderBy(b => b.CreatedAt),
            _ => q.OrderByDescending(b => b.CreatedAt)
        };

        var items = await q.Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new BookListItem
            {
                Id = b.Id,
                Title = b.Title,
                Author = b.Author,
                Publisher = b.Publisher,
                PublishYear = b.PublishYear,
                ISBN = b.ISBN,
                CategoryId = b.CategoryId,
                CategoryName = b.Category.Name,
                TotalQuantity = b.TotalQuantity,
                AvailableQuantity = b.AvailableQuantity,
                CoverImageUrl = b.CoverImageUrl,
                IsActive = b.IsActive
            })
            .ToListAsync();

        return Ok(ApiResponse<PagedResult<BookListItem>>.Ok(
            PagedResult<BookListItem>.Create(items, page, pageSize, total)));
    }

    /// <summary>Chi tiết sách — GET /api/books/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var book = await _db.Books.AsNoTracking().Include(b => b.Category)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy sách."));

        return Ok(ApiResponse<BookDetailDto>.Ok(new BookDetailDto
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Publisher = book.Publisher,
            PublishYear = book.PublishYear,
            ISBN = book.ISBN,
            CategoryId = book.CategoryId,
            CategoryName = book.Category.Name,
            TotalQuantity = book.TotalQuantity,
            AvailableQuantity = book.AvailableQuantity,
            CoverImageUrl = book.CoverImageUrl,
            IsActive = book.IsActive,
            Description = book.Description,
            ShelfLocation = book.ShelfLocation,
            CreatedAt = book.CreatedAt
        }));
    }

    /// <summary>Thêm sách — POST /api/books</summary>
    [HttpPost]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Create([FromBody] BookUpsertRequest request)
    {
        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return BadRequest(ApiResponse<object>.Fail("Thể loại không tồn tại."));

        if (await _db.Books.AnyAsync(b => b.Title == request.Title && b.Author == request.Author))
            return Conflict(ApiResponse<object>.Fail("Sách này đã có trong thư viện."));

        var book = new Book
        {
            Title = request.Title.Trim(),
            Author = request.Author.Trim(),
            Publisher = request.Publisher?.Trim(),
            PublishYear = request.PublishYear,
            ISBN = request.ISBN?.Trim(),
            CategoryId = request.CategoryId,
            TotalQuantity = request.TotalQuantity,
            AvailableQuantity = request.TotalQuantity,
            Description = request.Description,
            ShelfLocation = request.ShelfLocation,
            IsActive = request.IsActive
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { book.Id }, "Thêm sách thành công."));
    }

    /// <summary>Sửa sách — PUT /api/books/{id}</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Update(int id, [FromBody] BookUpsertRequest request)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy sách."));

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return BadRequest(ApiResponse<object>.Fail("Thể loại không tồn tại."));

        var borrowing = book.TotalQuantity - book.AvailableQuantity;
        if (request.TotalQuantity < borrowing)
            return BadRequest(ApiResponse<object>.Fail(
                $"Đang có {borrowing} cuốn được mượn. Tổng số lượng không được nhỏ hơn {borrowing}."));

        book.Title = request.Title.Trim();
        book.Author = request.Author.Trim();
        book.Publisher = request.Publisher?.Trim();
        book.PublishYear = request.PublishYear;
        book.ISBN = request.ISBN?.Trim();
        book.CategoryId = request.CategoryId;
        book.TotalQuantity = request.TotalQuantity;
        book.AvailableQuantity = request.TotalQuantity - borrowing;
        book.Description = request.Description;
        book.ShelfLocation = request.ShelfLocation;
        book.IsActive = request.IsActive;
        book.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { book.Id }, "Cập nhật sách thành công."));
    }

    /// <summary>Xoá mềm: ẩn sách khỏi danh sách — DELETE /api/books/{id}</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Delete(int id)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy sách."));

        if (book.TotalQuantity != book.AvailableQuantity)
            return BadRequest(ApiResponse<object>.Fail("Sách đang được mượn, không thể xoá."));

        var used = await _db.BorrowSlipDetails.AnyAsync(d => d.BookId == id);

        if (used)
        {
            book.IsActive = false;
            book.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return Ok(ApiResponse<object>.Ok(new { book.Id }, "Sách đã được ẩn (giữ lại lịch sử mượn)."));
        }

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { book.Id }, "Đã xoá sách."));
    }

    /// <summary>Upload ảnh bìa — POST /api/books/{id}/cover</summary>
    [HttpPost("{id:int}/cover")]
    [Authorize(Roles = Staff)]
    [RequestSizeLimit(FileStorageService.MaxSizeBytes + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = FileStorageService.MaxSizeBytes)]
    public async Task<IActionResult> UploadCover(int id, IFormFile file)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id);
        if (book is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy sách."));

        try
        {
            var url = await _files.SaveCoverAsync(file);
            _files.Delete(book.CoverImageUrl);
            book.CoverImageUrl = url;
            book.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            return Ok(ApiResponse<object>.Ok(new { book.CoverImageUrl }, "Upload ảnh bìa thành công."));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ApiResponse<object>.Fail(ex.Message));
        }
    }
}