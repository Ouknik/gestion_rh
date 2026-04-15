using gestion_rh.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace gestion_rh.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var hasMigrations = context.Database.GetMigrations().Any();
        if (hasMigrations)
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        if (await context.Roles.AnyAsync())
        {
            return;
        }

        var roles = new List<Role>
        {
            new() { Name = "Admin" },
            new() { Name = "Manager" },
            new() { Name = "RH" },
            new() { Name = "Employee" }
        };

        context.Roles.AddRange(roles);
        await context.SaveChangesAsync();

        var hasher = new PasswordHasher<Employee>();
        var employees = new List<Employee>
        {
            new()
            {
                FullName = "Admin System",
                Email = "admin@gestionrh.local",
                Department = "Direction",
                Position = "System Administrator",
                RoleId = roles.Single(r => r.Name == "Admin").Id,
                LeaveBalanceDays = 30
            },
            new()
            {
                FullName = "Manager Team",
                Email = "manager@gestionrh.local",
                Department = "Operations",
                Position = "Operations Manager",
                RoleId = roles.Single(r => r.Name == "Manager").Id,
                LeaveBalanceDays = 30
            },
            new()
            {
                FullName = "RH Officer",
                Email = "rh@gestionrh.local",
                Department = "Human Resources",
                Position = "RH Specialist",
                RoleId = roles.Single(r => r.Name == "RH").Id,
                LeaveBalanceDays = 30
            },
            new()
            {
                FullName = "Employee User",
                Email = "employee@gestionrh.local",
                Department = "Operations",
                Position = "Business Analyst",
                RoleId = roles.Single(r => r.Name == "Employee").Id,
                LeaveBalanceDays = 30
            }
        };

        foreach (var employee in employees)
        {
            employee.PasswordHash = hasher.HashPassword(employee, "Pass@123");
        }

        context.Employees.AddRange(employees);
        await context.SaveChangesAsync();
    }
}
