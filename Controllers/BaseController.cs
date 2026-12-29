using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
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
    protected virtual bool khu_vuc_noi_bo => false;

    public override async Task OnActionExecutionAsync(
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context,
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutionDelegate next)
    {
        // --- PHẦN QUYỀN TRUY CẬP ---
        // Chỉ áp dụng cho khu vực nội bộ (AdminController, NhanVienController).
        // Không được kiểm tra cho mọi controller: trang chủ, trang đăng nhập, giỏ hàng…
        // cũng kế thừa lớp này nên sẽ bị chặn và sinh vòng lặp chuyển hướng.
        if (khu_vuc_noi_bo)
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

        // --- KIỂM TRA LẠI TÀI KHOẢN TRONG CSDL MỖI REQUEST ---
        // Cookie chỉ là ảnh chụp lúc đăng nhập: tài khoản bị khóa, nhân viên nghỉ việc
        // hoặc nhà cung cấp tạm ngừng hợp tác vẫn còn phiên cũ nếu không kiểm tra lại.
        if (User.DaDangNhap())
        {
            var maNguoiDung = User.MaNguoiDung();
            var nd = maNguoiDung is int idNd
                ? await Db.nguoi_dungs.AsNoTracking()
                    .Where(x => x.ma_nguoi_dung == idNd)
                    .Select(x => new { x.trang_thai, x.vai_tro, x.email })
                    .FirstOrDefaultAsync()
                : null;

            string? thongBaoChan = null;
            if (nd == null)
            {
                thongBaoChan = "Phiên đăng nhập không còn hợp lệ. Vui lòng đăng nhập lại.";
            }
            else if (XoaHoSoService.LaDaXoa(nd.email))
            {
                thongBaoChan = "Hồ sơ của bạn đã bị xóa. Vui lòng liên hệ quản trị viên nếu cần hỗ trợ.";
            }
            else if (nd.trang_thai == TrangThaiTaiKhoan.ChoDuyet)
            {
                thongBaoChan = "Tài khoản của bạn đang chờ quản trị viên duyệt.";
            }
            else if (nd.trang_thai != TrangThaiTaiKhoan.HoatDong)
            {
                thongBaoChan = "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.";
            }
            else if (!string.Equals(nd.vai_tro, User.VaiTro(), StringComparison.Ordinal))
            {
                thongBaoChan = "Vai trò tài khoản đã thay đổi. Vui lòng đăng nhập lại.";
            }
            else if (VaiTroNguoiDung.LaNhanVien(nd.vai_tro))
            {
                var nv = maNguoiDung is int maNv
                    ? await Db.nhan_viens.AsNoTracking()
                        .Where(n => n.ma_nhan_vien == maNv)
                        .Select(n => new { n.trang_thai, n.ma_cua_hang })
                        .FirstOrDefaultAsync()
                    : null;
                if (nv == null || nv.trang_thai != TrangThaiNhanVien.DangLam)
                    thongBaoChan = "Tài khoản nhân viên đã nghỉ việc hoặc không còn hoạt động. Vui lòng liên hệ cửa hàng.";
                else if (User.MaCuaHang() != nv.ma_cua_hang)
                    thongBaoChan = "Cửa hàng làm việc của nhân viên đã thay đổi. Vui lòng đăng nhập lại.";
            }
            else if (nd.vai_tro == VaiTroNguoiDung.NhaCungCap)
            {
                var ncc = maNguoiDung is int maNcc
                    ? await Db.nha_cung_caps.AsNoTracking()
                        .Where(n => n.ma_nha_cung_cap == maNcc)
                        .Select(n => new { n.trang_thai })
                        .FirstOrDefaultAsync()
                    : null;
                if (ncc == null || ncc.trang_thai != TrangThaiNhaCungCap.DangHopTac)
                    thongBaoChan = "Nhà cung cấp đang tạm ngừng hợp tác hoặc không còn hoạt động. Vui lòng liên hệ quản trị viên.";
            }

            if (thongBaoChan != null)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["ThongBao"] = thongBaoChan;
                TempData["Loai"] = "danger";
                context.Result = new RedirectToActionResult("DangNhap", "TaiKhoan", null);
                return;
            }
        }

        ViewBag.CuaHangHeader = await Db.cua_hangs
            .Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong)
            .OrderBy(c => c.ma_cua_hang).ToListAsync();
        ViewBag.DanhMucHeader = await Db.danh_muc_san_phams.OrderBy(d => d.ma_danh_muc).ToListAsync();
        ViewBag.CuaHangDangChon = gio_hang.CuaHangDangChon();
        ViewBag.SoMatHang = gio_hang.TongSoLuong();
        ViewBag.SoYeuThich = await DemYeuThich();
        // Ảnh đại diện của người dùng hiện tại (hiển thị ở header)
        ViewBag.AnhDaiDien = User.MaNguoiDung() is int maNd
            ? await Db.nguoi_dungs.Where(x => x.ma_nguoi_dung == maNd).Select(x => x.anh_dai_dien).FirstOrDefaultAsync()
            : null;

        await base.OnActionExecutionAsync(context, next);
    }

    /// <summary>Giỏ hàng của người dùng hiện tại (lưu trong bảng san_pham_nguoi_dung).</summary>
    protected GioHangService gio_hang => new GioHangService(HttpContext.Session, Db, User.MaNguoiDung());

    /// <summary>Danh sách mã sản phẩm đang được người dùng hiện tại yêu thích.</summary>
    protected List<int> YeuThich()
    {
        if (User.MaNguoiDung() is not int ma) return new List<int>();
        return Db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma && x.loai_tuong_tac == TuongTac.YeuThich)
            .OrderByDescending(x => x.ngay_tao)
            .Select(x => x.ma_san_pham)
            .ToList();
    }

    /// <summary>Số sản phẩm yêu thích còn đang bán và chưa hết hạn (hiển thị trên badge header).</summary>
    private async Task<int> DemYeuThich()
    {
        var homNay = DateTime.Today;
        if (User.MaNguoiDung() is not int ma) return 0;
        return await Db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == ma
                     && x.loai_tuong_tac == TuongTac.YeuThich
                     && x.san_pham.trang_thai == TrangThaiSanPham.DangBan
                     && (x.san_pham.han_su_dung == null || x.san_pham.han_su_dung >= homNay))
            .CountAsync();
    }
}
