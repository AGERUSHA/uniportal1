using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using UniPortal.Domain;
using UniPortal.Infrastructure;
using UniPortal.Persistence;

var builder = WebApplication.CreateBuilder(args);

// --- Дерекқор (SQLite + EF Core) ---
builder.Services.AddDbContext<UniPortalDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// --- Identity: пайдаланушылар, рөлдер, құпиясөз ережелері, бұғаттау ---
builder.Services
    .AddIdentity<AppUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddEntityFrameworkStores<UniPortalDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/auth/signin";
    o.AccessDeniedPath = "/auth/denied";
    o.Cookie.Name = "UniPortal.Auth";
    o.SlidingExpiration = true;
});

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<IAvatarStore, DiskAvatarStore>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // wwwroot: тек css/js

// --- Аватарлар: wwwroot-тан тыс бума, тек сурет түрлері беріледі ---
var avatarFolder = DiskAvatarStore.FolderFor(app.Environment);
Directory.CreateDirectory(avatarFolder);
var imageTypes = new FileExtensionContentTypeProvider();
imageTypes.Mappings.Clear();
imageTypes.Mappings[".jpg"] = "image/jpeg";
imageTypes.Mappings[".jpeg"] = "image/jpeg";
imageTypes.Mappings[".png"] = "image/png";
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(avatarFolder),
    RequestPath = DiskAvatarStore.PublicPrefix,
    ContentTypeProvider = imageTypes,      // .html, .js, .exe → белгісіз түр → 404
    ServeUnknownFileTypes = false,
    OnPrepareResponse = ctx => ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

await DbInitializer.RunAsync(app.Services);
app.Run();
