using System.ComponentModel.DataAnnotations;

namespace LoginSystem.Models;

public class TaskComment
{
    public const string Issue = "Issue";
    public const string Reply = "Reply";
    public const string ReopenReason = "ReopenReason";
    public const string Done = "Done";
    public const string Update = "Update";
    public const string Instruction = "Instruction";

    // Types a user may CHOOSE when sending a message (ReopenReason only comes from the Reopen form).
    public static readonly string[] EmployeeTypes = { Issue, Reply, Update, Done };
    public static readonly string[] AdminTypes = { Reply, Instruction };
    public static string[] TypesFor(bool isAdmin) => isAdmin ? AdminTypes : EmployeeTypes;

    public static string Label(string type) => type switch
    {
        ReopenReason => "Reopened",
        _ => type
    };
    public const int MaxMessageLength = 1000;

    public int Id { get; set; }

    public int TodoItemId { get; set; }
    public TodoItem? TodoItem { get; set; }

    [Required, StringLength(100)]
    public string AuthorUsername { get; set; } = "";

    [Required, StringLength(20)]
    public string AuthorRole { get; set; } = "Employee";   // "Admin" or "Employee"

    [Required, StringLength(20)]
    public string CommentType { get; set; } = Reply;

    [Required, StringLength(MaxMessageLength)]
    public string Message { get; set; } = "";

    [StringLength(260)]
    public string? ScreenshotPath { get; set; }             // e.g. /uploads/screenshots/GUID.png

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class TaskCommentsViewModel
{
    public int TaskId { get; set; }
    public bool IsAdmin { get; set; }
    public bool CanComment { get; set; }
    public bool CanReopen { get; set; }
    public List<TaskComment> Comments { get; set; } = new();

    public string? Error { get; set; }
    public string? Success { get; set; }
    public string? Draft { get; set; }
    public string DefaultType { get; set; } = TaskComment.Reply;
    public string? DraftAction { get; set; }   // "Add" or "Reopen": which form gets the draft back
}

public record TaskCommentSummary(int Count, bool OpenIssue, int Unseen = 0);

/// <summary>Remembers, per task and per user, the newest comment that user has already seen.</summary>
public class TaskCommentRead
{
    public int Id { get; set; }
    public int TodoItemId { get; set; }
    public string Username { get; set; } = "";
    public int LastSeenCommentId { get; set; }
}