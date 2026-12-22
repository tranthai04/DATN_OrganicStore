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
        ViewBag.TenCuaHang = Db.cua_hangs.Find(_gioHang.CuaHangDangChon())?.ten_cua_hang;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Them(int id, int soLuong, string? troVe)
    {
        var kq = _gioHang.Them(Db, id, soLuong);
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = kq.thanh_cong, tb = kq.thong_bao, count = _gioHang.TongSoLuong() });
        TempData["ThongBao"] = kq.thong_bao;
        TempData["Loai"] = kq.thanh_cong ? "success" : "danger";
        return Redirect(Url.IsLocalUrl(troVe) ? troVe! : Url.Action(nameof(Index))!);
    }

    /// <summary>Mua ngay: thêm sản phẩm với số lượng chọn sẵn rồi chuyển thẳng tới trang thanh toán.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MuaNgay(int id, int soLuong, string? troVe)
    {
        var kq = _gioHang.Them(Db, id, Math.Max(1, soLuong));
        if (!kq.thanh_cong)
        {
            TempData["ThongBao"] = kq.thong_bao;
            TempData["Loai"] = "danger";
            return Redirect(Url.IsLocalUrl(troVe) ? troVe! : Url.Action("DanhSach", "SanPham")!);
        }
        return RedirectToAction("Index", "ThanhToan");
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
            if (!kq.thanh_cong)
            {
                thongBao = kq.thong_bao;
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
            subtotal = tong.tong_tien_hang,
            total = tong.tong_cong,
            items = items.Select(x => new
            {
                name = x.SanPham.ten_san_pham,
                img = x.SanPham.hinh_chinh,
                qty = x.Item.so_luong,
                price = x.SanPham.gia_ban
            })
        });
    }
}
