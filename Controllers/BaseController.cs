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

    /// <summary>
    /// Khu vực nội bộ (quản trị / nhân viên cửa hàng) — chỉ những controller này mới
    /// yêu cầu tài khoản thuộc nhóm nhân sự. Mặc định là khu công khai.
    /// </summary>
    protected virtual bool KhuVucNoiBo => false;

    public override async Task OnActionExecutionAsync(
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context,
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
    {
        // --- PHẦN QUYỀN TRUY CẬP ---
        // Chỉ áp dụng cho khu vực nội bộ (AdminController, NhanVienController).
        // Không được kiểm tra cho mọi controller: trang chủ, trang đăng nhập, giỏ hàng…
        // cũng kế thừa lớp này nên sẽ bị chặn và sinh vòng lặp chuyển hướng.
        if (KhuVucNoiBo)
        {
            var userRole = User.VaiTro();
            bool laNhanVien = VaiTroNguoiDung.LaNhanVien(userRole);
            bool laAdmin = userRole == VaiTroNguoiDung.Admin;
            if (!laNhanVien && !laAdmin)
            {
                // Không thuộc nhóm nhân sự → 403 Forbidden
                context.Result = new ForbidResult();
                return; // dừng ngay, không nạp dữ liệu header/footer nữa
            }

            // Admin làm việc ở khu quản trị, không vào khu làm việc của nhân viên cửa hàng (tránh 404 do không có hồ sơ nhân viên)
            if (laAdmin && context.ActionDescriptor.RouteValues.TryGetValue("controller", out var tenController)
                && string.Equals(tenController, "NhanVien", StringComparison.OrdinalIgnoreCase))
            {
                context.Result = new RedirectToActionResult("TrangChu", "Admin", null);
                return;
            }
        }

        ViewBag.CuaHangHeader = await Db.CuaHangs
            .Where(c => c.TrangThai == TrangThaiCuaHang.HoatDong)
            .OrderBy(c => c.MaCuaHang).ToListAsync();
        ViewBag.DanhMucHeader = await Db.DanhMucSanPhams.OrderBy(d => d.MaDanhMuc).ToListAsync();
        ViewBag.CuaHangDangChon = GioHang.CuaHangDangChon();
        ViewBag.SoMatHang = GioHang.TongSoLuong();
        ViewBag.SoYeuThich = await DemYeuThich();

        await base.OnActionExecutionAsync(context, next);
    }

    /// <summary>Giỏ hàng của người dùng hiện tại (lưu trong bảng san_pham_nguoi_dung).</summary>
    protected GioHangService GioHang => new GioHangService(HttpContext.Session, Db, User.MaNguoiDung());

    /// <summary>Danh sách mã sản phẩm đang được người dùng hiện tại yêu thích.</summary>
    protected List<int> YeuThich()
    {
        if (User.MaNguoiDung() is not int ma) return new List<int>();
        return Db.SanPhamNguoiDungs
            .Where(x => x.MaNguoiDung == ma && x.LoaiTuongTac == TuongTac.YeuThich)
            .OrderByDescending(x => x.NgayTao)
            .Select(x => x.MaSanPham)
            .ToList();
    }

    /// <summary>Số sản phẩm yêu thích còn đang bán (hiển thị trên badge header).</summary>
    private async Task<int> DemYeuThich()
    {
        if (User.MaNguoiDung() is not int ma) return 0;
        return await Db.SanPhamNguoiDungs
            .Where(x => x.MaNguoiDung == ma
                     && x.LoaiTuongTac == TuongTac.YeuThich
                     && x.SanPham.TrangThai == TrangThaiSanPham.DangBan)
            .CountAsync();
    }
}
