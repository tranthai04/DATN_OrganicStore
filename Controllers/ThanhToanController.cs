using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Thanh toán: nhập thông tin giao hàng, chọn phương thức, tạo đơn hàng (bắt buộc đăng nhập).</summary>
[Authorize]
public class ThanhToanController : BaseController
{
    private readonly GioHangService _gioHang;
    private readonly IConfiguration _cauHinh;

    public ThanhToanController(AppDbContext db, GioHangService gioHang, IConfiguration cauHinh) : base(db)
    {
        _gioHang = gioHang;
        _cauHinh = cauHinh;
    }

    public async Task<IActionResult> Index()
    {
        // Chỉ lấy các dòng cần thanh toán: mua ngay hoặc các sản phẩm được tích chọn trong giỏ
        var items = _gioHang.ChiTietThanhToan(Db);
        if (items.Count == 0)
        {
            // Mua ngay sản phẩm vừa ngừng bán / hết hạn → bỏ chế độ mua ngay và báo rõ
            if (_gioHang.DangMuaNgay())
            {
                _gioHang.XoaMuaNgay();
                TempData["ThongBao"] = "Sản phẩm bạn chọn mua ngay không còn bán hoặc đã hết hạn sử dụng.";
                TempData["Loai"] = "warning";
            }
            return RedirectToAction("Index", "GioHang");
        }
        ViewBag.Items = items;
        ViewBag.Tong = _gioHang.TinhTongThanhToan(Db);
        ViewBag.LaMuaNgay = _gioHang.DangMuaNgay();
        ViewBag.CuaHang = await Db.cua_hangs.FirstOrDefaultAsync(c => c.ma_cua_hang == _gioHang.CuaHangDangChon());

        // Điền sẵn thông tin nếu đã đăng nhập
        if (User.DaDangNhap())
        {
            var nd = await Db.nguoi_dungs.FindAsync(User.MaNguoiDung());
            if (nd != null)
            {
                ViewBag.SanSang = new FormGiaoHang
                {
                    ten_nguoi_nhan = nd.ho_ten,
                    so_dien_thoai = nd.so_dien_thoai ?? "",
                    dia_chi = nd.dia_chi ?? "",
                    luu_dia_chi = true
                };
            }
        }
        return View();
    }

    /// <summary>Kiểm tra mã giảm giá và trả về số tiền giảm, tổng mới (gọi ngầm từ trang thanh toán).</summary>
    [HttpGet]
    public IActionResult ApDungMa(string? ma)
    {
        var tong = _gioHang.TinhTongThanhToan(Db);
        if (tong.tong_tien_hang <= 0)
            return Json(new { ok = false, tb = "Giỏ hàng đang trống.", giam = 0, tongCong = 0 });

        var (ok, thongBao, giam) = MaGiamGiaService.ApDung(ma, tong);
        return Json(new
        {
            ok,
            tb = thongBao,
            giam,
            tongCong = Math.Max(0, tong.tong_cong - (ok ? giam : 0))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DatHang(FormGiaoHang form)
    {
        if (!ModelState.IsValid)
            return await TraVeTrangThanhToan(form);

        var tong = _gioHang.TinhTongThanhToan(Db);
        decimal soTienGiam = 0;
        var maGiam = (form.ma_giam_gia ?? string.Empty).Trim().ToUpperInvariant();
        if (maGiam.Length > 0)
        {
            var (hopLe, thongBaoMa, giam) = MaGiamGiaService.ApDung(maGiam, tong);
            if (!hopLe)
            {
                ModelState.AddModelError(nameof(form.ma_giam_gia), thongBaoMa);
                TempData["ThongBao"] = thongBaoMa;
                TempData["Loai"] = "danger";
                return await TraVeTrangThanhToan(form);
            }
            soTienGiam = giam;
        }

        // Ghi đơn + lưu địa chỉ mặc định (nếu chọn) trong cùng một giao dịch
        var (don, loi) = await DonHangService.DatHangOnline(
            Db, _gioHang, form.ten_nguoi_nhan.Trim(), form.so_dien_thoai.Trim(),
            form.dia_chi.Trim(), form.phuong_thuc, form.ghi_chu?.Trim(), User.MaNguoiDung()!.Value,
            soTienGiam, maGiam, form.luu_dia_chi);

        if (don == null)
        {
            TempData["ThongBao"] = loi;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(Index));
        }

        return RedirectToAction(nameof(ThanhCong), new { id = don.ma_don_hang });
    }

    private async Task<IActionResult> TraVeTrangThanhToan(FormGiaoHang form)
    {
        ViewBag.Items = _gioHang.ChiTietThanhToan(Db);
        ViewBag.Tong = _gioHang.TinhTongThanhToan(Db);
        ViewBag.LaMuaNgay = _gioHang.DangMuaNgay();
        ViewBag.CuaHang = await Db.cua_hangs.FirstOrDefaultAsync(c => c.ma_cua_hang == _gioHang.CuaHangDangChon());
        ViewBag.SanSang = form;   // giữ lại thông tin khách vừa nhập
        return View(nameof(Index), form);
    }

    public async Task<IActionResult> ThanhCong(int id)
    {
        var don = await Db.don_hangs
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(p => p.hinh_anhs)
            .Include(d => d.dia_chi)
            .Include(d => d.thanh_toan)
            .Include(d => d.cua_hang)
            .Include(d => d.nguoi_dung)
            .FirstOrDefaultAsync(d => d.ma_don_hang == id && d.ma_nguoi_dung == User.MaNguoiDung());
        if (don == null) return NotFound();

        GanThongTinQr(don);
        return View(don);
    }

    /// <summary>Trang cảm ơn tự hỏi lại trạng thái đơn/thanh toán để cập nhật khi cửa hàng xác nhận.</summary>
    [HttpGet]
    public async Task<IActionResult> TrangThai(int id)
    {
        var don = await Db.don_hangs
            .Include(d => d.thanh_toan)
            .FirstOrDefaultAsync(d => d.ma_don_hang == id && d.ma_nguoi_dung == User.MaNguoiDung());
        if (don == null) return NotFound();

        var tt = don.thanh_toan;
        return Json(new
        {
            thanhToan = tt?.trang_thai,
            donHang = don.trang_thai,
            daThanhToan = tt?.trang_thai == TrangThaiThanhToan.ThanhCong
        });
    }

    /// <summary>Chuẩn bị mã QR + thông tin chuyển khoản ngân hàng để hiển thị trên trang cảm ơn.</summary>
    private void GanThongTinQr(DonHang don)
    {
        ViewBag.Qr = null;

        var tt = don.thanh_toan;
        if (tt == null || tt.phuong_thuc != PhuongThucThanhToan.ChuyenKhoan) return;

        var noiDung = HienThi.MaDonHang(don.ma_don_hang);
        var bin = _cauHinh["ThanhToan:NganHang:MaBIN"] ?? "970436";
        var stk = _cauHinh["ThanhToan:NganHang:SoTaiKhoan"] ?? "";
        var chu = _cauHinh["ThanhToan:NganHang:ChuTaiKhoan"] ?? "CUA HANG ORGANIC";
        ViewBag.Qr = new ThongTinThanhToanQr
        {
            qr_url = ThanhToanQr.NganHang(bin, stk, chu, don.tong_tien, noiDung),
            don_vi = _cauHinh["ThanhToan:NganHang:Ten"] ?? "Ngân hàng",
            nhan_tai_khoan = "Số tài khoản",
            so_tai_khoan = stk,
            chu_tai_khoan = chu,
            noi_dung = noiDung
        };
    }
}
