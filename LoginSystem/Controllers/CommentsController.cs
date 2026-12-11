using LoginSystem.Models;
using LoginSystem.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Controllers;

public class CommentsController : Controller
{
    private const long MaxRequestBytes = 3 * 1024 * 1024;   // 2 MB file + form overhead

    private readonly AppDbContext _db;
    private readonly ScreenshotService _shots;
    private readonly ILogger<CommentsController> _log;

    public CommentsController(AppDbContext db, ScreenshotService shots, ILogger<CommentsController> log)
    {
        _db = db;
        _shots = shots;
        _log = log;
    }

    private string? CurrentUser => HttpContext.Session.GetString("uname");
    private bool IsAdmin => HttpContext.Session.GetString("role") == "Admin";

    // ---------- Admin reply / employee issue or reply ----------
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Add(int taskId, string? message, string? type, IFormFile? screenshot)
    {
        var user = CurrentUser;
        if (user == null) return RedirectToAction("Login", "Home");

        var task = await _db.TodoItems.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task == null) return NotFound();

        var isAdmin = IsAdmin;
        var isAssignee = !string.IsNullOrEmpty(task.AssignedTo)
                         && string.Equals(task.AssignedTo, user, StringComparison.OrdinalIgnoreCase);

        if (!isAdmin && !isAssignee)
        {
            TempData["ErrorMessage"] = "You can only comment on tasks assigned to you.";
            return RedirectToAction("Index", "Dashboard");
        }

        var clean = (message ?? "").Trim();
        var msgError = ValidateMessage(clean);
        if (msgError != null) return Back(taskId, msgError, message, "Add", "comments");

        // The type comes from the form but is checked against what this role may use.
        string chosenType;
        if (string.IsNullOrWhiteSpace(type))
        {
            var lastRole = await _db.TaskComments
                .Where(c => c.TodoItemId == taskId)
                .OrderByDescending(c => c.Id)
                .Select(c => c.AuthorRole)
                .FirstOrDefaultAsync();
            chosenType = isAdmin || lastRole == "Admin" ? TaskComment.Reply : TaskComment.Issue;
        }
        else if (TaskComment.TypesFor(isAdmin).Contains(type))
        {
            chosenType = type;
        }
        else
        {
            return Back(taskId, "That message type is not allowed.", message, "Add", "comments");
        }

        var saveError = await CreateCommentAsync(task, user, isAdmin, chosenType, clean, screenshot, reopen: false);
        if (saveError != null) return Back(taskId, saveError, message, "Add", "comments");

        TempData["CommentSuccess"] = "Comment posted.";
        return RedirectToAction("Details", "Dashboard", new { id = taskId }, "comments");
    }

    // ---------- Admin reopens a done task (reason required) ----------
    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(MaxRequestBytes)]
    public async Task<IActionResult> Reopen(int taskId, string? message, IFormFile? screenshot)
    {
        var user = CurrentUser;
        if (user == null) return RedirectToAction("Login", "Home");

        if (!IsAdmin)
        {
            TempData["ErrorMessage"] = "Only an admin can reopen a task.";
            return RedirectToAction("Index", "Dashboard");
        }

        var task = await _db.TodoItems.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task == null) return NotFound();

        if (!task.IsDone)
            return Back(taskId, "This task is not marked as done.", message, "Reopen", "comments");

        var clean = (message ?? "").Trim();
        var msgError = ValidateMessage(clean);
        if (msgError != null) return Back(taskId, "Please explain the problem before reopening. " + msgError, message, "Reopen", "reopen-form");

        var saveError = await CreateCommentAsync(task, user, true, TaskComment.ReopenReason, clean, screenshot, reopen: true);
        if (saveError != null) return Back(taskId, saveError, message, "Reopen", "reopen-form");

        TempData["CommentSuccess"] = "Task reopened.";
        return RedirectToAction("Details", "Dashboard", new { id = taskId }, "comments");
    }

    // ---------- helpers ----------
    private static string? ValidateMessage(string clean)
    {
        if (clean.Length == 0) return "Please write a message.";
        if (clean.Length > TaskComment.MaxMessageLength)
            return $"The message can be at most {TaskComment.MaxMessageLength} characters.";
        return null;
    }

    private IActionResult Back(int taskId, string error, string? draft, string form, string fragment)
    {
        TempData["CommentError"] = error;
        TempData["CommentDraft"] = draft;
        TempData["CommentDraftAction"] = form;
        return RedirectToAction("Details", "Dashboard", new { id = taskId }, fragment);
    }
    git add.

    /// <summary>Validates and saves the screenshot, then the comment (and the reopen) in ONE SaveChanges.
    /// If saving fails the uploaded file is deleted. Returns an error message or null.</summary>
    private async Task<string?> CreateCommentAsync(
        TodoItem task, string user, bool isAdmin, string type, string message, IFormFile? screenshot, bool reopen)
    {
        string? path = null;

        if (screenshot is { Length: > 0 })
        {
            var fileError = await _shots.ValidateAsync(screenshot);
            if (fileError != null) return fileError;
            path = await _shots.SaveAsync(screenshot);
        }

        try
        {
            _db.TaskComments.Add(new TaskComment
            {
                TodoItemId = task.Id,
                AuthorUsername = user,
                AuthorRole = isAdmin ? "Admin" : "Employee",
                CommentType = type,
                Message = message,
                ScreenshotPath = path,
                CreatedAt = DateTime.UtcNow
            });

            if (reopen) task.IsDone = false;

            await _db.SaveChangesAsync();
            return null;
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Could not save comment for task {TaskId}", task.Id);
            if (path != null) _shots.Delete(path);
            return "Could not save your comment. Please try again.";
        }
    }
}