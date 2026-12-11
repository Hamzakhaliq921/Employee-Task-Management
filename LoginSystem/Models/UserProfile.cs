using System.ComponentModel.DataAnnotations;

namespace LoginSystem.Models
{
    public class UserProfile
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }

        [StringLength(100)] public string? FullName { get; set; }
        [Phone, StringLength(30)] public string? Phone { get; set; }
        [DataType(DataType.Date)] public DateTime? DateOfBirth { get; set; }
        [StringLength(250)] public string? Address { get; set; }
        [StringLength(100)] public string? City { get; set; }
        [StringLength(100)] public string? Country { get; set; }
        [StringLength(100)] public string? Education { get; set; }
        [StringLength(150)] public string? Institution { get; set; }
        [StringLength(500)] public string? Bio { get; set; }
        public string? ProfileImagePath { get; set; }
    }
}
