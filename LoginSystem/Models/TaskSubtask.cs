using System.ComponentModel.DataAnnotations;

namespace LoginSystem.Models
{
    public class TaskSubtask
    {
        public int Id { get; set; }
        public int TodoItemId { get; set; }

        [Required, StringLength(200)]
        public string Title { get; set; } = "";

        public bool IsDone { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? CompletedAt { get; set; }
    }
}