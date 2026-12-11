using System;
using System.Collections.Generic;

namespace LoginSystem.Models;

public partial class TodoItem
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string? Notes { get; set; }

    public bool IsDone { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? OwnerUsername { get; set; }

    public string? AssignedTo { get; set; }
    public DateTime? DeadlineUtc { get; set; }
}
