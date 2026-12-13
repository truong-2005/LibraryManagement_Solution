using Library.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace Library.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BorrowSlip> BorrowSlips => Set<BorrowSlip>();
    public DbSet<BorrowSlipDetail> BorrowSlipDetails => Set<BorrowSlipDetail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ---------- User ----------
        modelBuilder.Entity<User>(e =>
        {
            e.ToTable("Users", t =>
            {
                t.HasCheckConstraint("CK_Users_Role",
                    "[Role] IN ('ADMIN', 'LIBRARIAN', 'READER')");
            });

            e.HasKey(x => x.Id);

            // Mã hội viên = tên đăng nhập -> không được trùng
            e.HasIndex(x => x.MemberCode).IsUnique();

            e.Property(x => x.MemberCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Role).HasMaxLength(20).IsRequired().HasDefaultValue(Roles.Reader);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        // ---------- Reader (1-1 với User) ----------
        modelBuilder.Entity<Reader>(e =>
        {
            e.ToTable("Readers", t =>
            {
                t.HasCheckConstraint("CK_Readers_Status",
                    "[Status] IN ('ACTIVE', 'EXPIRED', 'LOCKED')");
                t.HasCheckConstraint("CK_Readers_MaxBorrowBooks",
                    "[MaxBorrowBooks] > 0");
            });

            e.HasKey(x => x.Id);

            // Mỗi tài khoản chỉ có 1 hồ sơ độc giả
            e.HasIndex(x => x.UserId).IsUnique();

            e.Property(x => x.Gender).HasMaxLength(10);
            e.Property(x => x.Address).HasMaxLength(255);
            e.Property(x => x.IdentityNumber).HasMaxLength(20);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue(ReaderStatus.Active);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.MaxBorrowBooks).HasDefaultValue(3);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Xoá User thì xoá luôn hồ sơ độc giả
            e.HasOne(x => x.User)
             .WithOne(u => u.Reader)
             .HasForeignKey<Reader>(x => x.UserId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- Category ----------
        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Categories");

            e.HasKey(x => x.Id);

            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            e.HasIndex(x => x.Name).IsUnique();
        });

        // ---------- Book ----------
        modelBuilder.Entity<Book>(e =>
        {
            e.ToTable("Books", t =>
            {
                t.HasCheckConstraint("CK_Books_Quantity",
                    "[TotalQuantity] >= 0 AND [AvailableQuantity] >= 0 AND [AvailableQuantity] <= [TotalQuantity]");
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Author).HasMaxLength(150).IsRequired();
            e.Property(x => x.Publisher).HasMaxLength(150);
            e.Property(x => x.ISBN).HasMaxLength(20);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.CoverImageUrl).HasMaxLength(300);
            e.Property(x => x.ShelfLocation).HasMaxLength(50);
            e.Property(x => x.IsActive).HasDefaultValue(true);
            e.Property(x => x.TotalQuantity).HasDefaultValue(0);
            e.Property(x => x.AvailableQuantity).HasDefaultValue(0);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Tìm kiếm nhanh theo tên sách, tác giả, ISBN
            e.HasIndex(x => x.Title);
            e.HasIndex(x => x.Author);
            e.HasIndex(x => x.ISBN);

            // Không cho xoá thể loại khi còn sách thuộc thể loại đó
            e.HasOne(x => x.Category)
             .WithMany(c => c.Books)
             .HasForeignKey(x => x.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- BorrowSlip ----------
        modelBuilder.Entity<BorrowSlip>(e =>
        {
            e.ToTable("BorrowSlips", t =>
            {
                t.HasCheckConstraint("CK_BorrowSlips_Status",
                    "[Status] IN ('PENDING', 'APPROVED', 'REJECTED', 'RETURNED', 'OVERDUE')");
                t.HasCheckConstraint("CK_BorrowSlips_Dates",
                    "[DueDate] >= [BorrowDate]");
            });

            e.HasKey(x => x.Id);

            e.HasIndex(x => x.Code).IsUnique();
            e.HasIndex(x => x.Status);
            e.HasIndex(x => x.ReaderId);

            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired().HasDefaultValue(BorrowStatus.Pending);
            e.Property(x => x.Note).HasMaxLength(500);
            e.Property(x => x.RejectReason).HasMaxLength(500);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

            // Phiếu thuộc về 1 độc giả; còn phiếu mượn thì không xoá độc giả
            e.HasOne(x => x.Reader)
             .WithMany(r => r.BorrowSlips)
             .HasForeignKey(x => x.ReaderId)
             .OnDelete(DeleteBehavior.Restrict);

            // Thủ thư/admin duyệt phiếu (có thể null khi chưa duyệt)
            e.HasOne(x => x.ProcessedBy)
             .WithMany(u => u.ProcessedSlips)
             .HasForeignKey(x => x.ProcessedByUserId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ---------- BorrowSlipDetail ----------
        modelBuilder.Entity<BorrowSlipDetail>(e =>
        {
            e.ToTable("BorrowSlipDetails", t =>
            {
                t.HasCheckConstraint("CK_BorrowSlipDetails_Quantity", "[Quantity] > 0");
            });

            e.HasKey(x => x.Id);

            e.Property(x => x.Condition).HasMaxLength(20);
            e.Property(x => x.Note).HasMaxLength(300);
            e.HasIndex(x => new { x.BorrowSlipId, x.BookId }).IsUnique();

            // Xoá phiếu thì xoá chi tiết
            e.HasOne(x => x.BorrowSlip)
             .WithMany(s => s.Details)
             .HasForeignKey(x => x.BorrowSlipId)
             .OnDelete(DeleteBehavior.Cascade);

            // Không cho xoá sách đã từng có trong phiếu mượn
            e.HasOne(x => x.Book)
             .WithMany(b => b.BorrowSlipDetails)
             .HasForeignKey(x => x.BookId)
             .OnDelete(DeleteBehavior.Restrict);
        });
    }
}