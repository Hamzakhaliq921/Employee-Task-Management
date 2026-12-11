using System.ComponentModel.DataAnnotations.Schema;

namespace LoginSystem.Models
{
    public class Attendance
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }
        public DateOnly WorkDate { get; set; }
        public DateTime CheckInUtc { get; set; }
        public DateTime? CheckOutUtc { get; set; }

        [NotMapped]
        public TimeSpan? Worked => CheckOutUtc - CheckInUtc;
    }
}