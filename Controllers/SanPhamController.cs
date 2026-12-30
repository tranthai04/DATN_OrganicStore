using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Danh sách sản phẩm (có lọc/tìm/sắp xếp/phân trang), chi tiết sản phẩm, đánh giá và danh sách yêu thích.</summary>
public class SanPhamController : BaseController
{
    private readonly GioHangService _gioHang;

    public SanPhamController(AppDbContext db, GioHangService gioHang) : base(db)
    {
        _gioHang = gioHang;
    }

    // ---------- Cửa hàng (danh sách sản phẩm) ----------
    public async Task<IActionResult> DanhSach(int? dm, string? q, string? gia, string? sort, int trang = 1, bool huuCo = false, bool conHang = false)
    {
        const int SO_DONG = 8;
        var maCh = _gioHang.CuaHangDangChon();

        var cards = await SanPhamQueries.TruVan(() => Db.san_phams, maCh, dm, base.YeuThich());

        // Lọc theo từ khóa + khoảng giá
        if (!string.IsNullOrWhiteSpace(q))
        {
            var tu = q.Trim().ToLower();
            cards = cards.Where(c => c.ten_san_pham.ToLower().Contains(tu) || c.ten_danh_muc.ToLower().Contains(tu)).ToList();
        }
        if (!string.IsNullOrEmpty(gia))
        {
            var parts = gia.Split('-');
            if (parts.Length == 2 && decimal.TryParse(parts[0], out var tuGia) && decimal.TryParse(parts[1], out var denGia))
                cards = cards.Where(c => c.gia_ban >= tuGia && c.gia_ban <= denGia).ToList();
        }

        if (huuCo) cards = cards.Where(c => c.la_huu_co == true).ToList();
        if (conHang) cards = cards.Where(c => c.ton_kho > 0).ToList();
        // Sắp xếp
        cards = sort switch
        {
            "price-asc" => cards.OrderBy(c => c.gia_ban).ToList(),
            "price-desc" => cards.OrderByDescending(c => c.gia_ban).ToList(),
            "rating" => cards.OrderByDescending(c => c.diem_danh_gia).ThenByDescending(c => c.so_danh_gia).ToList(),
            "new" => cards.OrderByDescending(c => c.ma_san_pham).ToList(),
            "best" => cards.OrderByDescending(c => c.so_danh_gia).ToList(),
            _ => cards
        };

        var tongSo = cards.Count;
        var soTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)SO_DONG));
        trang = Math.Clamp(trang, 1, soTrang);

        ViewBag.Cards = cards.Skip((trang - 1) * SO_DONG).Take(SO_DONG).ToList();
        ViewBag.TongSo = tongSo;
        ViewBag.Trang = trang;
        ViewBag.SoTrang = soTrang;
        var homNay = DateTime.Today;
        ViewBag.DanhMucs = await Db.danh_muc_san_phams
            .Select(d => new
            {
                d.ma_danh_muc,
                d.ten_danh_muc,
                so_sp = d.san_phams.Count(p => p.trang_thai == TrangThaiSanPham.DangBan
                                            && (p.han_su_dung == null || p.han_su_dung >= homNay))
            })
            .ToListAsync();
        ViewBag.Loc = new { dm, q = q ?? "", gia = gia ?? "", sort = sort ?? "", huuCo, conHang };
        ViewBag.CuaHangDangChon = maCh;
        return View();
    }

    // ---------- Chi tiết sản phẩm ----------
    public async Task<IActionResult> ChiTiet(int id)
    {
        var sp = await Db.san_phams
            .Include(p => p.danh_muc)
            .Include(p => p.hinh_anhs)
            .FirstOrDefaultAsync(p => p.ma_san_pham == id && p.trang_thai == TrangThaiSanPham.DangBan);
        if (sp == null) return NotFound();

        // Sản phẩm đã hết hạn sử dụng không còn bán trên cửa hàng trực tuyến
        if (sp.da_het_han)
        {
            TempData["ThongBao"] = $"'{sp.ten_san_pham}' đã hết hạn sử dụng nên tạm ngừng bán.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(DanhSach));
        }

        var maCh = _gioHang.CuaHangDangChon();
        ViewBag.TonKho = await Db.ton_khos.Where(t => t.ma_cua_hang == maCh && t.ma_san_pham == id)
                                .Select(t => (int?)t.so_luong_ton).FirstOrDefaultAsync() ?? 0;
        ViewBag.CuaHangDangChon = maCh;
        ViewBag.CuaHangs = await Db.cua_hangs.Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong)
                                .Select(c => new { c.ma_cua_hang, c.ten_cua_hang }).ToListAsync();

        var (diem, soLuong) = await DanhGiaService.ThongKe(Db, id);
        ViewBag.DiemDanhGia = diem;
        ViewBag.SoDanhGia = soLuong;
        ViewBag.DanhGias = await Db.danh_gia_san_phams
            .Include(g => g.nguoi_dung)
            .Include(g => g.nguoi_phan_hoi)
            .Where(g => g.ma_san_pham == id && g.trang_thai == TrangThaiDanhGia.HienThi)
            .OrderByDescending(g => g.ngay_danh_gia).ToListAsync();

        var lienQuan = await SanPhamQueries.TruVan(() => Db.san_phams, maCh, sp.ma_danh_muc, base.YeuThich());
        ViewBag.LienQuan = lienQuan.Where(c => c.ma_san_pham != id).Take(4).ToList();

        ViewBag.DaYeuThich = base.YeuThich().Contains(id);
        ViewBag.DanhGiaCuaToi = User.DaDangNhap()
            ? await Db.danh_gia_san_phams.FirstOrDefaultAsync(g => g.ma_nguoi_dung == User.MaNguoiDung() && g.ma_san_pham == id)
            : null;
        // Chỉ khách đã nhận hàng (đơn da_giao) mới được đánh giá sản phẩm này
        ViewBag.CoTheDanhGia = User.DaDangNhap() && User.VaiTro() == VaiTroNguoiDung.KhachHang
            && await DanhGiaService.DaMuaSanPham(Db, User.MaNguoiDung()!.Value, id);
        return View(sp);
    }

    // ---------- Đánh giá sản phẩm ----------
    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.KhachHang)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DanhGia(FormDanhGia form)
    {
        if (!ModelState.IsValid)
        {
            TempData["ThongBao"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTiet), new { id = form.ma_san_pham });
        }

        // Chỉ được đánh giá sản phẩm đã mua và đã nhận hàng
        if (!await DanhGiaService.DaMuaSanPham(Db, User.MaNguoiDung()!.Value, form.ma_san_pham))
        {
            TempData["ThongBao"] = "Bạn chỉ có thể đánh giá sản phẩm sau khi đã nhận hàng từ một đơn đã giao.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTiet), new { id = form.ma_san_pham });
        }

        var (ok, tb) = await DanhGiaService.DanhGia(Db, User.MaNguoiDung()!.Value, form.ma_san_pham, form.so_sao, form.noi_dung);
        TempData["ThongBao"] = tb;
        TempData["Loai"] = ok ? "success" : "danger";
        return RedirectToAction(nameof(ChiTiet), new { id = form.ma_san_pham });
    }

    // ---------- Khách phản hồi lại đánh giá của mình ----------
    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.KhachHang)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PhanHoiDanhGia(int maDanhGia, int maSanPham, string? noiDung)
    {
        var (ok, tb) = await DanhGiaService.PhanHoiKhach(Db, maDanhGia, User.MaNguoiDung()!.Value, noiDung ?? "");
        TempData["ThongBao"] = tb;
        TempData["Loai"] = ok ? "success" : "danger";
        return RedirectToAction(nameof(ChiTiet), null, new { id = maSanPham }, "danh-gia");
    }

    // ---------- Danh sách yêu thích (lưu trong bảng san_pham_nguoi_dung) ----------
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> YeuThich(int id, string? troVe)
    {
        var maNguoiDung = User.MaNguoiDung()!.Value;
        var laAjax = Request.Headers.XRequestedWith == "XMLHttpRequest";
        var homNay = DateTime.Today;
        var spDangBan = await Db.san_phams.AnyAsync(p => p.ma_san_pham == id
            && p.trang_thai == TrangThaiSanPham.DangBan
            && (p.han_su_dung == null || p.han_su_dung >= homNay));

        var thongBao = "Sản phẩm hiện không còn bán hoặc đã hết hạn sử dụng.";
        var loai = "danger";
        bool? daYeuThich = null;

        if (spDangBan)
        {
            var dong = await Db.san_pham_nguoi_dungs.FirstOrDefaultAsync(x =>
                x.ma_nguoi_dung == maNguoiDung && x.ma_san_pham == id && x.loai_tuong_tac == TuongTac.YeuThich);

            if (dong == null)
            {
                Db.san_pham_nguoi_dungs.Add(new SanPhamNguoiDung
                {
                    ma_nguoi_dung = maNguoiDung,
                    ma_san_pham = id,
                    loai_tuong_tac = TuongTac.YeuThich,
                    ngay_tao = DateTime.Now
                });
                thongBao = "Đã thêm vào danh sách yêu thích.";
                loai = "success";
                daYeuThich = true;
            }
            else
            {
                Db.san_pham_nguoi_dungs.Remove(dong);
                thongBao = "Đã xóa khỏi danh sách yêu thích.";
                loai = "info";
                daYeuThich = false;
            }
            await Db.SaveChangesAsync();
        }

        if (laAjax)
        {
            var soYeuThich = await Db.san_pham_nguoi_dungs.CountAsync(x =>
                x.ma_nguoi_dung == maNguoiDung && x.loai_tuong_tac == TuongTac.YeuThich);
            return Json(new { ok = spDangBan, yeuThich = daYeuThich ?? false, tb = thongBao, count = soYeuThich });
        }

        TempData["ThongBao"] = thongBao;
        TempData["Loai"] = loai;
        return Redirect(Url.IsLocalUrl(troVe) ? troVe! : Url.Action("YeuThich")!);
    }

    [Authorize]
    public new async Task<IActionResult> YeuThich()
    {
        var ds = base.YeuThich();
        var maCh = _gioHang.CuaHangDangChon();
        var cards = await SanPhamQueries.TruVan(() => Db.san_phams, maCh, null, ds);
        ViewBag.Cards = cards.Where(c => ds.Contains(c.ma_san_pham)).ToList();
        ViewBag.CuaHangDangChon = maCh;
        return View();
    }
}
