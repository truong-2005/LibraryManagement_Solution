using Library.Backend.Models;
using Library.Backend.Models.Dtos;
using Library.Data;
using Library.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Library.Backend.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize]
public class CategoriesController : ControllerBase
{
    private const string Staff = Roles.Admin + "," + Roles.Librarian;

    private readonly ApplicationDbContext _db;

    public CategoriesController(ApplicationDbContext db) => _db = db;

    /// <summary>Danh sách thể loại — GET /api/categories</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(bool includeInactive = false)
    {
        var q = _db.Categories.AsNoTracking().AsQueryable();
        if (!includeInactive) q = q.Where(c => c.IsActive);

        var items = await q
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                BookCount = c.Books.Count(b => b.IsActive)
            })
            .ToListAsync();

        return Ok(ApiResponse<List<CategoryDto>>.Ok(items));
    }

    /// <summary>Chi tiết thể loại — GET /api/categories/{id}</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _db.Categories.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                IsActive = c.IsActive,
                BookCount = c.Books.Count(b => b.IsActive)
            })
            .FirstOrDefaultAsync();

        if (item is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy thể loại."));
        return Ok(ApiResponse<CategoryDto>.Ok(item));
    }

    [HttpPost]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Create([FromBody] CategoryUpsertRequest request)
    {
        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name))
            return Conflict(ApiResponse<object>.Fail("Thể loại này đã tồn tại."));

        var category = new Category
        {
            Name = name,
            Description = request.Description,
            IsActive = request.IsActive
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { category.Id }, "Thêm thể loại thành công."));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryUpsertRequest request)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy thể loại."));

        var name = request.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Name == name && c.Id != id))
            return Conflict(ApiResponse<object>.Fail("Thể loại này đã tồn tại."));

        category.Name = name;
        category.Description = request.Description;
        category.IsActive = request.IsActive;
        category.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return Ok(ApiResponse<object>.Ok(new { category.Id }, "Cập nhật thể loại thành công."));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Staff)]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category is null) return NotFound(ApiResponse<object>.Fail("Không tìm thấy thể loại."));

        var bookCount = await _db.Books.CountAsync(b => b.CategoryId == id);
        if (bookCount > 0)
            return BadRequest(ApiResponse<object>.Fail(
                $"Còn {bookCount} sách thuộc thể loại này. Hãy chuyển sách sang thể loại khác trước."));

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        return Ok(ApiResponse<object>.Ok(new { Id = id }, "Đã xoá thể loại."));
    }
}