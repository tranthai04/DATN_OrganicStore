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
    public async Task<IActionResult> DanhSach(int? dm, string? q, string? gia, string? sort, int trang = 1)
    {
        const int SO_DONG = 9;
        var maCh = _gioHang.CuaHangDangChon();

        var cards = await SanPhamQueries.TruVan(() => Db.SanPhams, maCh, dm, base.YeuThich());

        // Lọc theo từ khóa + khoảng giá
        if (!string.IsNullOrWhiteSpace(q))
        {
            var tu = q.Trim().ToLower();
            cards = cards.Where(c => c.TenSanPham.ToLower().Contains(tu) || c.TenDanhMuc.ToLower().Contains(tu)).ToList();
        }
        if (!string.IsNullOrEmpty(gia))
        {
            var parts = gia.Split('-');
            if (parts.Length == 2 && decimal.TryParse(parts[0], out var tuGia) && decimal.TryParse(parts[1], out var denGia))
                cards = cards.Where(c => c.GiaBan >= tuGia && c.GiaBan <= denGia).ToList();
        }

        // Sắp xếp
        cards = sort switch
        {
            "price-asc" => cards.OrderBy(c => c.GiaBan).ToList(),
            "price-desc" => cards.OrderByDescending(c => c.GiaBan).ToList(),
            "rating" => cards.OrderByDescending(c => c.DiemDanhGia).ThenByDescending(c => c.SoDanhGia).ToList(),
            "new" => cards.OrderByDescending(c => c.MaSanPham).ToList(),
            "best" => cards.OrderByDescending(c => c.SoDanhGia).ToList(),
            _ => cards
        };

        var tongSo = cards.Count;
        var soTrang = Math.Max(1, (int)Math.Ceiling(tongSo / (double)SO_DONG));
        trang = Math.Clamp(trang, 1, soTrang);

        ViewBag.Cards = cards.Skip((trang - 1) * SO_DONG).Take(SO_DONG).ToList();
        ViewBag.TongSo = tongSo;
        ViewBag.Trang = trang;
        ViewBag.SoTrang = soTrang;
        ViewBag.DanhMucs = await Db.DanhMucSanPhams
            .Select(d => new { d.MaDanhMuc, d.TenDanhMuc, SoSp = d.SanPhams.Count(p => p.TrangThai == TrangThaiSanPham.DangBan) })
            .ToListAsync();
        ViewBag.Loc = new { dm, q = q ?? "", gia = gia ?? "", sort = sort ?? "" };
        ViewBag.CuaHangDangChon = maCh;
        return View();
    }

    // ---------- Chi tiết sản phẩm ----------
    public async Task<IActionResult> ChiTiet(int id)
    {
        var sp = await Db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .FirstOrDefaultAsync(p => p.MaSanPham == id && p.TrangThai == TrangThaiSanPham.DangBan);
        if (sp == null) return NotFound();

        var maCh = _gioHang.CuaHangDangChon();
        ViewBag.TonKho = await Db.TonKhos.Where(t => t.MaCuaHang == maCh && t.MaSanPham == id)
                                .Select(t => (int?)t.SoLuongTon).FirstOrDefaultAsync() ?? 0;
        ViewBag.CuaHangDangChon = maCh;
        ViewBag.CuaHangs = await Db.CuaHangs.Where(c => c.TrangThai == TrangThaiCuaHang.HoatDong)
                                .Select(c => new { c.MaCuaHang, c.TenCuaHang }).ToListAsync();

        var (diem, soLuong) = await DanhGiaService.ThongKe(Db, id);
        ViewBag.DiemDanhGia = diem;
        ViewBag.SoDanhGia = soLuong;
        ViewBag.DanhGias = await Db.DanhGiaSanPhams
            .Include(g => g.NguoiDung)
            .Include(g => g.NguoiPhanHoi)
            .Where(g => g.MaSanPham == id && g.TrangThai == TrangThaiDanhGia.HienThi)
            .OrderByDescending(g => g.NgayDanhGia).ToListAsync();

        var lienQuan = await SanPhamQueries.TruVan(() => Db.SanPhams, maCh, sp.MaDanhMuc, base.YeuThich());
        ViewBag.LienQuan = lienQuan.Where(c => c.MaSanPham != id).Take(4).ToList();

        ViewBag.DaYeuThich = base.YeuThich().Contains(id);
        ViewBag.DanhGiaCuaToi = User.DaDangNhap()
            ? await Db.DanhGiaSanPhams.FirstOrDefaultAsync(g => g.MaNguoiDung == User.MaNguoiDung() && g.MaSanPham == id)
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
            return RedirectToAction(nameof(ChiTiet), new { id = form.MaSanPham });
        }

        // Chỉ được đánh giá sản phẩm đã mua và đã nhận hàng
        if (!await DanhGiaService.DaMuaSanPham(Db, User.MaNguoiDung()!.Value, form.MaSanPham))
        {
            TempData["ThongBao"] = "Bạn chỉ có thể đánh giá sản phẩm sau khi đã nhận hàng từ một đơn đã giao.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTiet), new { id = form.MaSanPham });
        }

        var (ok, tb) = await DanhGiaService.DanhGia(Db, User.MaNguoiDung()!.Value, form.MaSanPham, form.SoSao, form.NoiDung);
        TempData["ThongBao"] = tb;
        TempData["Loai"] = ok ? "success" : "danger";
        return RedirectToAction(nameof(ChiTiet), new { id = form.MaSanPham });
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
        var spDangBan = await Db.SanPhams.AnyAsync(p => p.MaSanPham == id && p.TrangThai == TrangThaiSanPham.DangBan);

        var thongBao = "Sản phẩm hiện không còn bán.";
        var loai = "danger";
        bool? daYeuThich = null;

        if (spDangBan)
        {
            var dong = await Db.SanPhamNguoiDungs.FirstOrDefaultAsync(x =>
                x.MaNguoiDung == maNguoiDung && x.MaSanPham == id && x.LoaiTuongTac == TuongTac.YeuThich);

            if (dong == null)
            {
                Db.SanPhamNguoiDungs.Add(new SanPhamNguoiDung
                {
                    MaNguoiDung = maNguoiDung,
                    MaSanPham = id,
                    LoaiTuongTac = TuongTac.YeuThich,
                    NgayTao = DateTime.Now
                });
                thongBao = "Đã thêm vào danh sách yêu thích.";
                loai = "success";
                daYeuThich = true;
            }
            else
            {
                Db.SanPhamNguoiDungs.Remove(dong);
                thongBao = "Đã xóa khỏi danh sách yêu thích.";
                loai = "info";
                daYeuThich = false;
            }
            await Db.SaveChangesAsync();
        }

        if (laAjax)
        {
            var soYeuThich = await Db.SanPhamNguoiDungs.CountAsync(x =>
                x.MaNguoiDung == maNguoiDung && x.LoaiTuongTac == TuongTac.YeuThich);
            return Json(new { ok = spDangBan, yeuThich = daYeuThich ?? false, tb = thongBao, count = soYeuThich });
        }

        TempData["ThongBao"] = thongBao;
        TempData["Loai"] = loai;
        return Redirect(string.IsNullOrEmpty(troVe) ? Url.Action("YeuThich")! : troVe);
    }

    [Authorize]
    public async Task<IActionResult> YeuThich()
    {
        var ds = base.YeuThich();
        var maCh = _gioHang.CuaHangDangChon();
        var cards = await SanPhamQueries.TruVan(() => Db.SanPhams, maCh, null, ds);
        ViewBag.Cards = cards.Where(c => ds.Contains(c.MaSanPham)).ToList();
        ViewBag.CuaHangDangChon = maCh;
        return View();
    }
}
