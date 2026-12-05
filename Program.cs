using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetCare.Constants;
using VetCare.Data;
using VetCare.MCP;
using VetCare.Models;
using VetCare.Services;
using VetCare.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Database configuration
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// Identity configuration
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

// MCP bearer token authentication
builder.Services.AddAuthentication()
    .AddBearerToken(
        IdentityConstants.BearerScheme,
        options =>
        {
            options.BearerTokenExpiration =
                TimeSpan.FromMinutes(30);
        });

// MCP authorization policy
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPetOwner", policy =>
    {
        policy.AddAuthenticationSchemes(
            IdentityConstants.BearerScheme);

        policy.RequireAuthenticatedUser();
        policy.RequireRole(RoleNames.PetOwner);
    });
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();

// API antiforgery protection
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

// Shared application services
builder.Services.AddScoped<
    IAppointmentService,
    AppointmentService>();

builder.Services.AddScoped<
    IAvailabilityService,
    AvailabilityService>();

builder.Services.AddScoped<
    IVaccinationService,
    VaccinationService>();

// MCP server configuration
builder.Services
    .AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.Stateless = true;
    })
    .WithTools<VetCareTools>();

var app = builder.Build();

// Seed application roles
using (var scope = app.Services.CreateScope())
{
    await RoleSeeder.SeedRolesAsync(scope.ServiceProvider);

    await AdminSeeder.SeedAdminAsync(
        scope.ServiceProvider,
        app.Configuration);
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// REST API endpoints
app.MapControllers();

app.MapRazorPages();

// Protected MCP endpoint
app.MapMcp("/mcp")
    .RequireAuthorization("McpPetOwner");

app.Run();