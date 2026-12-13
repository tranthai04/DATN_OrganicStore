using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Thanh toán: nhập thông tin giao hàng, chọn phương thức, tạo đơn hàng (bắt buộc đăng nhập).</summary>
[Authorize]
public class ThanhToanController : BaseController
{
    private readonly GioHangService _gioHang;

    public ThanhToanController(AppDbContext db, GioHangService gioHang) : base(db)
    {
        _gioHang = gioHang;
    }

    public async Task<IActionResult> Index()
    {
        var items = _gioHang.ChiTiet(Db);
        if (items.Count == 0) return RedirectToAction("Index", "GioHang");
        ViewBag.Items = items;
        ViewBag.Tong = _gioHang.TinhTong(Db);
        ViewBag.CuaHang = await Db.CuaHangs.FirstOrDefaultAsync(c => c.MaCuaHang == _gioHang.CuaHangDangChon());

        // Điền sẵn thông tin nếu đã đăng nhập
        if (User.DaDangNhap())
        {
            var nd = await Db.NguoiDungs.FindAsync(User.MaNguoiDung());
            if (nd != null)
            {
                ViewBag.SanSang = new FormGiaoHang
                {
                    TenNguoiNhan = nd.HoTen,
                    SoDienThoai = nd.SoDienThoai ?? "",
                    DiaChi = nd.DiaChi ?? "",
                    LuuDiaChi = true
                };
            }
        }
        return View();
    }

    /// <summary>Kiểm tra mã giảm giá và trả về số tiền giảm, tổng mới (gọi ngầm từ trang thanh toán).</summary>
    [HttpGet]
    public IActionResult ApDungMa(string? ma)
    {
        var tong = _gioHang.TinhTong(Db);
        if (tong.TongTienHang <= 0)
            return Json(new { ok = false, tb = "Giỏ hàng đang trống.", giam = 0, tongCong = 0 });

        var (ok, thongBao, giam) = MaGiamGiaService.ApDung(ma, tong);
        return Json(new
        {
            ok,
            tb = thongBao,
            giam,
            tongCong = Math.Max(0, tong.TongCong - (ok ? giam : 0))
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DatHang(FormGiaoHang form)
    {
        if (!ModelState.IsValid)
            return await TraVeTrangThanhToan(form);

        var tong = _gioHang.TinhTong(Db);
        decimal soTienGiam = 0;
        var maGiam = (form.MaGiamGia ?? string.Empty).Trim().ToUpperInvariant();
        if (maGiam.Length > 0)
        {
            var (hopLe, thongBaoMa, giam) = MaGiamGiaService.ApDung(maGiam, tong);
            if (!hopLe)
            {
                ModelState.AddModelError(nameof(form.MaGiamGia), thongBaoMa);
                TempData["ThongBao"] = thongBaoMa;
                TempData["Loai"] = "danger";
                return await TraVeTrangThanhToan(form);
            }
            soTienGiam = giam;
        }

        var (don, loi) = await DonHangService.DatHangOnline(
            Db, _gioHang, form.TenNguoiNhan.Trim(), form.SoDienThoai.Trim(),
            form.DiaChi.Trim(), form.PhuongThuc, form.GhiChu?.Trim(), User.MaNguoiDung()!.Value,
            soTienGiam, maGiam);

        if (don == null)
        {
            TempData["ThongBao"] = loi;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(Index));
        }

        // Lưu địa chỉ / số điện thoại làm mặc định cho lần mua sau
        if (form.LuuDiaChi)
        {
            var nd = await Db.NguoiDungs.FindAsync(User.MaNguoiDung());
            if (nd != null)
            {
                nd.SoDienThoai = form.SoDienThoai.Trim();
                nd.DiaChi = form.DiaChi.Trim();
                await Db.SaveChangesAsync();
            }
        }

        return RedirectToAction(nameof(ThanhCong), new { id = don.MaDonHang });
    }

    private async Task<IActionResult> TraVeTrangThanhToan(FormGiaoHang form)
    {
        ViewBag.Items = _gioHang.ChiTiet(Db);
        ViewBag.Tong = _gioHang.TinhTong(Db);
        ViewBag.CuaHang = await Db.CuaHangs.FirstOrDefaultAsync(c => c.MaCuaHang == _gioHang.CuaHangDangChon());
        ViewBag.SanSang = form;   // giữ lại thông tin khách vừa nhập
        return View(nameof(Index), form);
    }

    public async Task<IActionResult> ThanhCong(int id)
    {
        var don = await Db.DonHangs
            .Include(d => d.ChiTiets).ThenInclude(c => c.SanPham).ThenInclude(p => p.HinhAnhs)
            .Include(d => d.DiaChi)
            .Include(d => d.ThanhToan)
            .Include(d => d.CuaHang)
            .Include(d => d.NguoiDung)
            .FirstOrDefaultAsync(d => d.MaDonHang == id && d.MaNguoiDung == User.MaNguoiDung());
        if (don == null) return NotFound();
        return View(don);
    }
}
