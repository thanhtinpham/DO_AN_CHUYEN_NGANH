using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<WEBSITE_QLVLXD.Models.AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
);

// Không cần đăng ký Services nữa - Controllers sẽ inject AppDbContext trực tiếp

// Add Session support với thời gian hết hạn 30 phút
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30); // Hết hạn sau 30 phút không hoạt động
    options.Cookie.HttpOnly = true; // Chỉ truy cập qua HTTP, không qua JavaScript
    options.Cookie.IsEssential = true; // Cookie cần thiết cho ứng dụng
    options.Cookie.Name = "VLXD.Session"; // Tên cookie session
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // HTTPS khi có thể
    options.Cookie.SameSite = SameSiteMode.Lax; // Bảo mật CSRF
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

// Make Program class accessible for testing
public partial class Program { }
