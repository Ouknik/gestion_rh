using gestion_rh.Models;
using Microsoft.EntityFrameworkCore;

namespace gestion_rh.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<LeaveRequest> LeaveRequests => Set<LeaveRequest>();
    public DbSet<OvertimeRequest> OvertimeRequests => Set<OvertimeRequest>();
    public DbSet<ActionHistory> ActionHistories => Set<ActionHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Role>()
            .HasIndex(r => r.Name)
            .IsUnique();

        modelBuilder.Entity<Employee>()
            .HasIndex(e => e.Email)
            .IsUnique();

        modelBuilder.Entity<Employee>()
            .Property(e => e.LeaveBalanceDays)
            .HasPrecision(10, 2)
            .HasDefaultValue(30m);

        modelBuilder.Entity<ActionHistory>()
            .HasOne(h => h.Actor)
            .WithMany()
            .HasForeignKey(h => h.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ActionHistory>()
            .HasIndex(h => h.CreatedAt);

        modelBuilder.Entity<LeaveRequest>()
            .HasOne(l => l.Employee)
            .WithMany(e => e.LeaveRequests)
            .HasForeignKey(l => l.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LeaveRequest>()
            .HasOne(l => l.ApprovedByManager)
            .WithMany()
            .HasForeignKey(l => l.ApprovedByManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LeaveRequest>()
            .HasOne(l => l.ApprovedByRH)
            .WithMany()
            .HasForeignKey(l => l.ApprovedByRHId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OvertimeRequest>()
            .Property(o => o.Hours)
            .HasPrecision(10, 2);

        modelBuilder.Entity<OvertimeRequest>()
            .HasOne(o => o.Employee)
            .WithMany(e => e.OvertimeRequests)
            .HasForeignKey(o => o.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OvertimeRequest>()
            .HasOne(o => o.ApprovedByManager)
            .WithMany()
            .HasForeignKey(o => o.ApprovedByManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OvertimeRequest>()
            .HasOne(o => o.ApprovedByRH)
            .WithMany()
            .HasForeignKey(o => o.ApprovedByRHId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
