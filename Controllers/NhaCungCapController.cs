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

    // ---------- Hồ sơ ----------
    public async Task<IActionResult> HoSo()
    {
        var ncc = await Db.NhaCungCaps.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();
        return View(ncc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatHoSo(string soDienThoai, string diaChi)
    {
        var ncc = await Db.NhaCungCaps.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();
        ncc.NguoiDung.SoDienThoai = soDienThoai?.Trim();
        ncc.NguoiDung.DiaChi = diaChi?.Trim();
        ncc.NguoiDung.NgayCapNhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật hồ sơ.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(HoSo));
    }
}
