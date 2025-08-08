using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagementSystem.Repositories
{
    public class BookBorrowRepository : IBookBorrowRepository
    {
        private readonly LibraryDbContext _context;

        public BookBorrowRepository(LibraryDbContext context)
        {
            _context = context;
        }

        // Repositories/BookBorrowRepository.cs
        public async Task<BookBorrow> BorrowBookAsync(BorrowRequestDTO request)
        {
            // Validate due date
            if (request.DueDate <= DateTime.UtcNow)
                throw new ArgumentException("Due date must be in the future");

            // Check book availability
            var book = await _context.Books.FindAsync(request.BookId);
            if (book == null) throw new KeyNotFoundException("Book not found");
            if (book.AvailableCopies <= 0) throw new InvalidOperationException("No copies available");

            // Check user exists
            var userExists = await _context.Users.AnyAsync(u => u.UserId == request.UserId);
            if (!userExists) throw new KeyNotFoundException("User not found");

            // Create borrow record
            var borrow = new BookBorrow
            {
                BookId = request.BookId,
                UserId = request.UserId,
                BorrowDate = DateTime.UtcNow,
                DueDate = request.DueDate,
                Status = "Borrowed"
            };

            book.AvailableCopies--;
            _context.BookBorrows.Add(borrow);
            await _context.SaveChangesAsync();

            return borrow;
        }

        public async Task ReturnBookAsync(int borrowId)
        {
            var borrow = await _context.BookBorrows
                .Include(b => b.Book)
                .FirstOrDefaultAsync(b => b.BorrowId == borrowId);

            if (borrow == null) throw new Exception("Borrow record not found");

            borrow.Book.AvailableCopies++;
            borrow.ReturnDate = DateTime.UtcNow;
            borrow.Status = "Returned";
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<BookBorrow>> GetUserBorrowsAsync(int userId)
        {
            return await _context.BookBorrows
                .Where(b => b.UserId == userId)
                .Include(b => b.Book)
                .ToListAsync();
        }

        public async Task<bool> ExtendBorrowAsync(int borrowId, DateTime newDueDate)
        {
            var borrow = await _context.BookBorrows
                .FirstOrDefaultAsync(b => b.BorrowId == borrowId);

            if (borrow == null) return false;

            // Validate new due date is after current due date
            if (newDueDate <= borrow.DueDate)
            {
                throw new ArgumentException("New due date must be after current due date");
            }

            // Check maximum extension period (e.g., 30 days max)
            var maxExtension = borrow.DueDate.AddDays(30);
            if (newDueDate > maxExtension)
            {
                throw new ArgumentException($"Cannot extend beyond {maxExtension:yyyy-MM-dd}");
            }

            // Check if already extended too many times
            if (borrow.ExtensionCount >= 2) // Example: max 2 extensions
            {
                throw new InvalidOperationException("Maximum extensions reached");
            }

            borrow.DueDate = newDueDate;
            borrow.ExtensionCount++;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<List<BorrowDetailsDTO>> GetUserAllBorrowsAsync(int userId)
        {
            return await _context.BookBorrows
        .Where(b => b.UserId == userId)
        .Select(b => new BorrowDetailsDTO
        {
            BorrowId = b.BorrowId,
            BookId = b.BookId,
            BookTitle = b.Book.Title,
            BookCoverImage = b.Book.CoverImagePath,
            BorrowDate = b.BorrowDate,
            DueDate = b.DueDate,
            ReturnDate = b.ReturnDate,
            Status = b.Status,
            ExtensionsUsed = b.ExtensionCount,
            CanBeExtended = b.Status == "Borrowed" &&
                          b.ExtensionCount < 2 &&
                          b.DueDate > DateTime.UtcNow
        })
        .OrderByDescending(b => b.BorrowDate)
        .ToListAsync();
        }
    }
}