using LoginSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Services;

public static class TaskCommentQueries
{
    /// <summary>Per task: total comments, open-issue flag, and how many comments from OTHER people
    /// this user has not seen yet. Employees only get their own assigned tasks; the admin gets all.</summary>
    public static async Task<Dictionary<int, TaskCommentSummary>> GetSummariesAsync(
        AppDbContext db, string? user, bool isAdmin)
    {
        if (string.IsNullOrEmpty(user)) return new();

        var query = db.TaskComments.AsNoTracking().AsQueryable();
        if (!isAdmin)
            query = query.Where(c => db.TodoItems.Any(t => t.Id == c.TodoItemId && t.AssignedTo == user));

        var rows = await query
            .OrderBy(c => c.Id)
            .Select(c => new { c.Id, c.TodoItemId, c.AuthorUsername, c.AuthorRole, c.CommentType })
            .ToListAsync();

        var seen = await db.TaskCommentReads.AsNoTracking()
            .Where(r => r.Username == user)
            .ToDictionaryAsync(r => r.TodoItemId, r => r.LastSeenCommentId);

        return rows
            .GroupBy(r => r.TodoItemId)
            .ToDictionary(
                g => g.Key,
                g =>
                {
                    var last = g.Last();
                    seen.TryGetValue(g.Key, out var lastSeenId);

                    var unseen = g.Count(r => r.Id > lastSeenId
                        && !string.Equals(r.AuthorUsername, user, StringComparison.OrdinalIgnoreCase));

                    var openIssue = last.AuthorRole == "Employee"
                        && (last.CommentType == TaskComment.Issue || last.CommentType == TaskComment.Reply);

                    return new TaskCommentSummary(g.Count(), openIssue, unseen);
                });
    }
}