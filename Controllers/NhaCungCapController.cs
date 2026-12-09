using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>
/// Khu làm việc của nhà cung cấp: xem phiếu nhập được giao, xác nhận xuất hàng / từ chối, hồ sơ.
/// </summary>
[Authorize(Roles = VaiTroNguoiDung.NhaCungCap)]
public class NhaCungCapController : BaseController
{
    public NhaCungCapController(AppDbContext db) : base(db) { }

    private int MaNcc => User.MaNhaCungCap() ?? 0;

    // Gõ thẳng /NhaCungCap cũng vào được trang tổng quan (route mặc định gọi action Index)
    public IActionResult Index() => RedirectToAction(nameof(TrangChu));

    public async Task<IActionResult> TrangChu()
    {
        var ncc = await Db.NhaCungCaps.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();
        ViewBag.SoChoDuyet = await Db.PhieuNhapKhos.Where(p => p.MaNhaCungCap == MaNcc && p.TrangThai == TrangThaiPhieuNhap.ChoDuyet).CountAsync();
        ViewBag.SoChoNhan = await Db.PhieuNhapKhos.Where(p => p.MaNhaCungCap == MaNcc && p.TrangThai == TrangThaiPhieuNhap.DaXacNhan).CountAsync();
        ViewBag.SoDaGiao = await Db.PhieuNhapKhos.Where(p => p.MaNhaCungCap == MaNcc && p.TrangThai == TrangThaiPhieuNhap.HoanThanh).CountAsync();
        ViewBag.DoanhThu = await Db.PhieuNhapKhos
            .Where(p => p.MaNhaCungCap == MaNcc && p.TrangThai == TrangThaiPhieuNhap.HoanThanh)
            .SumAsync(p => (decimal?)p.TongTien) ?? 0;
        ViewBag.SoMatHang = await Db.TonKhoNhaCungCaps
            .CountAsync(t => t.MaNhaCungCap == MaNcc && t.SoLuong > 0);
        return View(ncc);
    }

    public async Task<IActionResult> PhieuNhap(string? tt)
    {
        var q = Db.PhieuNhapKhos
            .Include(p => p.CuaHang).Include(p => p.NhanVienTao).ThenInclude(n => n.NguoiDung)
            .Where(p => p.MaNhaCungCap == MaNcc);
        if (!string.IsNullOrEmpty(tt)) q = q.Where(p => p.TrangThai == tt);
        ViewBag.Phieus = await q.OrderByDescending(p => p.NgayTao).ToListAsync();
        ViewBag.Tt = tt;
        return View();
    }

