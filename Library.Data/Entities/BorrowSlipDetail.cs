using System.ComponentModel.DataAnnotations;

namespace Library.Data.Entities;

public static class BookCondition
{
    public const string Good = "GOOD";
    public const string Damaged = "DAMAGED";
    public const string Lost = "LOST";
}

public class BorrowSlipDetail
{
    public int Id { get; set; }

    public int BorrowSlipId { get; set; }
    public BorrowSlip BorrowSlip { get; set; } = null!;

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int Quantity { get; set; } = 1;

    public bool IsReturned { get; set; }
    public DateTime? ReturnedAt { get; set; }

    [MaxLength(20)]
    public string? Condition { get; set; }   // GOOD | DAMAGED | LOST

    [MaxLength(300)]
    public string? Note { get; set; }
}