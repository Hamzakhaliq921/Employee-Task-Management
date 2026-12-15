using LoginSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Services
{
    public static class SubtaskHelper
    {
        // Call AFTER the subtask change has been saved.
        // 100% => task done. Less than 100% => task pending again.
        public static async Task SyncTaskStatusAsync(AppDbContext db, TodoItem task)
        {
            var total = await db.TaskSubtasks.CountAsync(s => s.TodoItemId == task.Id);
            if (total == 0) return;   // no subtasks: leave the task status alone

            var done = await db.TaskSubtasks.CountAsync(s => s.TodoItemId == task.Id && s.IsDone);
            task.IsDone = (done == total);
            await db.SaveChangesAsync();
        }
    }
}