using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace LoginSystem.Models;

public partial class AppDbContext : DbContext
{
    public AppDbContext()
    {
    }

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<User> Users { get; set; }
    public DbSet<TodoItem> TodoItems { get; set; }
    public DbSet<UserProfile> UserProfiles { get; set; }
    public DbSet<TaskComment> TaskComments { get; set; }
    public DbSet<TaskCommentRead> TaskCommentReads { get; set; }
    public DbSet<TaskSubtask> TaskSubtasks { get; set; }

    public DbSet<Attendance> Attendances { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Users__3214EC077C9DE73A");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
