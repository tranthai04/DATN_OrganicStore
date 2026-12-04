using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Giỏ hàng: xem, thêm, đổi số lượng, xóa; các thao tác đều kiểm tra tồn kho của cửa hàng đang chọn.</summary>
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
        ViewBag.CuaHangDangChon = _gioHang.CuaHangDangChon();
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
    public IActionResult CapNhat(int id, int soLuong)
    {
        var kq = _gioHang.CapNhatSoLuong(Db, id, soLuong);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = kq.ThanhCong, tb = kq.ThongBao, count = _gioHang.TongSoLuong() });
        TempData["ThongBao"] = kq.ThongBao;
        TempData["Loai"] = kq.ThanhCong ? "success" : "danger";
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
