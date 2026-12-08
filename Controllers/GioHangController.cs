using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Giỏ hàng: xem, thêm, đổi số lượng, xóa; các thao tác đều kiểm tra tồn kho của cửa hàng đang chọn.</summary>
[Authorize]
public class GioHangController : BaseController
{
    private readonly GioHangService _gioHang;

    public GioHangController(AppDbContext db, GioHangService gioHang) : base(db)
    {
        _gioHang = gioHang;
    }

    public IActionResult Index()
    {
        var items = _gioHang.ChiTiet(Db);
        var tong = _gioHang.TinhTong(Db);
        ViewBag.Items = items;
        ViewBag.Tong = tong;
        ViewBag.TenCuaHang = Db.CuaHangs.Find(_gioHang.CuaHangDangChon())?.TenCuaHang;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(int id, int soLuong, string? troVe)
    {
        var kq = _gioHang.Them(Db, id, soLuong);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = kq.ThanhCong, tb = kq.ThongBao, count = _gioHang.TongSoLuong() });
        TempData["ThongBao"] = kq.ThongBao;
        TempData["Loai"] = kq.ThanhCong ? "success" : "danger";
        return Redirect(string.IsNullOrEmpty(troVe) ? Url.Action(nameof(Index))! : troVe);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CapNhat(int[]? id, int[]? soLuong, int? xoa, string? xoaHet)
    {
        // Nút "Xóa hết" hoặc nút xóa của một dòng trong giỏ
        if (!string.IsNullOrEmpty(xoaHet))
        {
            _gioHang.XoaHet();
            TempData["ThongBao"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
        if (xoa.HasValue)
        {
            _gioHang.Xoa(xoa.Value);
            TempData["ThongBao"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        // Nút "Cập nhật giỏ": mỗi dòng gửi id[i] đi kèm soLuong[i]
        var thongBao = "Đã cập nhật giỏ hàng.";
        var coLoi = false;
        for (int i = 0; i < (id?.Length ?? 0); i++)
        {
            var soLuongDong = soLuong != null && i < soLuong.Length ? soLuong[i] : 0;
            if (soLuongDong <= 0) continue; // ô để trống thì giữ nguyên số lượng cũ

            var kq = _gioHang.CapNhatSoLuong(Db, id![i], soLuongDong);
            if (!kq.ThanhCong)
            {
                thongBao = kq.ThongBao;
                coLoi = true;
            }
        }

        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = !coLoi, tb = thongBao, count = _gioHang.TongSoLuong() });
        TempData["ThongBao"] = thongBao;
        TempData["Loai"] = coLoi ? "danger" : "success";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Xoa(int id)
    {
        _gioHang.Xoa(id);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = true, tb = "Đã xóa khỏi giỏ hàng.", count = _gioHang.TongSoLuong() });
        TempData["ThongBao"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult XoaHet()
    {
        _gioHang.XoaHet();
        TempData["ThongBao"] = "Đã xóa toàn bộ giỏ hàng.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Mini giỏ hàng cho header (JSON).</summary>
    [HttpGet]
    public async Task<IActionResult> Mini()
    {
        var items = _gioHang.ChiTiet(Db);
        var tong = _gioHang.TinhTong(Db);
        await Task.CompletedTask;
        return Json(new
        {
            count = _gioHang.TongSoLuong(),
            subtotal = tong.TongTienHang,
            total = tong.TongCong,
            items = items.Select(x => new
            {
                name = x.SanPham.TenSanPham,
                img = x.SanPham.HinhChinh,
                qty = x.Item.SoLuong,
                price = x.SanPham.GiaBan
            })
        });
    }
}
