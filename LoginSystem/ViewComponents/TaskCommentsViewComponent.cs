using LoginSystem.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.ViewComponents;

public class TaskCommentsViewComponent : ViewComponent
{
    private readonly AppDbContext _db;

    public TaskCommentsViewComponent(AppDbContext db) => _db = db;

    public async Task<IViewComponentResult> InvokeAsync(int taskId)
    {
        var task = await _db.TodoItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId);
        if (task == null) return Content(string.Empty);

        var user = HttpContext.Session.GetString("uname");
        var isAdmin = HttpContext.Session.GetString("role") == "Admin";
        var isAssignee = !string.IsNullOrEmpty(user)
                         && !string.IsNullOrEmpty(task.AssignedTo)
                         && string.Equals(task.AssignedTo, user, StringComparison.OrdinalIgnoreCase);

        // Private thread: only the admin and the assigned employee can see it.
        if (!isAdmin && !isAssignee) return Content(string.Empty);

        var comments = await _db.TaskComments.AsNoTracking()
            .Where(c => c.TodoItemId == taskId)
            .OrderBy(c => c.CreatedAt).ThenBy(c => c.Id)      // oldest first
            .ToListAsync();

        // Opening the thread marks everything in it as seen by this user.
        if (!string.IsNullOrEmpty(user) && comments.Count > 0)
        {
            var newestId = comments.Max(c => c.Id);
            try
            {
                var read = await _db.TaskCommentReads
                    .FirstOrDefaultAsync(r => r.TodoItemId == taskId && r.Username == user);
                if (read == null)
                    _db.TaskCommentReads.Add(new TaskCommentRead { TodoItemId = taskId, Username = user, LastSeenCommentId = newestId });
                else if (read.LastSeenCommentId < newestId)
                    read.LastSeenCommentId = newestId;
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException) { /* e.g. two tabs at once; not important */ }
        }

        var vm = new TaskCommentsViewModel
        {
            TaskId = taskId,
            IsAdmin = isAdmin,
            CanComment = isAdmin || isAssignee,               // UI only; the controller re-checks
            CanReopen = isAdmin && task.IsDone,
            Comments = comments,
            DefaultType = isAdmin ? TaskComment.Reply
                : (comments.LastOrDefault()?.AuthorRole == "Admin" ? TaskComment.Reply : TaskComment.Issue),
            Error = TempData["CommentError"] as string,
            Success = TempData["CommentSuccess"] as string,
            Draft = TempData["CommentDraft"] as string,
            DraftAction = TempData["CommentDraftAction"] as string
        };

        return View(vm);
    }
}