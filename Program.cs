using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using OTMS.Blazor.Components;
using OTMS.Blazor.Data;
using OTMS.Blazor.Services;

var builder = WebApplication.CreateBuilder(args);
var patientPhotoDirectory = builder.Configuration["PatientPhotos:Path"]
    ?? builder.Configuration["photoPath"]
    ?? @"C:\easytime\files\biophoto\6b969e80f3ff11e9afc7acde48001122";

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/auth/logout";
        options.AccessDeniedPath = "/access-denied";
        options.Cookie.Name = "OTMS.Auth";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.DefaultPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .AddRequirements(new PagePrivilegeRequirement())
        .Build();
});
builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<Db>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<MenuService>();
builder.Services.AddScoped<IAuthorizationHandler, PagePrivilegeHandler>();
builder.Services.AddScoped<UnitAccessService>();
builder.Services.AddScoped<OtmsRepository>();
builder.Services.AddScoped<ToastService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Legacy-compatible login handled as a normal form POST so the auth cookie is issued by the server.
app.MapPost("/auth/login", async (HttpContext ctx, AuthService auth) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var username = form["username"].ToString().Trim();
    var password = form["password"].ToString();
    var returnUrl = form["returnUrl"].ToString();
    var remember = form["remember"].ToString() == "1";

    if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/'))
        returnUrl = "/";

    // Same core logic as old Login.aspx.cs: validate Users_Master (legacy base64/plain password) + legacy rs super user.
    var user = await auth.ValidateAsync(username, password);
    if (user is null)
        return Results.Redirect("/login?error=1&u=" + Uri.EscapeDataString(username));

    var claims = new List<Claim>
    {
        new(ClaimTypes.Name, user.UserName),
        new("Role", user.Role),
        new("Unit", user.Unit),
        new("RoleDisplay", user.RoleDisplay),
        new("UnitName", user.UnitName),
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties
        {
            IsPersistent = remember,
            ExpiresUtc = remember ? DateTimeOffset.UtcNow.AddDays(7) : DateTimeOffset.UtcNow.AddHours(8)
        });

    return Results.Redirect(returnUrl);
}).DisableAntiforgery();

// Platform admin sign-in: checks the admin ID and password stored in Sft_Settings only.
app.MapPost("/auth/platform-login", async (HttpContext ctx, AuthService auth) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var username = form["username"].ToString().Trim();
    var password = form["password"].ToString();
    var returnUrl = form["returnUrl"].ToString();

    if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/'))
        returnUrl = "/";

    var user = await auth.ValidatePlatformAdminAsync(username, password);
    if (user is null)
        return Results.Redirect("/platform?error=1");

    var claims = new List<Claim>
    {
        new(ClaimTypes.Name, user.UserName),
        new("Role", user.Role),
        new("Unit", user.Unit),
        new("RoleDisplay", user.RoleDisplay),
        new("UnitName", user.UnitName),
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await ctx.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties
        {
            IsPersistent = false,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
        });

    return Results.Redirect(returnUrl);
}).DisableAntiforgery();

app.MapGet("/auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

app.MapGet("/api/dashboard/chart", async (string type, int year, int month, string? unit, OtmsRepository repo) =>
{
    var json = await repo.GetDashboardChartJsonAsync(type ?? "Column", year, month, unit);
    return Results.Content(json, "application/json");
}).RequireAuthorization();

app.MapGet("/api/dashboard/summary", async (int year, string month, string? bodyPart, string? unit, OtmsRepository repo) =>
{
    var json = await repo.GetTransplantSummaryJsonAsync(year, month ?? "", bodyPart ?? "All", unit);
    return Results.Content(json, "application/json");
}).RequireAuthorization();

app.MapGet("/api/pre-registration/photo/{faceId}", (string faceId) =>
{
    if (string.IsNullOrWhiteSpace(faceId) || faceId.Length > 50 ||
        faceId.Any(ch => !char.IsLetterOrDigit(ch) && ch != '-' && ch != '_'))
        return Results.NotFound();

    var root = Path.GetFullPath(patientPhotoDirectory);
    var photoPath = Path.GetFullPath(Path.Combine(root, faceId + ".jpg"));
    if (!photoPath.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
        || !File.Exists(photoPath))
        return Results.NotFound();

    return Results.File(photoPath, "image/jpeg", enableRangeProcessing: true);
}).RequireAuthorization();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
