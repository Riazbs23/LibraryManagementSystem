using System.ComponentModel.DataAnnotations;

namespace LibraryManagementSystem.Models
{
    public class DonationRequest
    {
        [Key]
        public int RequestId { get; set; }
        public int UserId { get; set; }
        public User User { get; set; }
        public string BookTitle { get; set; }
        public string AuthorName { get; set; }
        public string Reason { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
