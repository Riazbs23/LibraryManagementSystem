using System.Security.Claims;
using LibraryManagementSystem.DTOs;
using LibraryManagementSystem.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static LibraryManagementSystem.DTOs.BookDTOs;

namespace LibraryManagementSystem.Controllers
{
    [Authorize] // Requires either User or Admin role
    [Route("api/[controller]")]
    [ApiController]
    public class BorrowsController : ControllerBase
    {
        private readonly IBookBorrowRepository _borrowRepository;
        private readonly LibraryDbContext _context;

        public BorrowsController(
            IBookBorrowRepository borrowRepository,
            LibraryDbContext context)
        {
            _borrowRepository = borrowRepository;
            _context = context;
        }


        [HttpGet("my-borrows")]
        public async Task<IActionResult> GetUserBorrows()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                var borrows = await _borrowRepository.GetUserBorrowsAsync(userId);

                return Ok(borrows);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error retrieving borrow history");
            }
        }

        [HttpPost("borrow")]
        public async Task<IActionResult> BorrowBook([FromBody] BorrowRequestDTO request)
        {
            try
            {
                // Get user ID from token
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null)
                    return Unauthorized("Invalid token - missing user ID");

                if (!int.TryParse(userIdClaim.Value, out int userId))
                    return Unauthorized("Invalid user ID format");

                // Verify user exists and has borrowing privileges
                var user = await _context.Users.FindAsync(userId);
                if (user == null)
                    return NotFound("User not found");

                // Proceed with borrowing
                var borrowRequest = new BorrowRequestDTO
                {
                    BookId = request.BookId,
                    DueDate = request.DueDate,
                    UserId = userId
                };

                var borrow = await _borrowRepository.BorrowBookAsync(borrowRequest);
                return Ok(borrow);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        [HttpPost("extend")]
        public async Task<IActionResult> ExtendBorrow([FromBody] ExtensionRequestDTO request)
        {
            try
            {
                // Get user ID from token
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);

                // Verify the borrow record belongs to this user
                var borrow = await _context.BookBorrows
                    .FirstOrDefaultAsync(b => b.BorrowId == request.BorrowId && b.UserId == userId);

                if (borrow == null)
                {
                    return NotFound("Borrow record not found or doesn't belong to you");
                }

                var success = await _borrowRepository.ExtendBorrowAsync(
                    request.BorrowId,
                    request.NewDueDate);

                return Ok(new
                {
                    Message = "Due date extended successfully",
                    NewDueDate = request.NewDueDate.ToString("yyyy-MM-dd")
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Error extending due date");
            }
        }


        [HttpPost("return/{borrowId}")]
        public async Task<IActionResult> ReturnBook(int borrowId)
        {
            try
            {
                await _borrowRepository.ReturnBookAsync(borrowId);
                return Ok(new { message = "Book returned successfully" });
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
