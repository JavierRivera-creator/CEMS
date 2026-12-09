
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
	var connectionString = builder.Configuration
									.GetConnectionString("DefaultConnection")
									?? throw new InvalidOperationException(
																	"Connection string 'DefaultConnection' was not found.");

	options.UseSqlServer(connectionString);
});

builder.Services
								.AddIdentity<ApplicationUser, IdentityRole>(options =>
								{
									options.User.RequireUniqueEmail = true;

									options.Password.RequiredLength = 8;
									options.Password.RequireDigit = true;
									options.Password.RequireUppercase = true;
									options.Password.RequireLowercase = true;
									options.Password.RequireNonAlphanumeric = true;

									options.Lockout.MaxFailedAccessAttempts = 5;
									options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
									options.Lockout.AllowedForNewUsers = true;
								})
								.AddEntityFrameworkStores<ApplicationDbContext>()
								.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
	options.LoginPath = "/Account/Login";
	options.AccessDeniedPath = "/Account/AccessDenied";
	options.Cookie.HttpOnly = true;
	options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
	options.SlidingExpiration = true;
});

builder.Services.AddAuthorization();

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
	using var scope = app.Services.CreateScope();

	var context = scope.ServiceProvider
									.GetRequiredService<ApplicationDbContext>();

	var userManager = scope.ServiceProvider
									.GetRequiredService<UserManager<ApplicationUser>>();

	var roleManager = scope.ServiceProvider
									.GetRequiredService<RoleManager<IdentityRole>>();

	var timeProvider = scope.ServiceProvider
									.GetRequiredService<TimeProvider>();

	await context.Database.MigrateAsync();

	await DbInitializer.SeedAsync(
									context,
									userManager,
									roleManager,
									timeProvider,
									builder.Configuration);
}

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
																name: "default",
																pattern: "{controller=Home}/{action=Index}/{id?}")
								.WithStaticAssets();

app.Run();

public partial class Program
{
}
