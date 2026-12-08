using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>
/// Controller gốc: nạp sẵn dữ liệu hiển thị ở mọi trang (header/footer),
/// và cache thông tin cửa hàng + danh mục trong vòng đời request.
/// </summary>
public abstract class BaseController : Controller
{
    protected readonly AppDbContext Db;

    protected BaseController(AppDbContext db) => Db = db;

    public override async Task OnActionExecutionAsync(
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context,
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
    {
        ViewBag.CuaHangHeader = await Db.CuaHangs
            .Where(c => c.TrangThai == TrangThaiCuaHang.HoatDong)
            .OrderBy(c => c.MaCuaHang).ToListAsync();
        ViewBag.DanhMucHeader = await Db.DanhMucSanPhams.OrderBy(d => d.MaDanhMuc).ToListAsync();
        ViewBag.CuaHangDangChon = GioHang.CuaHangDangChon();
        ViewBag.SoMatHang = GioHang.TongSoLuong();
        ViewBag.SoYeuThich = await DongBoYeuThich();

        await base.OnActionExecutionAsync(context, next);
    }

    /// <summary>Giỏ hàng của phiên hiện tại (session).</summary>
    protected GioHangService GioHang => new GioHangService(HttpContext.Session);

    /// <summary>
    /// Khóa session lưu danh sách yêu thích: mỗi tài khoản một khóa riêng,
    /// khách chưa đăng nhập dùng khóa chung — tránh lẫn lượt thích giữa các tài khoản.
    /// </summary>
    protected string KhoaYeuThich => User.MaNguoiDung() is int ma ? $"YeuThich_{ma}" : "YeuThich";

    /// <summary>Danh sách mã sản phẩm đã lưu yêu thích của phiên hiện tại.</summary>
    protected List<int> YeuThich()
    {
        var json = HttpContext.Session.GetString(KhoaYeuThich);
        return string.IsNullOrEmpty(json)
            ? new List<int>()
            : JsonSerializer.Deserialize<List<int>>(json) ?? new List<int>();
    }

    /// <summary>Ghi lại danh sách yêu thích vào session.</summary>
    protected void LuuYeuThich(List<int> ds)
        => HttpContext.Session.SetString(KhoaYeuThich, JsonSerializer.Serialize(ds));

    /// <summary>Bỏ các sản phẩm đã ngừng bán/không còn tồn tại khỏi danh sách yêu thích và trả về số lượng hợp lệ.</summary>
    private async Task<int> DongBoYeuThich()
    {
        var ds = YeuThich();
        if (ds.Count == 0) return 0;
        var hopLe = await Db.SanPhams
            .Where(p => ds.Contains(p.MaSanPham) && p.TrangThai == TrangThaiSanPham.DangBan)
            .Select(p => p.MaSanPham)
            .ToListAsync();
        if (hopLe.Count != ds.Count) LuuYeuThich(hopLe);
        return hopLe.Count;
    }
}
