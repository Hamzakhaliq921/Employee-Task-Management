using Microsoft.AspNetCore.Mvc.Rendering;

namespace LoginSystem.Models
{
    public class AttendancePageViewModel
    {
        public List<Attendance> Records { get; set; } = new();
        public string Month { get; set; } = "";
        public Attendance? OpenRecord { get; set; }          // employee page
        public int? UserId { get; set; }                     // admin filter
        public List<SelectListItem> Employees { get; set; } = new();
    }
}