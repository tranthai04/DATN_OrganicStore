using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
        // Vào lại giỏ hàng: bỏ lựa chọn thanh toán / mua ngay cũ, mặc định tích chọn tất cả sản phẩm
        _gioHang.XoaChonThanhToan();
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
        // Chỉ khi thêm thành công mới thoát chế độ mua ngay / bỏ tích chọn cũ;
        // thêm lỗi (hết hàng, ngừng bán...) không được làm mất lựa chọn "mua ngay" đang có.
        if (kq.thanh_cong) _gioHang.XoaChonThanhToan();
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = kq.thanh_cong, tb = kq.thong_bao, count = _gioHang.TongSoLuong() });
        TempData["ThongBao"] = kq.thong_bao;
        TempData["Loai"] = kq.thanh_cong ? "success" : "danger";
        return Redirect(Url.IsLocalUrl(troVe) ? troVe! : Url.Action(nameof(Index))!);
    }

    /// <summary>
    /// Mua ngay: chỉ mua đúng sản phẩm + số lượng đã chọn ở trang chi tiết,
    /// không thêm vào giỏ nên khi thanh toán không bị kéo theo sản phẩm khác đang có trong giỏ.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult MuaNgay(int id, int soLuong, string? troVe)
    {
        var kq = _gioHang.ChonMuaNgay(Db, id, Math.Max(1, soLuong));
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
    public IActionResult CapNhat(Dictionary<int, int>? soLuong, int? xoa, string? xoaHet, int[]? chon, string? thanhToan, bool xoaChon = false)
    {
        if (xoaChon)
        {
            if (chon is { Length: > 0 })
            {
                _gioHang.XoaKhoiGio(chon);
                _gioHang.XoaChonThanhToan();
                TempData["ThongBao"] = "Đã xóa các sản phẩm đã chọn.";
            }
            return RedirectToAction(nameof(Index));
        }
        // Nút "Xóa hết" hoặc nút xóa của một dòng trong giỏ
        if (!string.IsNullOrEmpty(xoaHet))
        {
            _gioHang.XoaHet();
            _gioHang.XoaChonThanhToan();
            TempData["ThongBao"] = "Đã xóa toàn bộ giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }
        if (xoa.HasValue)
        {
            _gioHang.Xoa(xoa.Value);
            TempData["ThongBao"] = "Đã xóa sản phẩm khỏi giỏ hàng.";
            return RedirectToAction(nameof(Index));
        }

        // Mỗi dòng gửi số lượng theo mã sản phẩm: soLuong[ma_san_pham]
        var dsNhap = (soLuong ?? new Dictionary<int, int>())
            .Where(kv => kv.Key > 0 && kv.Value > 0)
            .Select(kv => (MaSanPham: kv.Key, SoLuong: kv.Value))
            .ToList();

        // Bấm "Tiến hành thanh toán": chỉ kiểm tra/cập nhật số lượng các dòng được tích chọn rồi sang trang thanh toán.
        // Dòng không tích (ví dụ sản phẩm hết hạn bị khóa chọn) không được chặn việc thanh toán các dòng hợp lệ.
        if (!string.IsNullOrEmpty(thanhToan))
        {
            var trongGio = _gioHang.DanhSachItem().Select(x => x.ma_san_pham).ToHashSet();
            var daChon = (chon ?? Array.Empty<int>()).Where(trongGio.Contains).Distinct().ToList();
            if (daChon.Count == 0)
            {
                TempData["ThongBao"] = "Vui lòng tích chọn ít nhất một sản phẩm trong giỏ để thanh toán.";
                TempData["Loai"] = "warning";
                return RedirectToAction(nameof(Index));
            }
            // Không cho thanh toán sản phẩm đã hết hạn sử dụng trong giỏ
            var hetHan = _gioHang.ChiTiet(Db)
                .Where(x => daChon.Contains(x.Item.ma_san_pham) && x.SanPham.da_het_han)
                .Select(x => x.SanPham.ten_san_pham).ToList();
            if (hetHan.Count > 0)
            {
                TempData["ThongBao"] = $"Sản phẩm {string.Join(", ", hetHan)} đã hết hạn sử dụng. Vui lòng bỏ chọn hoặc xóa khỏi giỏ hàng trước khi thanh toán.";
                TempData["Loai"] = "warning";
                return RedirectToAction(nameof(Index));
            }
            var kqChon = _gioHang.CapNhatNhieu(dsNhap.Where(x => daChon.Contains(x.MaSanPham)));
            if (!kqChon.thanh_cong)
            {
                TempData["ThongBao"] = kqChon.thong_bao;
                TempData["Loai"] = "danger";
                return RedirectToAction(nameof(Index));
            }
            _gioHang.LuuChon(daChon);
            return RedirectToAction("Index", "ThanhToan");
        }

        // Nút "Cập nhật giỏ": kiểm tra toàn bộ rồi lưu một lần (lỗi ở một dòng thì giỏ giữ nguyên)
        var kq = _gioHang.CapNhatNhieu(dsNhap);
        var thongBao = kq.thanh_cong ? "Đã cập nhật giỏ hàng." : kq.thong_bao;
        if (Request.Headers.XRequestedWith == "XMLHttpRequest")
            return Json(new { ok = kq.thanh_cong, tb = thongBao, count = _gioHang.TongSoLuong() });

        TempData["ThongBao"] = thongBao;
        TempData["Loai"] = kq.thanh_cong ? "success" : "danger";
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
        _gioHang.XoaChonThanhToan();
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