    public async Task<IActionResult> XemPhieu(int id)
    {
        var phieu = await Db.PhieuNhapKhos
            .Include(p => p.CuaHang).Include(p => p.NhanVienTao).ThenInclude(n => n.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .FirstOrDefaultAsync(p => p.MaPhieuNhap == id && p.MaNhaCungCap == MaNcc);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanXuat(int id, int[]? soLuongXuat)
    {
        var phieu = await Db.PhieuNhapKhos.Include(p => p.ChiTiets).FirstOrDefaultAsync(p => p.MaPhieuNhap == id && p.MaNhaCungCap == MaNcc);
        if (phieu == null) return NotFound();

        var map = new Dictionary<int, int>();
        var ids = phieu.ChiTiets.Select(c => c.MaSanPham).OrderBy(x => x).ToList();
        if (soLuongXuat != null && soLuongXuat.Length == ids.Count)
            for (int i = 0; i < ids.Count; i++) map[ids[i]] = soLuongXuat[i];

        var loi = await PhieuNhapService.NhaCungCapXacNhanXuat(Db, id, MaNcc, map);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã xác nhận xuất hàng. Vui lòng giao hàng đúng hẹn." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(XemPhieu), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoi(int id, string lyDo)
    {
        var phieu = await Db.PhieuNhapKhos.AsNoTracking().FirstOrDefaultAsync(p => p.MaPhieuNhap == id && p.MaNhaCungCap == MaNcc);
        if (phieu == null) return NotFound();
        var loi = await PhieuNhapService.NhaCungCapTuChoi(Db, id, MaNcc, lyDo.Trim());
        TempData["ThongBao"] = loi.Length == 0 ? "Đã từ chối phiếu nhập." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(PhieuNhap));
    }

    // ---------- Kho hàng ----------
    /// <summary>Danh sách mặt hàng nhà cung cấp có thể cung cấp và số lượng hiện có.</summary>
    public async Task<IActionResult> KhoHang()
    {
        var ncc = await Db.NhaCungCaps.FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.LoaiNhaCungCap).ToList();
        ViewBag.SanPhams = await Db.SanPhams
            .Where(p => danhMucIds.Contains(p.MaDanhMuc))
            .OrderBy(p => p.MaDanhMuc).ThenBy(p => p.TenSanPham)
            .Select(p => new
            {
                p.MaSanPham,
                p.TenSanPham,
                p.DonViTinh,
                p.MaDanhMuc,
                TenDanhMuc = p.DanhMuc.TenDanhMuc
            })
            .ToListAsync();

        var ton = await Db.TonKhoNhaCungCaps
            .Where(t => t.MaNhaCungCap == MaNcc)
            .ToListAsync();
        ViewBag.Ton = ton.ToDictionary(t => t.MaSanPham, t => t.SoLuong);
        ViewBag.NgayCapNhat = ton.Count == 0 ? null : ton.Max(t => t.NgayCapNhat);
        return View(ncc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatKhoHang(int[]? maSanPham, int[]? soLuong)
    {
        var ncc = await Db.NhaCungCaps.FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        // Chỉ chấp nhận sản phẩm thuộc nhóm hàng của loại hình NCC.
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.LoaiNhaCungCap).ToList();
        var sanPhamHopLe = (await Db.SanPhams
            .Where(p => danhMucIds.Contains(p.MaDanhMuc))
            .Select(p => p.MaSanPham)
            .ToListAsync()).ToHashSet();

        var hienCo = (await Db.TonKhoNhaCungCaps
            .Where(t => t.MaNhaCungCap == MaNcc)
            .ToListAsync()).ToDictionary(t => t.MaSanPham);

        var soDong = Math.Min(maSanPham?.Length ?? 0, soLuong?.Length ?? 0);
        for (var i = 0; i < soDong; i++)
        {
            var maSp = maSanPham![i];
            if (!sanPhamHopLe.Contains(maSp)) continue;

            var sl = Math.Max(0, soLuong![i]);
            if (hienCo.TryGetValue(maSp, out var dong))
            {
                if (sl == 0) Db.TonKhoNhaCungCaps.Remove(dong);
                else
                {
                    dong.SoLuong = sl;
                    dong.NgayCapNhat = DateTime.Now;
                }
            }
            else if (sl > 0)
            {
                Db.TonKhoNhaCungCaps.Add(new TonKhoNhaCungCap
                {
                    MaNhaCungCap = MaNcc,
                    MaSanPham = maSp,
                    SoLuong = sl,
                    NgayCapNhat = DateTime.Now
                });
            }
        }

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật số lượng hàng có.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(KhoHang));
    }

    // ---------- Hồ sơ ----------
    public async Task<IActionResult> HoSo()
    {
        var ncc = await Db.NhaCungCaps.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();
        return View(ncc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatHoSo(string soDienThoai, string diaChi, string? loaiNhaCungCap)
    {
        var ncc = await Db.NhaCungCaps.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        if (!LoaiNhaCungCap.HopLe(loaiNhaCungCap))
        {
            TempData["ThongBao"] = "Vui lòng chọn loại hình nhà cung cấp.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(HoSo));
        }

        ncc.NguoiDung.SoDienThoai = soDienThoai?.Trim();
        ncc.NguoiDung.DiaChi = diaChi?.Trim();
        ncc.NguoiDung.NgayCapNhat = DateTime.Now;
        ncc.LoaiNhaCungCap = loaiNhaCungCap!;

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật hồ sơ.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(HoSo));
    }
}
