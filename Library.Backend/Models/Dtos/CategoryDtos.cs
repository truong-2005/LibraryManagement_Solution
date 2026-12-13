using System.ComponentModel.DataAnnotations;

namespace Library.Backend.Models.Dtos;

public class CategoryDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int BookCount { get; set; }
}

public class CategoryUpsertRequest
{
    [Required(ErrorMessage = "Vui lòng nhập tên thể loại")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}