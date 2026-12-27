using eLearning.Models;
using eLearning.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using eLearning.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddJsonFile(
        Path.Combine(builder.Environment.ContentRootPath, "..", "appsettings.Local.json"), optional: true)
        .AddEnvironmentVariables()
        .AddCommandLine(args);
}

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddScoped<Curriculum>();
builder.Services.AddScoped<StudentHome>();
builder.Services.AddScoped<CourseMedia>();
builder.Services.AddScoped<CourseCopies>();
builder.Services.AddScoped<Assessment>();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var authentication = builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme);
authentication.AddIdentityCookies();
var google = builder.Configuration.GetSection("Authentication:Google");
if (!string.IsNullOrWhiteSpace(google["ClientId"]) && !string.IsNullOrWhiteSpace(google["ClientSecret"]))
{
    authentication.AddGoogle(options =>
    {
        options.SignInScheme = IdentityConstants.ExternalScheme;
        options.ClientId = google["ClientId"]!;
        options.ClientSecret = google["ClientSecret"]!;
        options.AccessDeniedPath = "/Account/SignIn";
    });
}
builder.Services.AddIdentityCore<User>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 8;
})
    .AddRoles<IdentityRole<int>>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/SignIn";
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var app = builder.Build();
PdfSharp.Fonts.GlobalFontSettings.FontResolver = new CertificateFont(app.Environment.WebRootPath);

if (args is ["--migrate"])
{
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database;
    await database.MigrateAsync();
    Console.WriteLine("Database migrations applied.");
    return;
}

if (args is ["--grant-admin", ..])
{
    if (args is not ["--grant-admin", var accountId] || !int.TryParse(accountId, out _))
        throw new ArgumentException("Specify the numeric account ID.");
    using var scope = app.Services.CreateScope();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
    var member = await users.FindByIdAsync(accountId) ?? throw new InvalidOperationException("Unknown account ID.");
    if (!await users.IsInRoleAsync(member, "Admin"))
    {
        var result = await users.AddToRoleAsync(member, "Admin");
        if (!result.Succeeded) throw new InvalidOperationException("Admin assignment failed.");
        if (!(await users.UpdateSecurityStampAsync(member)).Succeeded)
            throw new InvalidOperationException("Could not refresh account sessions.");
    }
    Console.WriteLine($"Granted admin access to account {accountId}.");
    return;
}

if (args is ["--seed-courses"])
{
    using var scope = app.Services.CreateScope();
    await SampleCourses.CreateAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
