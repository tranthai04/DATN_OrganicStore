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
                    DiaChi = nd.DiaChi ?? ""
                };
            }
        }
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DatHang(FormGiaoHang form)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Items = _gioHang.ChiTiet(Db);
            ViewBag.Tong = _gioHang.TinhTong(Db);
            ViewBag.CuaHang = await Db.CuaHangs.FirstOrDefaultAsync(c => c.MaCuaHang == _gioHang.CuaHangDangChon());
            ViewBag.SanSang = form;   // giữ lại thông tin khách vừa nhập
            return View(nameof(Index), form);
        }

        var (don, loi) = await DonHangService.DatHangOnline(
            Db, _gioHang, form.TenNguoiNhan.Trim(), form.SoDienThoai.Trim(),
            form.DiaChi.Trim(), form.PhuongThuc, form.GhiChu?.Trim(), User.MaNguoiDung()!.Value);

        if (don == null)
        {
            TempData["ThongBao"] = loi;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(ThanhCong), new { id = don.MaDonHang });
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
