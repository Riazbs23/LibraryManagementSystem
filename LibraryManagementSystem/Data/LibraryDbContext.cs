using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

public class LibraryDbContext : DbContext
{
    public LibraryDbContext(DbContextOptions<LibraryDbContext> options) : base(options)
    {
    }

    public DbSet<Category> Categories { get; set; }
    public DbSet<Author> Authors { get; set; }
    public DbSet<Book> Books { get; set; }
    public DbSet<User> Users { get; set; }
    public DbSet<BookBorrow> BookBorrows { get; set; }
    public DbSet<BookRating> BookRatings { get; set; }
    public DbSet<DonationRequest> DonationRequests { get; set; }
    public DbSet<SystemSettings> SystemSettings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure BookBorrow
        modelBuilder.Entity<BookBorrow>(entity =>
        {
            entity.HasKey(e => e.BorrowId);
            entity.HasOne(e => e.Book)
                  .WithMany(e => e.BookBorrows)
                  .HasForeignKey(e => e.BookId);
            entity.HasOne(e => e.User)
                  .WithMany(e => e.BookBorrows)
                  .HasForeignKey(e => e.UserId);
        });

        // Configure BookRating
        modelBuilder.Entity<BookRating>(entity =>
        {
            entity.HasKey(e => e.RatingId);
            entity.HasIndex(e => new { e.BookId, e.UserId }).IsUnique();
            entity.HasOne(e => e.Book)
                  .WithMany(e => e.BookRatings)
                  .HasForeignKey(e => e.BookId);
            entity.HasOne(e => e.User)
                  .WithMany(e => e.BookRatings)
                  .HasForeignKey(e => e.UserId);
        });

        // Configure DonationRequest
        modelBuilder.Entity<DonationRequest>(entity =>
        {
            entity.HasKey(e => e.RequestId);
            entity.HasOne(e => e.User)
                  .WithMany(e => e.DonationRequests)
                  .HasForeignKey(e => e.UserId);
        });

        // Seed initial system settings
        modelBuilder.Entity<SystemSettings>().HasData(
            new SystemSettings { SettingId = 1 }
        );
    }
}