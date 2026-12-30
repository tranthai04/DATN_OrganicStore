using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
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

    private int ma_ncc => User.MaNhaCungCap() ?? 0;

    /// <summary>Danh sách mã sản phẩm đang gắn với nhà cung cấp (dùng làm phạm vi sản phẩm được quản lý).</summary>
    private IQueryable<int> MaSanPhamCuaNcc(int maNcc)
        => Db.ton_kho_nha_cung_caps
            .Where(t => t.ma_nha_cung_cap == maNcc)
            .Select(t => t.ma_san_pham);

    /// <summary>
    /// Nạp sản phẩm đang được sửa nếu thuộc đúng nhóm hàng của loại hình NCC và đang gắn với chính NCC này.
    /// Trả về null nếu không tìm thấy / không thuộc phạm vi.
    /// </summary>
    private async Task<SanPham?> SanPhamThuocNccAsync(int maSanPham, List<int> danhMucIds, bool theoDoi = false)
    {
        var maSpCuaNcc = MaSanPhamCuaNcc(ma_ncc);
        var q = Db.san_phams.Include(p => p.hinh_anhs)
            .Where(p => p.ma_san_pham == maSanPham
                     && danhMucIds.Contains(p.ma_danh_muc)
                     && maSpCuaNcc.Contains(p.ma_san_pham));
        if (!theoDoi) q = q.AsNoTracking();
        return await q.FirstOrDefaultAsync();
    }

    // Gõ thẳng /NhaCungCap cũng vào được trang tổng quan (route mặc định gọi action Index)
    public IActionResult Index() => RedirectToAction(nameof(TrangChu));

    public async Task<IActionResult> TrangChu()
    {
        var ncc = await Db.nha_cung_caps.Include(n => n.nguoi_dung).FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();
        ViewBag.SoChoDuyet = await Db.phieu_nhap_khos.Where(p => p.ma_nha_cung_cap == ma_ncc && p.trang_thai == TrangThaiPhieuNhap.ChoDuyet).CountAsync();
        ViewBag.SoChoNhan = await Db.phieu_nhap_khos.Where(p => p.ma_nha_cung_cap == ma_ncc && p.trang_thai == TrangThaiPhieuNhap.DaXacNhan).CountAsync();
        ViewBag.SoDaGiao = await Db.phieu_nhap_khos.Where(p => p.ma_nha_cung_cap == ma_ncc && p.trang_thai == TrangThaiPhieuNhap.HoanThanh).CountAsync();
        ViewBag.DoanhThu = await Db.phieu_nhap_khos
            .Where(p => p.ma_nha_cung_cap == ma_ncc && p.trang_thai == TrangThaiPhieuNhap.HoanThanh)
            .SumAsync(p => (decimal?)p.tong_tien) ?? 0;
        ViewBag.SoMatHang = await Db.ton_kho_nha_cung_caps
            .CountAsync(t => t.ma_nha_cung_cap == ma_ncc && t.so_luong > 0);
        ViewBag.PhieuMoi = await Db.phieu_nhap_khos.AsNoTracking().Include(p => p.cua_hang)
            .Where(p => p.ma_nha_cung_cap == ma_ncc).OrderByDescending(p => p.ngay_tao).Take(5).ToListAsync();
        ViewBag.Kho = await Db.ton_kho_nha_cung_caps.AsNoTracking().Include(t => t.san_pham).ThenInclude(p => p.hinh_anhs)
            .Where(t => t.ma_nha_cung_cap == ma_ncc).OrderBy(t => t.so_luong).Take(5).ToListAsync();
        return View(ncc);
    }

    public async Task<IActionResult> PhieuNhap(string? tt)
    {
        var q = Db.phieu_nhap_khos
            .Include(p => p.cua_hang).Include(p => p.nhan_vien_tao).ThenInclude(n => n.nguoi_dung)
            .Where(p => p.ma_nha_cung_cap == ma_ncc);
        if (!string.IsNullOrEmpty(tt)) q = q.Where(p => p.trang_thai == tt);
        ViewBag.Phieus = await q.OrderByDescending(p => p.ngay_tao).ToListAsync();
        ViewBag.Tt = tt;
        return View();
    }

    public async Task<IActionResult> XemPhieu(int id)
    {
        var phieu = await Db.phieu_nhap_khos
            .Include(p => p.cua_hang).Include(p => p.nha_cung_cap)
            .Include(p => p.nhan_vien_tao).ThenInclude(n => n.nguoi_dung)
            .Include(p => p.nhan_vien_kho).ThenInclude(n => n!.nguoi_dung)
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(s => s.hinh_anhs)
            .FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_nha_cung_cap == ma_ncc);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanXuat(int id, Dictionary<int, int>? soLuongXuat)
    {
        var thuocNcc = await Db.phieu_nhap_khos.AsNoTracking()
            .AnyAsync(p => p.ma_phieu_nhap == id && p.ma_nha_cung_cap == ma_ncc);
        if (!thuocNcc) return NotFound();

        // Form gửi số lượng theo từng sản phẩm (soLuongXuat[ma_san_pham]); thiếu dòng nào sẽ báo lỗi ở service.
        var loi = await PhieuNhapService.NhaCungCapXacNhanXuat(
            Db, id, ma_ncc, soLuongXuat ?? new Dictionary<int, int>());
        TempData["ThongBao"] = loi.Length == 0 ? "Đã xác nhận xuất hàng. Vui lòng giao hàng đúng hẹn." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(XemPhieu), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoi(int id, string? lyDo)
    {
        var phieu = await Db.phieu_nhap_khos.AsNoTracking().FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_nha_cung_cap == ma_ncc);
        if (phieu == null) return NotFound();
        var loi = await PhieuNhapService.NhaCungCapTuChoi(Db, id, ma_ncc, (lyDo ?? "").Trim());
        TempData["ThongBao"] = loi.Length == 0 ? "Đã từ chối phiếu nhập." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(PhieuNhap));
    }

    // ---------- Kho hàng ----------
    /// <summary>Danh sách mặt hàng nhà cung cấp có thể cung cấp và số lượng hiện có.</summary>
    public async Task<IActionResult> KhoHang(string? q)
    {
        var ncc = await Db.nha_cung_caps.FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        var homNay = DateTime.Today;
        var maSpCuaNcc = MaSanPhamCuaNcc(ma_ncc);
        var sanPhamQuery = Db.san_phams
            .Where(p => danhMucIds.Contains(p.ma_danh_muc) && maSpCuaNcc.Contains(p.ma_san_pham));
        if (!string.IsNullOrWhiteSpace(q))
            sanPhamQuery = sanPhamQuery.Where(p => p.ten_san_pham.Contains(q.Trim()));

        ViewBag.SanPhams = await sanPhamQuery
            .OrderBy(p => p.ma_danh_muc).ThenBy(p => p.ten_san_pham)
            .Select(p => new
            {
                p.ma_san_pham,
                p.ten_san_pham,
                p.don_vi_tinh,
                p.ma_danh_muc,
                ten_danh_muc = p.danh_muc.ten_danh_muc,
                p.han_su_dung,
                p.trang_thai,
                het_han = p.han_su_dung != null && p.han_su_dung < homNay,
                ngung_ban = p.trang_thai != TrangThaiSanPham.DangBan,
                hinh_anh = p.hinh_anhs.OrderBy(h => h.ma_hinh_anh)
                    .Select(h => h.duong_dan_hinh_anh).FirstOrDefault()
            })
            .ToListAsync();

        var ton = await Db.ton_kho_nha_cung_caps
            .Where(t => t.ma_nha_cung_cap == ma_ncc)
            .ToListAsync();
        ViewBag.Ton = ton.ToDictionary(t => t.ma_san_pham, t => t.so_luong);
        ViewBag.NgayCapNhat = ton.Count == 0 ? null : ton.Max(t => t.ngay_cap_nhat);
        ViewBag.TuKhoa = q;
        return View(ncc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatKhoHang(int[]? maSanPham, int[]? soLuong)
    {
        var ncc = await Db.nha_cung_caps.FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        // Chỉ chấp nhận sản phẩm thuộc nhóm hàng của loại hình NCC và đang gắn với chính NCC này
        // (tránh sửa tồn kho / chiếm sản phẩm của Admin hoặc nhà cung cấp khác).
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        var maSpCuaNcc = MaSanPhamCuaNcc(ma_ncc);
        var sanPhamHopLe = (await Db.san_phams
            .Where(p => danhMucIds.Contains(p.ma_danh_muc) && maSpCuaNcc.Contains(p.ma_san_pham))
            .Select(p => p.ma_san_pham)
            .ToListAsync()).ToHashSet();

        var hienCo = (await Db.ton_kho_nha_cung_caps
            .Where(t => t.ma_nha_cung_cap == ma_ncc)
            .ToListAsync()).ToDictionary(t => t.ma_san_pham);

        var soDong = Math.Min(maSanPham?.Length ?? 0, soLuong?.Length ?? 0);
        for (var i = 0; i < soDong; i++)
        {
            var maSp = maSanPham![i];
            if (!sanPhamHopLe.Contains(maSp)) continue;

            var sl = Math.Max(0, soLuong![i]);
            if (hienCo.TryGetValue(maSp, out var dong))
            {
                // Giữ lại dòng dù số lượng = 0 để sản phẩm vẫn thuộc phạm vi quản lý của NCC này.
                dong.so_luong = sl;
                dong.ngay_cap_nhat = DateTime.Now;
            }
        }

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật số lượng hàng có.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(KhoHang));
    }

    // ---------- Đăng tin / cập nhật sản phẩm cung cấp ----------
    /// <summary>
    /// Nhà cung cấp chỉ được đăng sản phẩm thuộc nhóm hàng của loại hình mình.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> SanPhamForm(int? id)
    {
        var ncc = await Db.nha_cung_caps.FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        ViewBag.Ncc = ncc;
        ViewBag.DanhMucs = await Db.danh_muc_san_phams
            .Where(d => danhMucIds.Contains(d.ma_danh_muc))
            .OrderBy(d => d.ten_danh_muc)
            .ToListAsync();

        if (id.HasValue)
        {
            var sp = await SanPhamThuocNccAsync(id.Value, danhMucIds);
            if (sp == null) return NotFound();
            return View(sp);
        }

        return View(new SanPham
        {
            ma_danh_muc = danhMucIds.FirstOrDefault(),
            trang_thai = TrangThaiSanPham.DangBan,
            don_vi_tinh = "kg",
            gia_ban = 0
        });
    }

    // Xem trước sản phẩm trước khi đăng / lưu (không ghi gì vào CSDL)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XemTruocSanPham(int? maSanPham, int maDanhMuc, string? tenSanPham, string? moTa,
        string? cachBaoQuan, string? donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        string? laHuuCo, string? trangThai, string? danhSachHinh)
    {
        var ncc = await Db.nha_cung_caps.FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        var laSua = maSanPham.HasValue && maSanPham.Value > 0;
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        if (!danhMucIds.Contains(maDanhMuc))
        {
            TempData["ThongBao"] = $"Nhà cung cấp loại “{LoaiNhaCungCap.Ten(ncc.loai_nha_cung_cap)}” chỉ được đăng sản phẩm thuộc nhóm: {LoaiNhaCungCap.NhomHang(ncc.loai_nha_cung_cap)}.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        // Chỉ xem trước được sản phẩm đang thuộc phạm vi quản lý của chính nhà cung cấp này.
        SanPham? spCu = null;
        if (laSua)
        {
            spCu = await SanPhamThuocNccAsync(maSanPham!.Value, danhMucIds);
            if (spCu == null) return NotFound();
        }

        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0 trước khi xem trước.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var ngayNhapVal = ParseDate(ngayNhap);
        var hanSuDungVal = ParseDate(hanSuDung);
        var ngayNhapNhap = ngayNhapVal ?? spCu?.ngay_nhap;
        var ngayNhapHieuLuc = ngayNhapNhap ?? DateTime.Today;
        var loiNgay = HanSuDung.KiemTraNgay(ngayNhapNhap, hanSuDungVal, spCu?.ngay_nhap, spCu?.han_su_dung);
        if (loiNgay == null && hanSuDungVal.HasValue && hanSuDungVal.Value.Date < ngayNhapHieuLuc.Date)
            loiNgay = "Hạn sử dụng phải sau ngày nhập hàng.";
        if (loiNgay != null)
        {
            TempData["ThongBao"] = loiNgay;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        var trangThaiMoi = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        var loiHsd = HanSuDung.KiemTraLuuSanPham(hanSuDungVal, spCu?.han_su_dung, trangThaiMoi);
        if (loiHsd != null)
        {
            TempData["ThongBao"] = loiHsd;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        var danhMuc = await Db.danh_muc_san_phams.FirstOrDefaultAsync(d => d.ma_danh_muc == maDanhMuc);
        var sp = new SanPham
        {
            ma_san_pham = laSua ? maSanPham!.Value : 0,
            ma_danh_muc = maDanhMuc,
            ten_san_pham = tenSanPham.Trim(),
            mo_ta = moTa,
            cach_bao_quan = cachBaoQuan,
            don_vi_tinh = donViTinh.Trim(),
            gia_ban = giaBan,
            ngay_nhap = ngayNhapHieuLuc,
            han_su_dung = hanSuDungVal,
            la_huu_co = laHuuCo == "co",
            trang_thai = trangThaiMoi
        };

        ViewBag.HinhAnhs = DanhSachHinh.Tach(danhSachHinh);
        ViewBag.TenDanhMuc = danhMuc?.ten_danh_muc ?? "—";
        ViewBag.LuuController = "NhaCungCap";
        ViewBag.LuuAction = nameof(LuuSanPham);
        ViewBag.LaHuuCoValue = laHuuCo == "co" ? "co" : "khong";
        ViewBag.QuayLaiUrl = Url.Action(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        ViewBag.TieuDe = laSua ? "Xem trước cập nhật sản phẩm cung cấp" : "Xem trước sản phẩm trước khi đăng";
        return View("~/Views/Shared/XemTruocSanPham.cshtml", sp);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuSanPham(int? maSanPham, int maDanhMuc, string tenSanPham, string? moTa,
        string? cachBaoQuan, string donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        string? laHuuCo, string? trangThai, string? danhSachHinh)
    {
        var ncc = await Db.nha_cung_caps.FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        // Chặn tuyệt đối việc đăng sản phẩm ngoài nhóm hàng được phép của nhà cung cấp.
        var laSua = maSanPham.HasValue && maSanPham.Value > 0;
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        if (!danhMucIds.Contains(maDanhMuc))
        {
            TempData["ThongBao"] = $"Nhà cung cấp loại “{LoaiNhaCungCap.Ten(ncc.loai_nha_cung_cap)}” chỉ được đăng sản phẩm thuộc nhóm: {LoaiNhaCungCap.NhomHang(ncc.loai_nha_cung_cap)}.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        // Chỉ được sửa sản phẩm đang thuộc phạm vi quản lý của chính nhà cung cấp này
        // (tránh sửa sản phẩm của Admin / nhà cung cấp khác cùng nhóm hàng).
        SanPham? spCu = null;
        if (laSua)
        {
            spCu = await SanPhamThuocNccAsync(maSanPham!.Value, danhMucIds, theoDoi: true);
            if (spCu == null) return NotFound();
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var ngayNhapVal = ParseDate(ngayNhap);
        var hanSuDungVal = ParseDate(hanSuDung);
        var ngayNhapNhap = ngayNhapVal ?? spCu?.ngay_nhap;
        var ngayNhapHieuLuc = ngayNhapNhap ?? DateTime.Today;
        var loiNgay = HanSuDung.KiemTraNgay(ngayNhapNhap, hanSuDungVal, spCu?.ngay_nhap, spCu?.han_su_dung);
        if (loiNgay == null && hanSuDungVal.HasValue && hanSuDungVal.Value.Date < ngayNhapHieuLuc.Date)
            loiNgay = "Hạn sử dụng phải sau ngày nhập hàng.";
        if (loiNgay != null)
        {
            TempData["ThongBao"] = loiNgay;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        var trangThaiMoi = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        var loiHsd = HanSuDung.KiemTraLuuSanPham(hanSuDungVal, spCu?.han_su_dung, trangThaiMoi);
        if (loiHsd != null)
        {
            TempData["ThongBao"] = loiHsd;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        await using var tx = await Db.Database.BeginTransactionAsync();

        SanPham sp;
        string thongBao;
        var laMoi = spCu == null;
        if (spCu != null)
        {
            sp = spCu;
            sp.ngay_cap_nhat = DateTime.Now;
            thongBao = "Đã cập nhật thông tin sản phẩm cung cấp.";
        }
        else
        {
            sp = new SanPham
            {
                ngay_tao = DateTime.Now,
                ngay_nhap = ngayNhapHieuLuc,
                trang_thai = trangThaiMoi
            };
            Db.san_phams.Add(sp);
            thongBao = "Đã đăng sản phẩm mới.";
        }

        sp.ma_danh_muc = maDanhMuc;
        sp.ten_san_pham = tenSanPham.Trim();
        sp.mo_ta = moTa;
        sp.cach_bao_quan = cachBaoQuan;
        sp.don_vi_tinh = donViTinh.Trim();
        sp.gia_ban = giaBan;
        sp.ngay_nhap = ngayNhapHieuLuc;
        sp.han_su_dung = hanSuDungVal;
        sp.la_huu_co = string.IsNullOrWhiteSpace(laHuuCo) ? sp.la_huu_co : laHuuCo == "co";
        sp.trang_thai = trangThaiMoi;

        // Đồng bộ hình ảnh: giữ đúng thứ tự người dùng chọn (ảnh đầu tiên là ảnh chính),
        // ảnh bị bấm xóa sẽ được gỡ khỏi sản phẩm.
        if (danhSachHinh != null)
        {
            var duongDans = DanhSachHinh.Tach(danhSachHinh);
            var cu = sp.hinh_anhs.OrderBy(h => h.ma_hinh_anh).ToList();
            if (!cu.Select(h => h.duong_dan_hinh_anh).SequenceEqual(duongDans))
            {
                Db.hinh_anh_san_phams.RemoveRange(cu);
                sp.hinh_anhs.Clear();
                foreach (var duongDan in duongDans)
                    sp.hinh_anhs.Add(new HinhAnhSanPham { duong_dan_hinh_anh = duongDan });
            }
        }

        await Db.SaveChangesAsync();

        // Sản phẩm mới: ghi nhận thuộc nhà cung cấp này bằng dòng tồn kho số lượng 0
        // để sản phẩm vẫn nằm trong phạm vi quản lý (kho hàng / sửa sản phẩm) của NCC.
        if (laMoi)
        {
            Db.ton_kho_nha_cung_caps.Add(new TonKhoNhaCungCap
            {
                ma_nha_cung_cap = ma_ncc,
                ma_san_pham = sp.ma_san_pham,
                so_luong = 0,
                ngay_cap_nhat = DateTime.Now
            });
            await Db.SaveChangesAsync();
        }

        await tx.CommitAsync();
        TempData["ThongBao"] = thongBao;
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(KhoHang));
    }

    // ---------- Hồ sơ ----------
    public async Task<IActionResult> HoSo()
    {
        var ncc = await Db.nha_cung_caps.Include(n => n.nguoi_dung).FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();
        ViewBag.CoTheXoaHoSo = true;
        return View(ncc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatHoSo(string? soDienThoai, string? diaChi)
    {
        var ncc = await Db.nha_cung_caps.Include(n => n.nguoi_dung).FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        var sdt = soDienThoai?.Trim();
        if (!string.IsNullOrEmpty(sdt) && !Regex.IsMatch(sdt, @"^0\d{9}$"))
        {
            TempData["ThongBao"] = "Số điện thoại phải gồm đúng 10 chữ số, bắt đầu bằng 0 (VD: 0912345678).";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(HoSo));
        }

        // Loại hình cung cấp do quản trị viên thiết lập (mỗi NCC cố định một nhóm hàng),
        // nhà cung cấp chỉ cập nhật thông tin liên hệ.
        ncc.nguoi_dung.so_dien_thoai = string.IsNullOrEmpty(sdt) ? null : sdt;
        ncc.nguoi_dung.dia_chi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        ncc.nguoi_dung.ngay_cap_nhat = DateTime.Now;

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật thông tin liên hệ.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(HoSo));
    }
}
