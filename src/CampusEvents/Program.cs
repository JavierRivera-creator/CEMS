
using System.Threading.RateLimiting;
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Services
builder.Services.AddControllersWithViews();

var connectionString =
		builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
	if (builder.Environment.IsEnvironment("Testing"))
	{
		// Provisional connection. HTTP test factories replace this
		// DbContext with their own isolated SQL Server database.
		connectionString =
				"Server=(localdb)\\MSSQLLocalDB;Database=Cems_TestHostPlaceholder;Trusted_Connection=True;TrustServerCertificate=True;";
	}
	else
	{
		throw new InvalidOperationException(
				"Connection string 'DefaultConnection' was not found.");
	}
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
		options.UseSqlServer(connectionString));

builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);

// Registration service
builder.Services.AddScoped<RegistrationService>();

// Identity
builder.Services
		.AddIdentity<ApplicationUser, IdentityRole>(options =>
		{
			options.User.RequireUniqueEmail = true;

			options.Password.RequireDigit = true;
			options.Password.RequireLowercase = true;
			options.Password.RequireUppercase = true;
			options.Password.RequireNonAlphanumeric = false;
			options.Password.RequiredLength = 8;

			options.Lockout.MaxFailedAccessAttempts = 5;
			options.Lockout.DefaultLockoutTimeSpan =
					TimeSpan.FromMinutes(15);
			options.Lockout.AllowedForNewUsers = true;
		})
		.AddEntityFrameworkStores<ApplicationDbContext>()
		.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
	options.LoginPath = "/Account/Login";
	options.AccessDeniedPath = "/Account/AccessDenied";
});

// Metadata-only HTTP logging
builder.Services.AddHttpLogging(options =>
{
	options.LoggingFields =
			HttpLoggingFields.RequestMethod |
			HttpLoggingFields.RequestPath |
			HttpLoggingFields.ResponseStatusCode |
			HttpLoggingFields.Duration;

	options.CombineLogs = true;
});

// Rate limiting
builder.Services.AddRateLimiter(options =>
{
	options.RejectionStatusCode =
			StatusCodes.Status429TooManyRequests;

	options.AddPolicy("account-post", httpContext =>
	{
		var path =
					httpContext.Request.Path.Value?.ToLowerInvariant() ?? "/";

		var remoteIp =
					httpContext.Connection.RemoteIpAddress?.ToString()
					?? "unknown";

		var partitionKey = $"{path}:{remoteIp}";

		return RateLimitPartition.GetFixedWindowLimiter(
					partitionKey,
					_ => new FixedWindowRateLimiterOptions
					{
						PermitLimit = 5,
						Window = TimeSpan.FromMinutes(1),
						QueueLimit = 0,
						AutoReplenishment = true
					});
	});

	options.OnRejected = async (context, cancellationToken) =>
	{
		if (context.Lease.TryGetMetadata(
					MetadataName.RetryAfter,
					out var retryAfter))
		{
			context.HttpContext.Response.Headers.RetryAfter =
						Math.Ceiling(retryAfter.TotalSeconds).ToString(
								System.Globalization.CultureInfo.InvariantCulture);
		}

		context.HttpContext.Response.ContentType = "text/plain";

		await context.HttpContext.Response.WriteAsync(
					"Too many account requests. Please try again later.",
					cancellationToken);
	};
});

// Build app
var app = builder.Build();

// Middleware
app.UseHttpLogging();

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// Routes
app.MapControllerRoute(
		name: "default",
		pattern: "{controller=Home}/{action=Index}/{id?}");

// Development seed
if (app.Environment.IsDevelopment())
{
	using var scope = app.Services.CreateScope();

	var services = scope.ServiceProvider;

	var context =
			services.GetRequiredService<ApplicationDbContext>();

	var userManager =
			services.GetRequiredService<UserManager<ApplicationUser>>();

	var roleManager =
			services.GetRequiredService<RoleManager<IdentityRole>>();

	var timeProvider =
			services.GetRequiredService<TimeProvider>();

	await DbInitializer.SeedAsync(
			context,
			userManager,
			roleManager,
			timeProvider,
			builder.Configuration);
}

app.Run();
