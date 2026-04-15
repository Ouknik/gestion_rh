using gestion_rh.Data;
using gestion_rh.Configuration;
using gestion_rh.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var configuredConnection = builder.Configuration.GetConnectionString("DefaultConnection");
var dbProvider = Environment.GetEnvironmentVariable("ACCESSPOS_DB_CONNECTION");
var workflowHoursPerLeaveDay = builder.Configuration.GetValue<decimal>($"{WorkflowOptions.SectionName}:OvertimeHoursPerLeaveDay", 8m);

var workflowHoursEnv = Environment.GetEnvironmentVariable("ACCESSPOS_OVERTIME_HOURS_PER_LEAVE_DAY");
if (decimal.TryParse(workflowHoursEnv, out var workflowHoursValue) && workflowHoursValue > 0)
{
    workflowHoursPerLeaveDay = workflowHoursValue;
}

if (string.Equals(dbProvider, "sqlsrv", StringComparison.OrdinalIgnoreCase))
{
    var host = Environment.GetEnvironmentVariable("ACCESSPOS_DB_HOST") ?? "127.0.0.1";
    var port = Environment.GetEnvironmentVariable("ACCESSPOS_DB_PORT") ?? "1433";
    var database = Environment.GetEnvironmentVariable("ACCESSPOS_DB_DATABASE") ?? "gestion_rh";
    var username = Environment.GetEnvironmentVariable("ACCESSPOS_DB_USERNAME") ?? "sa";
    var password = Environment.GetEnvironmentVariable("ACCESSPOS_DB_PASSWORD") ?? string.Empty;

    configuredConnection = $"Server={host},{port};Database={database};User Id={username};Password={password};TrustServerCertificate=True;MultipleActiveResultSets=true";
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(configuredConnection));

builder.Services.Configure<WorkflowOptions>(options =>
{
    options.OvertimeHoursPerLeaveDay = workflowHoursPerLeaveDay;
});

builder.Services.AddScoped<IHistoryService, HistoryService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await DbInitializer.SeedAsync(services);
}

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
