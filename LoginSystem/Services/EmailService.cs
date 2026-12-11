// STEP 6: NEW file. Save as Services/EmailService.cs
// It sends the email. It needs DeadlineUtc from your deadline feature.
using LoginSystem.Models;
using MailKit;                 // new: fixes both errors
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LoginSystem.Services
{
    public class EmailService
    {
        private readonly AppDbContext _db;
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(AppDbContext db, IOptions<EmailSettings> settings,
            ILogger<EmailService> logger)
        {
            _db = db;
            _settings = settings.Value;
            _logger = logger;
        }

        // Returns null if all is well, otherwise a warning for the Admin.
        // It never throws, so a mail problem cannot break saving a task.
        public async Task<string?> NotifyAssigneeAsync(int taskId, string? adminUsername)
        {
            string? claimedFor = null;
            try
            {
                var task = await _db.TodoItems.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == taskId);
                if (task == null) return null;

                var assignee = task.AssignedTo;
                if (string.IsNullOrWhiteSpace(assignee))
                {
                    // Unassigned: a later assignment should email again
                    await _db.Database.ExecuteSqlInterpolatedAsync(
                        $"DELETE FROM dbo.TaskEmailLog WHERE TodoItemId = {taskId}");
                    return null;
                }

                // Already emailed this person for this task
                if (!await ClaimAsync(taskId, assignee)) return null;
                claimedFor = assignee;

                var address = await _db.Users
                    .Where(u => u.Username == assignee)
                    .Select(u => u.Email)
                    .FirstOrDefaultAsync();

                if (string.IsNullOrWhiteSpace(address) ||
                    !MailboxAddress.TryParse(address, out var to))
                {
                    await ReleaseAsync(taskId, assignee);
                    return $"Task saved, but {assignee} has no valid email address.";
                }

                // Pakistan time is UTC+5
                var deadline = task.DeadlineUtc.HasValue
                    ? task.DeadlineUtc.Value.AddHours(5).ToString("dd MMM yyyy, hh:mm tt") + " (PKT)"
                    : "No deadline";
                var notes = string.IsNullOrWhiteSpace(task.Notes) ? "No notes" : task.Notes;

                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
                message.To.Add(to);
                message.Subject = $"Task assigned to you: {task.Title}";
                message.Body = new TextPart("plain")
                {
                    Text = $"Hello {assignee},\n\n" +
                           "A task has been assigned to you.\n\n" +
                           $"Title: {task.Title}\n" +
                           $"Notes: {notes}\n" +
                           $"Deadline: {deadline}\n" +
                           $"Assigned by: {adminUsername}\n"
                };

                await SendAsync(message);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Email for task {TaskId} failed", taskId);

                if (claimedFor != null)
                {
                    try { await ReleaseAsync(taskId, claimedFor); }
                    catch (Exception releaseEx)
                    {
                        _logger.LogError(releaseEx, "Could not reset email log for task {TaskId}", taskId);
                    }
                }
                return "Task saved, but the email could not be sent. Edit the task and save to retry.";
            }
        }

        // Records the send BEFORE sending, so two requests cannot both send
        private async Task<bool> ClaimAsync(int taskId, string username)
        {
            var rows = await _db.Database.ExecuteSqlInterpolatedAsync($@"
                UPDATE dbo.TaskEmailLog
                SET SentTo = {username}, SentAtUtc = SYSUTCDATETIME()
                WHERE TodoItemId = {taskId} AND SentTo <> {username};

                INSERT INTO dbo.TaskEmailLog (TodoItemId, SentTo, SentAtUtc)
                SELECT {taskId}, {username}, SYSUTCDATETIME()
                WHERE NOT EXISTS (SELECT 1 FROM dbo.TaskEmailLog WITH (UPDLOCK, HOLDLOCK)
                                  WHERE TodoItemId = {taskId});");
            return rows > 0;
        }

        // Undoes the record when sending failed
        private Task ReleaseAsync(int taskId, string username) =>
            _db.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM dbo.TaskEmailLog WHERE TodoItemId = {taskId} AND SentTo = {username}");

        private async Task SendAsync(MimeMessage message)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var client = new MailKit.Net.Smtp.SmtpClient();

            await client.ConnectAsync(_settings.Host, _settings.Port,
                SecureSocketOptions.StartTls, timeout.Token);
            await client.AuthenticateAsync(_settings.Username, _settings.Password, timeout.Token);
            await client.SendAsync(message, timeout.Token);

            // Already sent, so a disconnect error is not a failure
            try { await client.DisconnectAsync(true, timeout.Token); }
            catch (Exception ex) { _logger.LogWarning(ex, "SMTP disconnect failed"); }
        }
    }
}