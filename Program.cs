using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using version1.Services;
using version1.Data;

var builder = WebApplication.CreateBuilder(args);
// Add services to the container.
builder.Services.AddControllersWithViews();
// Register the local SQLite database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=local_storage.db"));
// Enable Windows Auth for both Kestrel and IIS
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme).AddNegotiate();

builder.Services.Configure<IISServerOptions>(options =>
{
    options.AutomaticAuthentication = true;
});

// Register your repositories
builder.Services.AddScoped<TruckIdleRepository>();
builder.Services.AddSingleton<DataPreloaderService>();

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});

// Add Claims Transformation to allow role selection
builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<IClaimsTransformation, ClaimsTransformer>();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Account/SplashScreen");
    app.UseHsts();
}

// Ensure database is created and start initial data loading
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();
    // Safety check: Ensure MARIAM.OSAMA is in the database as Admin
    // This is useful if the database already existed before the seed was added
    var targetUser = "MARIAM.OSAMA";
    var dbUser = context.Users.FirstOrDefault(u => u.Username.ToUpper() == targetUser);
    if (dbUser == null)
    {
        context.Users.Add(new version1.Models.AppUser 
        { 
            Username = targetUser, 
            Role = version1.Models.UserRole.Admin 
        });
    }
    else
    {
        dbUser.Role = version1.Models.UserRole.Admin;
    }
    context.SaveChanges();
    var preloader = scope.ServiceProvider.GetRequiredService<DataPreloaderService>();
    var repo = scope.ServiceProvider.GetRequiredService<TruckIdleRepository>();
    preloader.StartGlobalLoading(repo);
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePages(context => {
    var response = context.HttpContext.Response;
    if (response.StatusCode == (int)System.Net.HttpStatusCode.Forbidden)
    {
        response.Redirect("/Account/AccessDenied");
    }
    return Task.CompletedTask;
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=SplashScreen}/{id?}");
app.Run();
public class ClaimsTransformer : IClaimsTransformation
{
    private readonly IServiceProvider _serviceProvider;
    public ClaimsTransformer(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var identity = principal.Identity as ClaimsIdentity;
        if (identity != null && identity.IsAuthenticated)
        {
            // Try to get username from multiple sources as some Windows setups don't populate Identity.Name immediately
            var username = principal.Identity.Name ?? 
                           principal.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value ??
                           principal.Claims.FirstOrDefault(c => c.Type.Contains("nameidentifier"))?.Value;
            if (string.IsNullOrEmpty(username)) 
            {
                Console.WriteLine("[Auth] Identity is authenticated but NO username found in claims.");
                return principal;
            }
            Console.WriteLine($"[Auth] Detected Windows User: {username}");
            // Normalize username for comparison
            var cleanUsername = username.Split('\\').Last().ToUpper();

            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                // Check if user exists in database
                var dbUser = await context.Users.FirstOrDefaultAsync(u => 
                    u.Username.ToUpper().Trim() == cleanUsername.Trim() || 
                    u.Username.ToUpper().Trim() == username.ToUpper().Trim());
                if (dbUser == null)
                {
                    Console.WriteLine($"[Auth] User '{username}' NOT found in database.");
                    return principal; 
                }
                var selectedRole = dbUser.Role;
                Console.WriteLine($"[Auth] User '{username}' found. Role: {selectedRole}");
                var claims = new List<Claim>();
                // Keep existing claims (like Name, SID etc)
                claims.AddRange(principal.Claims);
                // Add roles based on database entry
                if (selectedRole == version1.Models.UserRole.Admin)
                {
                    claims.Add(new Claim(ClaimTypes.Role, "Admin"));
                    claims.Add(new Claim(ClaimTypes.Role, "Supervisor"));
                    claims.Add(new Claim(ClaimTypes.Role, "User"));
                }
                else if (selectedRole == version1.Models.UserRole.Supervisor)
                {
                    claims.Add(new Claim(ClaimTypes.Role, "Supervisor"));
                    claims.Add(new Claim(ClaimTypes.Role, "User"));
                }
                else if (selectedRole == version1.Models.UserRole.User)
                {
                    claims.Add(new Claim(ClaimTypes.Role, "User"));
                }

                // Remove duplicates if any
                var uniqueClaims = claims.GroupBy(c => new { c.Type, c.Value }).Select(g => g.First()).ToList();

                var newIdentity = new ClaimsIdentity(
                    uniqueClaims,
                    identity.AuthenticationType,
                    identity.NameClaimType,
                    ClaimTypes.Role);
                return new ClaimsPrincipal(newIdentity);
            }
        }
        return principal;
    }
}
