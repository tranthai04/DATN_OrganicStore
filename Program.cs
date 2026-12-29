using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------- Ngôn ngữ / định dạng tiếng Việt ----------
var viVn = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture = viVn;
CultureInfo.DefaultThreadCurrentUICulture = viVn;

// ---------- CSDL MySQL (EF Core + Pomelo) ----------
var chuoiKetNoi = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection trong appsettings.json");
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseMySql(chuoiKetNoi, new MySqlServerVersion(new Version(8, 0, 0))));

// ---------- Dịch vụ ứng dụng ----------
builder.Services.AddSingleton<MatKhauService>();
builder.Services.AddScoped<XoaHoSoService>();
builder.Services.AddSingleton<MaXacMinhEmailService>();
builder.Services.AddScoped<GuiMailService>();
builder.Services.AddScoped<TroLyService>();
builder.Services.AddScoped<TroLyAiService>();
builder.Services.AddHttpClient("TroLy", c => c.Timeout = TimeSpan.FromSeconds(120));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<GioHangService>(sp =>
{
    var ctx = sp.GetRequiredService<IHttpContextAccessor>().HttpContext!;
    return new GioHangService(ctx.Session, sp.GetRequiredService<AppDbContext>(), ctx.User.MaNguoiDung());
});

// ---------- Đăng nhập bằng cookie ----------
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/TaiKhoan/DangNhap";
        o.AccessDeniedPath = "/TaiKhoan/TruyCapTuChoi";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.Name = "Organic.Auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
    });

// ---------- Session (giỏ hàng, cửa hàng đang chọn, danh sách yêu thích) ----------
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(6);
    o.Cookie.HttpOnly = true;
    o.Cookie.Name = "Organic.Session";
});

// Số thập phân gửi từ trình duyệt luôn dùng dấu chấm (vd 12000.5) nên đọc theo chuẩn quốc tế,
// không theo văn hóa vi-VN (nơi dấu chấm là dấu phân tách hàng nghìn)
builder.Services.AddControllersWithViews(o => o.ModelBinderProviders.Insert(0, new SoThapPhanBinderProvider()));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Loi");
    app.UseStatusCodePagesWithReExecute("/Home/Loi", "?statusCode={0}");
}
else
{
    app.UseDeveloperExceptionPage();
    app.UseStatusCodePagesWithReExecute("/Home/Loi", "?statusCode={0}");
}

// Ảnh trong wwwroot/images: trình duyệt phải kiểm tra lại mỗi lần tải,
// nhờ vậy thay ảnh giữ nguyên tên tệp là thấy ngay (không bị giữ bản cũ trong cache).
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.Context.Request.Path.StartsWithSegments("/images"))
        {
            ctx.Context.Response.Headers.CacheControl = "no-cache";
        }
    }
});

app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
