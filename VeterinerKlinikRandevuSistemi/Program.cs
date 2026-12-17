using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikRandevuSistemi.Data;
using VeterinerKlinikRandevuSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
builder.Services.AddHttpClient("PatiGemini", c => c.Timeout = TimeSpan.FromSeconds(8))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    })
    .RedactLoggedHeaders(new[] { "x-goog-api-key" });
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("pati", context => RateLimitPartition.GetFixedWindowLimiter(
        context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonim",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 8,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});
builder.Services.AddScoped<RandevuUygunlukServisi>();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithToolsFromAssembly();

builder.Services.AddScoped<AsiTakvimiServisi>();
builder.Services.AddScoped<RandevuKayitServisi>();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    string[] rolAdlari = ["Admin", "Veteriner", "Üye"];

    foreach (var rolAdi in rolAdlari)
    {
        if (await roleManager.RoleExistsAsync(rolAdi))
        {
            continue;
        }

        var sonuc = await roleManager.CreateAsync(new IdentityRole(rolAdi));

        if (!sonuc.Succeeded)
        {
            var hata = string.Join(", ", sonuc.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"{rolAdi} rolü oluşturulamadı. {hata}");
        }
    }
    if (app.Environment.IsDevelopment())
    {
        var eposta = builder.Configuration["AdminHesabi:Eposta"];
        var parola = builder.Configuration["AdminHesabi:Parola"];

        if (string.IsNullOrWhiteSpace(eposta) || string.IsNullOrWhiteSpace(parola))
        {
            throw new InvalidOperationException("Admin hesabı için User Secrets ayarları eksik.");
        }

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<IdentityUser>>();

        var admin = await userManager.FindByEmailAsync(eposta);

        if (admin is null)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            await using var transaction = await dbContext.Database.BeginTransactionAsync();

            admin = new IdentityUser
            {
                UserName = eposta,
                Email = eposta,
                EmailConfirmed = true
            };

            admin.PasswordHash = userManager.PasswordHasher.HashPassword(admin, parola);

            var hesapSonucu = await userManager.CreateAsync(admin);
            if (!hesapSonucu.Succeeded)
            {
                var hata = string.Join(", ", hesapSonucu.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin hesabı oluşturulamadı. {hata}");
            }

            var rolSonucu = await userManager.AddToRoleAsync(admin, "Admin");
            if (!rolSonucu.Succeeded)
            {
                var hata = string.Join(", ", rolSonucu.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin rolü atanamadı. {hata}");
            }

            await transaction.CommitAsync();
        }
        else if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            throw new InvalidOperationException(
                "Admin e-posta adresi mevcut bir hesap. Bu hesaba otomatik Admin rolü verilemedi.");
        }
    }
}

app.MapControllers();
app.MapMcp("/mcp")
    .RequireAuthorization(policy => policy.RequireRole("Üye", "Admin", "Veteriner"));
app.Run();