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

    /// <summary>
    /// Kiểm tra ngày nhập / hạn sử dụng: không được ở quá khứ và hạn sử dụng phải sau ngày nhập.
    /// Trả về null nếu hợp lệ, ngược lại là thông báo lỗi.
    /// </summary>
    private static string? KiemTraNgay(DateTime? ngayNhap, DateTime? hanSuDung)
    {
        if (ngayNhap.HasValue && ngayNhap.Value.Date < DateTime.Today)
            return "Ngày nhập không được chọn ngày trong quá khứ.";
        if (hanSuDung.HasValue && hanSuDung.Value.Date < DateTime.Today)
            return "Hạn sử dụng không được chọn ngày trong quá khứ.";
        if (hanSuDung.HasValue && ngayNhap.HasValue && hanSuDung.Value.Date < ngayNhap.Value.Date)
            return "Hạn sử dụng phải sau ngày nhập hàng.";
        return null;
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
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham)
            .FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_nha_cung_cap == ma_ncc);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanXuat(int id, int[]? soLuongXuat)
    {
        var phieu = await Db.phieu_nhap_khos.Include(p => p.chi_tiets).FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_nha_cung_cap == ma_ncc);
        if (phieu == null) return NotFound();

        var map = new Dictionary<int, int>();
        var ids = phieu.chi_tiets.Select(c => c.ma_san_pham).OrderBy(x => x).ToList();
        if (soLuongXuat != null && soLuongXuat.Length == ids.Count)
            for (int i = 0; i < ids.Count; i++) map[ids[i]] = soLuongXuat[i];

        var loi = await PhieuNhapService.NhaCungCapXacNhanXuat(Db, id, ma_ncc, map);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã xác nhận xuất hàng. Vui lòng giao hàng đúng hẹn." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(XemPhieu), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoi(int id, string lyDo)
    {
        var phieu = await Db.phieu_nhap_khos.AsNoTracking().FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_nha_cung_cap == ma_ncc);
        if (phieu == null) return NotFound();
        var loi = await PhieuNhapService.NhaCungCapTuChoi(Db, id, ma_ncc, lyDo.Trim());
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
        var sanPhamQuery = Db.san_phams
            .Where(p => danhMucIds.Contains(p.ma_danh_muc));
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

        // Chỉ chấp nhận sản phẩm thuộc nhóm hàng của loại hình NCC.
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        var sanPhamHopLe = (await Db.san_phams
            .Where(p => danhMucIds.Contains(p.ma_danh_muc))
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
                if (sl == 0) Db.ton_kho_nha_cung_caps.Remove(dong);
                else
                {
                    dong.so_luong = sl;
                    dong.ngay_cap_nhat = DateTime.Now;
                }
            }
            else if (sl > 0)
            {
                Db.ton_kho_nha_cung_caps.Add(new TonKhoNhaCungCap
                {
                    ma_nha_cung_cap = ma_ncc,
                    ma_san_pham = maSp,
                    so_luong = sl,
                    ngay_cap_nhat = DateTime.Now
                });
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
            var sp = await Db.san_phams.Include(p => p.hinh_anhs)
                .FirstOrDefaultAsync(p => p.ma_san_pham == id && danhMucIds.Contains(p.ma_danh_muc));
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

        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0 trước khi xem trước.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var ngayNhapVal = ParseDate(ngayNhap);
        var hanSuDungVal = ParseDate(hanSuDung);
        var loiNgay = KiemTraNgay(ngayNhapVal, hanSuDungVal);
        if (loiNgay != null)
        {
            TempData["ThongBao"] = loiNgay;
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
            ngay_nhap = ngayNhapVal,
            han_su_dung = hanSuDungVal,
            la_huu_co = laHuuCo == "co",
            trang_thai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan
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
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.loai_nha_cung_cap).ToList();
        if (!danhMucIds.Contains(maDanhMuc))
        {
            TempData["ThongBao"] = $"Nhà cung cấp loại “{LoaiNhaCungCap.Ten(ncc.loai_nha_cung_cap)}” chỉ được đăng sản phẩm thuộc nhóm: {LoaiNhaCungCap.NhomHang(ncc.loai_nha_cung_cap)}.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue ? new { id = maSanPham } : null);
        }

        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var ngayNhapVal = ParseDate(ngayNhap);
        var hanSuDungVal = ParseDate(hanSuDung);
        var loiNgay = KiemTraNgay(ngayNhapVal, hanSuDungVal);
        if (loiNgay != null)
        {
            TempData["ThongBao"] = loiNgay;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue && maSanPham.Value > 0 ? new { id = maSanPham } : null);
        }

        SanPham sp;
        if (maSanPham.HasValue && maSanPham.Value > 0)
        {
            var spEdit = await Db.san_phams.Include(p => p.hinh_anhs)
                .FirstOrDefaultAsync(p => p.ma_san_pham == maSanPham.Value && danhMucIds.Contains(p.ma_danh_muc));
            if (spEdit == null) return NotFound();
            sp = spEdit;
            sp.ngay_cap_nhat = DateTime.Now;
            TempData["ThongBao"] = "Đã cập nhật thông tin sản phẩm cung cấp.";
        }
        else
        {
            sp = new SanPham
            {
                ngay_tao = DateTime.Now,
                ngay_nhap = DateTime.Today,
                trang_thai = TrangThaiSanPham.DangBan
            };
            Db.san_phams.Add(sp);
            TempData["ThongBao"] = "Đã đăng sản phẩm mới.";
        }

        sp.ma_danh_muc = maDanhMuc;
        sp.ten_san_pham = tenSanPham.Trim();
        sp.mo_ta = moTa;
        sp.cach_bao_quan = cachBaoQuan;
        sp.don_vi_tinh = donViTinh.Trim();
        sp.gia_ban = giaBan;
        sp.ngay_nhap = ngayNhapVal ?? sp.ngay_nhap;
        sp.han_su_dung = hanSuDungVal;
        sp.la_huu_co = string.IsNullOrWhiteSpace(laHuuCo) ? sp.la_huu_co : laHuuCo == "co";
        sp.trang_thai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;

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
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(KhoHang));
    }

    // ---------- Hồ sơ ----------
    public async Task<IActionResult> HoSo()
    {
        var ncc = await Db.nha_cung_caps.Include(n => n.nguoi_dung).FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();
        return View(ncc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatHoSo(string soDienThoai, string diaChi)
    {
        var ncc = await Db.nha_cung_caps.Include(n => n.nguoi_dung).FirstOrDefaultAsync(n => n.ma_nha_cung_cap == ma_ncc);
        if (ncc == null) return NotFound();

        // Loại hình cung cấp do quản trị viên thiết lập (mỗi NCC cố định một nhóm hàng),
        // nhà cung cấp chỉ cập nhật thông tin liên hệ.
        ncc.nguoi_dung.so_dien_thoai = soDienThoai?.Trim();
        ncc.nguoi_dung.dia_chi = diaChi?.Trim();
        ncc.nguoi_dung.ngay_cap_nhat = DateTime.Now;

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật thông tin liên hệ.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(HoSo));
    }
}
