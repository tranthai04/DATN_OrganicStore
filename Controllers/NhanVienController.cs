using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>
/// Khu làm việc của nhân viên cửa hàng: cửa hàng trưởng / nhân viên bán hàng / nhân viên kho.
/// Mọi dữ liệu đều giới hạn theo cửa hàng của nhân viên đang đăng nhập.
/// </summary>
public class NhanVienController : BaseController
{
    public NhanVienController(AppDbContext db) : base(db) { }

    /// <summary>Khu làm việc của nhân viên: bắt buộc tài khoản Admin hoặc nhân viên.</summary>
    protected override bool khu_vuc_noi_bo => true;

    private int ma_cua_hang => User.MaCuaHang() ?? 0;

    private async Task<NhanVien?> NhanVienCuaToi()
        => await Db.nhan_viens.Include(n => n.nguoi_dung).Include(n => n.cua_hang)
            .FirstOrDefaultAsync(n => n.ma_nhan_vien == User.MaNguoiDung()
                                   && n.trang_thai == TrangThaiNhanVien.DangLam);

    // ---------- Dashboard ----------
    // Gõ thẳng /NhanVien cũng vào được trang tổng quan (route mặc định gọi action Index)
    [Authorize] // Chỉ yêu cầu đăng nhập, không kiểm tra role cụ thể (vì hệ thống role đang được điều chỉnh)
    public IActionResult Index() => RedirectToAction(nameof(TrangChu));

    public async Task<IActionResult> TrangChu()
    {
        var nv = await NhanVienCuaToi();
        if (nv == null) return NotFound();

        var homNay = DateTime.Today;
        var dons = Db.don_hangs.Where(d => d.ma_cua_hang == ma_cua_hang);
        if (User.IsInRole(VaiTroNguoiDung.CuaHangTruong) || User.IsInRole(VaiTroNguoiDung.NhanVienBanHang))
        {
            ViewBag.Tuan = await dons.DoanhThuTuan();
            ViewBag.DemDon = await dons.Where(d => d.ngay_dat >= homNay).DemTrangThai();
        }
        ViewBag.CuaHang = nv.cua_hang;
        ViewBag.SoDonCho = await dons.CountAsync(d => d.trang_thai == TrangThaiDonHang.ChoXuLy);
        ViewBag.SoDonDangGiao = await dons.CountAsync(d => d.trang_thai == TrangThaiDonHang.DangGiao);
        ViewBag.DonHomNay = await dons.CountAsync(d => d.ngay_dat >= homNay);
        // Doanh thu hôm nay: chỉ tính đơn đã thanh toán và không bị hủy
        ViewBag.DoanhThuHomNay = await dons.Where(d => d.ngay_dat >= homNay
                                              && d.trang_thai != TrangThaiDonHang.DaHuy
                                              && d.thanh_toan != null
                                              && d.thanh_toan.trang_thai == TrangThaiThanhToan.ThanhCong)
                                           .SumAsync(d => (decimal?)d.tong_tien) ?? 0;
        ViewBag.ThanhToanCho = await Db.thanh_toans.Include(t => t.don_hang)
            .Where(t => t.don_hang!.ma_cua_hang == ma_cua_hang && t.trang_thai == TrangThaiThanhToan.ChoXacNhan).CountAsync();
        ViewBag.PhieuNhapChoNhan = await Db.phieu_nhap_khos
            .Where(p => p.ma_cua_hang == ma_cua_hang && p.trang_thai == TrangThaiPhieuNhap.DaXacNhan).CountAsync();
        // Gồm cả sản phẩm đã hết hàng (tồn = 0) để nhân viên biết cần nhập thêm
        ViewBag.SapHetHang = await Db.ton_khos.Include(t => t.san_pham).ThenInclude(p => p.hinh_anhs)
            .Where(t => t.ma_cua_hang == ma_cua_hang && t.so_luong_ton <= 5)
            .OrderBy(t => t.so_luong_ton).ThenBy(t => t.san_pham.ten_san_pham)
            .Take(10).ToListAsync();
        ViewBag.DonMoi = await dons.OrderByDescending(d => d.ngay_dat).Take(6)
            .Include(d => d.nguoi_dung).Include(d => d.thanh_toan).ToListAsync();
        return View(nv);
    }

    // ---------- Hồ sơ cá nhân ----------
    /// <summary>Hồ sơ của chính nhân viên đang đăng nhập (xem thông tin công việc + tự cập nhật liên hệ, ảnh đại diện).</summary>
    [Authorize]
    public async Task<IActionResult> HoSo()
    {
        var nv = await NhanVienCuaToi();
        if (nv == null) return NotFound();

        ViewBag.NhanVien = nv;
        ViewBag.AnhDaiDien = nv.nguoi_dung.anh_dai_dien;
        ViewBag.CoTheXoaHoSo = true;
        ViewBag.Email = nv.nguoi_dung.email;
        ViewBag.MaNhanVien = HienThi.MaNhanVien(nv.ma_nhan_vien);
        ViewBag.MaNguoiDung = HienThi.MaNguoiDung(nv.nguoi_dung.ma_nguoi_dung);
        ViewBag.TenVaiTro = HienThi.NhanVaiTro(nv.nguoi_dung.vai_tro);
        ViewBag.NgayThamGia = nv.nguoi_dung.ngay_tao;
        ViewBag.SoDonCuaHang = await Db.don_hangs.CountAsync(d => d.ma_cua_hang == nv.ma_cua_hang);
        ViewBag.SoPhieuNhapCuaHang = await Db.phieu_nhap_khos.CountAsync(p => p.ma_cua_hang == nv.ma_cua_hang);
        var moc = nv.ngay_vao_lam ?? nv.nguoi_dung.ngay_tao;
        ViewBag.SoNgayLamViec = Math.Max(1, (DateTime.Today - moc.Date).Days + 1);

        return View(new FormHoSo
        {
            ho_ten = nv.nguoi_dung.ho_ten,
            so_dien_thoai = nv.nguoi_dung.so_dien_thoai,
            dia_chi = nv.nguoi_dung.dia_chi,
            ngay_sinh = nv.nguoi_dung.ngay_sinh.HasValue
                ? DateOnly.FromDateTime(nv.nguoi_dung.ngay_sinh.Value)
                : null
        });
    }

    // ---------- Quản lý đơn hàng ----------
    /// <summary>Chỉ cửa hàng trưởng và nhân viên bán hàng được đổi trạng thái / xác nhận thanh toán đơn.</summary>
    private const string VaiTroXuLyDon = VaiTroNguoiDung.CuaHangTruong + "," + VaiTroNguoiDung.NhanVienBanHang;

    /// <summary>Người được xác nhận nhận hàng nhập kho: cửa hàng trưởng / nhân viên kho.</summary>
    private const string VaiTroNhapKho = VaiTroNguoiDung.CuaHangTruong + "," + VaiTroNguoiDung.NhanVienKho;

    [Authorize(Roles = VaiTroXuLyDon)]
    public async Task<IActionResult> DonHang(string? tt, int trang = 1, string? tim = null, DateTime? ngay = null)
    {
        const int SO_DONG = 10;
        var q = Db.don_hangs.AsNoTracking().AsSplitQuery().Include(d => d.nguoi_dung).Include(d => d.thanh_toan)
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(p => p.hinh_anhs)
            .Where(d => d.ma_cua_hang == ma_cua_hang);
        q = q.LocDon(tim, ngay);
        ViewBag.DemDon = await q.DemTrangThai();
        if (!string.IsNullOrEmpty(tt)) q = q.Where(d => d.trang_thai == tt);
        var soTrang = Math.Max(1, (int)Math.Ceiling(await q.CountAsync() / (double)SO_DONG));
        trang = Math.Clamp(trang, 1, soTrang);
        ViewBag.Dons = await q.OrderByDescending(d => d.ngay_dat).Skip((trang - 1) * SO_DONG).Take(SO_DONG).ToListAsync();
        ViewBag.Trang = trang; ViewBag.SoTrang = soTrang; ViewBag.Tt = tt;
        return View();
    }

    [Authorize(Roles = VaiTroXuLyDon)]
    public async Task<IActionResult> DonHangChiTiet(int id)
    {
        var don = await Db.don_hangs
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(p => p.hinh_anhs)
            .Include(d => d.dia_chi).Include(d => d.thanh_toan).ThenInclude(t => t!.nguoi_xac_nhan)
            .Include(d => d.nguoi_dung).Include(d => d.cua_hang)
            .FirstOrDefaultAsync(d => d.ma_don_hang == id && d.ma_cua_hang == ma_cua_hang);
        if (don == null) return NotFound();
        return View(don);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroXuLyDon)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThai(int id, string trangThaiMoi)
    {
        // Chỉ được xử lý đơn thuộc cửa hàng mình phụ trách
        if (!await Db.don_hangs.AnyAsync(d => d.ma_don_hang == id && d.ma_cua_hang == ma_cua_hang)) return NotFound();

        var loi = await DonHangService.DoiTrangThai(Db, id, trangThaiMoi, User.MaNguoiDung());
        TempData["ThongBao"] = loi.Length == 0 ? "Đã cập nhật trạng thái đơn hàng." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DonHangChiTiet), new { id });
    }

    [HttpPost]
    [Authorize(Roles = VaiTroXuLyDon)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanThanhToan(int id)
    {
        if (!await Db.don_hangs.AnyAsync(d => d.ma_don_hang == id && d.ma_cua_hang == ma_cua_hang)) return NotFound();

        var loi = await DonHangService.XacNhanThanhToan(Db, id, User.MaNguoiDung()!.Value);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã xác nhận thanh toán." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DonHangChiTiet), new { id });
    }

    // ---------- Bán tại quầy (khách vãng lai) ----------
    [Authorize(Roles = VaiTroXuLyDon)]
    public async Task<IActionResult> BanTaiQuay()
    {
        // Lấy cả sản phẩm hết hàng (tồn = 0) để hiển thị mờ, không cho chọn;
        // bỏ qua sản phẩm đã hết hạn sử dụng vì không được bán.
        var homNay = DateTime.Today;
        ViewBag.TonKhos = await Db.ton_khos.Include(t => t.san_pham).ThenInclude(p => p.hinh_anhs)
            .Where(t => t.ma_cua_hang == ma_cua_hang && t.san_pham.trang_thai == TrangThaiSanPham.DangBan
                     && (t.san_pham.han_su_dung == null || t.san_pham.han_su_dung >= homNay))
            .OrderBy(t => t.so_luong_ton <= 0).ThenBy(t => t.san_pham.ten_san_pham).ToListAsync();
        ViewBag.CuaHang = await Db.cua_hangs.FindAsync(ma_cua_hang);
        return View();
    }

    [HttpPost]
    [Authorize(Roles = VaiTroXuLyDon)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BanTaiQuay(Dictionary<int, int>? soLuong)
    {
        // Form gửi số lượng theo từng sản phẩm (soLuong[ma_san_pham]) → không lệch dòng khi thiếu ô
        var mons = (soLuong ?? new Dictionary<int, int>())
            .Where(kv => kv.Key > 0 && kv.Value > 0)
            .Select(kv => (kv.Key, kv.Value))
            .ToList();

        var (don, loi) = await DonHangService.BanTaiQuay(Db, ma_cua_hang, mons, User.MaNguoiDung()!.Value);
        if (don == null)
        {
            TempData["ThongBao"] = loi;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(BanTaiQuay));
        }
        TempData["ThongBao"] = $"Đã bán xong — đơn {HienThi.MaDonHang(don.ma_don_hang)}, tổng {don.tong_tien:N0}₫.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DonHangChiTiet), new { id = don.ma_don_hang });
    }

    // ---------- Tồn kho ----------
    public async Task<IActionResult> TonKho(string? q, int? dm, string? tinhTrang)
    {
        var query = Db.ton_khos.AsNoTracking()
            .Include(t => t.san_pham).ThenInclude(p => p.hinh_anhs)
            .Include(t => t.san_pham).ThenInclude(p => p.danh_muc)
            .Where(t => t.ma_cua_hang == ma_cua_hang);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var tuKhoa = q.Trim();
            var phanMa = tuKhoa.StartsWith("SP", StringComparison.OrdinalIgnoreCase) ? tuKhoa[2..] : tuKhoa;
            if (int.TryParse(phanMa, out var maSanPham))
                query = query.Where(t => t.san_pham.ten_san_pham.Contains(tuKhoa) || t.ma_san_pham == maSanPham);
            else
                query = query.Where(t => t.san_pham.ten_san_pham.Contains(tuKhoa));
        }

        if (dm.HasValue && dm.Value > 0)
            query = query.Where(t => t.san_pham.ma_danh_muc == dm.Value);

        query = tinhTrang switch
        {
            "con_hang" => query.Where(t => t.so_luong_ton > 5),
            "sap_het" => query.Where(t => t.so_luong_ton > 0 && t.so_luong_ton <= 5),
            "het_hang" => query.Where(t => t.so_luong_ton <= 0),
            _ => query
        };

        ViewBag.TonKhos = await query.OrderBy(t => t.san_pham.ten_san_pham).ToListAsync();
        ViewBag.TonLonNhat = Math.Max(10, await Db.ton_khos
            .Where(t => t.ma_cua_hang == ma_cua_hang)
            .MaxAsync(t => (int?)t.so_luong_ton) ?? 0);
        ViewBag.DanhMucs = await Db.danh_muc_san_phams.AsNoTracking().OrderBy(d => d.ma_danh_muc).ToListAsync();
        ViewBag.TuKhoa = q;
        ViewBag.Dm = dm;
        ViewBag.TinhTrang = tinhTrang;
        return View();
    }

    // ---------- Quản lý nhân viên (cửa hàng trưởng) ----------
    /// <summary>Cửa hàng trưởng xem danh sách nhân viên thuộc cửa hàng mình phụ trách.</summary>
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> DanhSachNhanVien(string? q)
    {
        var query = Db.nhan_viens
            .Include(n => n.nguoi_dung)
            .Where(n => n.ma_cua_hang == ma_cua_hang);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var tuKhoa = q.Trim();
            query = query.Where(n => n.nguoi_dung.ho_ten.Contains(tuKhoa)
                                  || n.nguoi_dung.email.Contains(tuKhoa));
        }

        ViewBag.TuKhoa = q;
        return View(await query.OrderBy(n => n.nguoi_dung.ho_ten).ToListAsync());
    }

    /// <summary>Cửa hàng trưởng mở form cập nhật thông tin một nhân viên thuộc cửa hàng mình.</summary>
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> SuaNhanVien(int id)
    {
        var nv = await Db.nhan_viens.Include(n => n.nguoi_dung).Include(n => n.cua_hang)
            .FirstOrDefaultAsync(n => n.ma_nhan_vien == id && n.ma_cua_hang == ma_cua_hang);
        if (nv == null) return NotFound();
        if (XoaHoSoService.LaDaXoa(nv.nguoi_dung))
        {
            TempData["ThongBao"] = "Hồ sơ nhân viên này đã bị xóa, không thể chỉnh sửa.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(DanhSachNhanVien));
        }
        return View(nv);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatNhanVien(int id, string hoTen, string? soDienThoai, string? diaChi,
        DateTime? ngaySinh, string? chucVu, string? cccd, string? trangThai)
    {
        var nv = await Db.nhan_viens.Include(n => n.nguoi_dung)
            .FirstOrDefaultAsync(n => n.ma_nhan_vien == id && n.ma_cua_hang == ma_cua_hang);
        if (nv == null) return NotFound();
        if (XoaHoSoService.LaDaXoa(nv.nguoi_dung))
        {
            TempData["ThongBao"] = "Hồ sơ nhân viên này đã bị xóa, không thể chỉnh sửa.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(DanhSachNhanVien));
        }

        if (string.IsNullOrWhiteSpace(hoTen))
        {
            TempData["ThongBao"] = "Vui lòng nhập họ tên nhân viên.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SuaNhanVien), new { id });
        }

        nv.nguoi_dung.ho_ten = hoTen.Trim();
        nv.nguoi_dung.so_dien_thoai = string.IsNullOrWhiteSpace(soDienThoai) ? null : soDienThoai.Trim();
        nv.nguoi_dung.dia_chi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        nv.nguoi_dung.ngay_sinh = ngaySinh;
        nv.nguoi_dung.ngay_cap_nhat = DateTime.Now;

        nv.chuc_vu = string.IsNullOrWhiteSpace(chucVu) ? null : chucVu.Trim();
        nv.cccd = string.IsNullOrWhiteSpace(cccd) ? null : cccd.Trim();
        var trangThaiCu = nv.trang_thai;
        nv.trang_thai = trangThai == TrangThaiNhanVien.NghieViec
            ? TrangThaiNhanVien.NghieViec
            : TrangThaiNhanVien.DangLam;

        // Nghỉ việc thì khóa luôn tài khoản đăng nhập; cho làm lại thì mở khóa nếu trước đó bị khóa do nghỉ việc.
        if (nv.trang_thai == TrangThaiNhanVien.NghieViec)
            nv.nguoi_dung.trang_thai = TrangThaiTaiKhoan.BiKhoa;
        else if (trangThaiCu == TrangThaiNhanVien.NghieViec
                 && nv.nguoi_dung.trang_thai == TrangThaiTaiKhoan.BiKhoa)
            nv.nguoi_dung.trang_thai = TrangThaiTaiKhoan.HoatDong;

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã cập nhật thông tin nhân viên {HienThi.MaNhanVien(nv.ma_nhan_vien)} — {nv.nguoi_dung.ho_ten}.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DanhSachNhanVien));
    }

    // ---------- Báo cáo doanh thu của cửa hàng (cửa hàng trưởng) ----------
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> BaoCaoDoanhThu(DateTime? tuNgay, DateTime? denNgay)
    {
        var den = (denNgay ?? DateTime.Today).Date;
        var tu = (tuNgay ?? den.AddDays(-6)).Date;
        if (tu > den) (tu, den) = (den, tu);
        var denSau = den.AddDays(1);
        var soNgay = (den - tu).Days + 1;

        var donTrongKy = Db.don_hangs
            .Where(d => d.ma_cua_hang == ma_cua_hang && d.ngay_dat >= tu && d.ngay_dat < denSau);

        var tenCuaHang = await Db.cua_hangs.Where(c => c.ma_cua_hang == ma_cua_hang)
            .Select(c => c.ten_cua_hang).FirstOrDefaultAsync();
        ViewBag.TuNgay = tu;
        ViewBag.DenNgay = den;
        ViewBag.SoNgay = soNgay;
        ViewBag.TenCuaHang = tenCuaHang;
        ViewBag.PhuDe = $"{tenCuaHang} / Doanh thu từ các đơn đã thanh toán";
        ViewBag.TongDon = await donTrongKy.CountAsync();
        ViewBag.DonHuy = await donTrongKy.CountAsync(d => d.trang_thai == TrangThaiDonHang.DaHuy);
        ViewBag.DonHoanThanh = await donTrongKy.CountAsync(d => d.trang_thai == TrangThaiDonHang.DaGiao);

        // Doanh thu chỉ ghi nhận trên đơn đã thanh toán và không bị hủy.
        var donHople = donTrongKy.Where(d => d.trang_thai != TrangThaiDonHang.DaHuy
            && d.thanh_toan != null && d.thanh_toan.trang_thai == TrangThaiThanhToan.ThanhCong);
        ViewBag.SoDonHople = await donHople.CountAsync();
        ViewBag.TongDoanhThu = await donHople.SumAsync(d => (decimal?)d.tong_tien) ?? 0;

        var dsDon = await donHople
            .Select(d => new { d.ngay_dat, d.tong_tien })
            .ToListAsync();
        var doanhThuTheoNgay = dsDon
            .GroupBy(d => d.ngay_dat.Date)
            .ToDictionary(
                g => g.Key,
                g => new { so_don = g.Count(), doanh_thu = g.Sum(x => x.tong_tien) });
        ViewBag.TheoNgay = Enumerable.Range(0, soNgay)
            .Select(i =>
            {
                var ngay = tu.AddDays(i);
                if (doanhThuTheoNgay.TryGetValue(ngay, out var gt))
                    return new { ngay, gt.so_don, gt.doanh_thu };
                return new { ngay, so_don = 0, doanh_thu = 0m };
            })
            .ToList();
        ViewBag.MaxDoanhThuNgay = doanhThuTheoNgay.Count == 0
            ? 0m
            : doanhThuTheoNgay.Values.Max(x => x.doanh_thu);

        var dsChiTiet = await Db.chi_tiet_don_hangs
            .Where(c => c.don_hang.ma_cua_hang == ma_cua_hang
                     && c.don_hang.trang_thai != TrangThaiDonHang.DaHuy
                     && c.don_hang.thanh_toan != null
                     && c.don_hang.thanh_toan.trang_thai == TrangThaiThanhToan.ThanhCong
                     && c.don_hang.ngay_dat >= tu && c.don_hang.ngay_dat < denSau)
            .Select(c => new { c.ma_san_pham, c.san_pham.ten_san_pham, c.san_pham.don_vi_tinh, c.so_luong, c.don_gia })
            .ToListAsync();
        var maSanPhamTrongKy = dsChiTiet.Select(c => c.ma_san_pham).Distinct().ToList();
        var dsAnhSanPham = await Db.hinh_anh_san_phams.AsNoTracking()
            .Where(h => maSanPhamTrongKy.Contains(h.ma_san_pham))
            .OrderBy(h => h.ma_hinh_anh)
            .Select(h => new { h.ma_san_pham, h.duong_dan_hinh_anh })
            .ToListAsync();
        var anhTheoSanPham = dsAnhSanPham
            .GroupBy(h => h.ma_san_pham)
            .ToDictionary(g => g.Key, g => g.First().duong_dan_hinh_anh);
        ViewBag.TopSanPham = dsChiTiet
            .GroupBy(c => new { c.ma_san_pham, c.ten_san_pham, c.don_vi_tinh })
            .Select(g => new
            {
                g.Key.ma_san_pham,
                g.Key.ten_san_pham,
                g.Key.don_vi_tinh,
                hinh_anh = anhTheoSanPham.TryGetValue(g.Key.ma_san_pham, out var anh)
                    ? anh
                    : "/images/sample-image.jpg",
                so_luong = g.Sum(x => x.so_luong),
                doanh_thu = g.Sum(x => x.so_luong * x.don_gia)
            })
            .OrderByDescending(x => x.so_luong)
            .Take(10)
            .ToList();

        return View();
    }

    // ---------- Đăng tin (nhân viên bán hàng / cửa hàng trưởng) ----------
    /// <summary>Form đăng tin và danh sách tin nhân viên này đã đăng.</summary>
    [Authorize(Roles = VaiTroXuLyDon)]
    public async Task<IActionResult> DangTin()
    {
        await NapTinCuaToi();
        return View();
    }

    [Authorize(Roles = VaiTroXuLyDon)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangTin(string tieuDe, string? chuyenMuc, string? danhSachHinh, string? moTa, string noiDung)
    {
        if (string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
        {
            TempData["ThongBao"] = "Vui lòng nhập tiêu đề và nội dung tin.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DangTin));
        }

        // Nhiều ảnh: mỗi dòng một đường dẫn (ảnh đầu tiên làm ảnh đại diện), tối đa 20 ảnh.
        var dsHinh = (danhSachHinh ?? string.Empty)
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(20)
            .ToList();
        if (dsHinh.Count == 0) dsHinh.Add("/images/post-thumbnail-1.jpg");

        var tinMoi = new BaiViet
        {
            ma_nguoi_dung = User.MaNguoiDung() ?? 0,
            tieu_de = tieuDe.Trim(),
            chuyen_muc = string.IsNullOrWhiteSpace(chuyenMuc) ? "Tin tức" : chuyenMuc.Trim(),
            hinh_anh = string.Join("\n", dsHinh),
            mo_ta = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
            noi_dung = noiDung.Trim(),
            trang_thai = TrangThaiBaiViet.HienThi,
            ngay_tao = DateTime.Now
        };
        Db.bai_viets.Add(tinMoi);
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã đăng tin {HienThi.MaBaiViet(tinMoi.ma_bai_viet)} — “{tinMoi.tieu_de}” thành công.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DangTin));
    }

    private async Task NapTinCuaToi()
    {
        var ma = User.MaNguoiDung() ?? 0;
        ViewBag.TinCuaToi = await Db.bai_viets
            .Where(x => x.ma_nguoi_dung == ma)
            .OrderByDescending(x => x.ngay_tao)
            .Take(20)
            .ToListAsync();
    }

    /// <summary>Gỡ tin — chỉ gỡ được tin do chính nhân viên này đăng.</summary>
    [Authorize(Roles = VaiTroXuLyDon)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaTin(int id)
    {
        var ma = User.MaNguoiDung() ?? 0;
        var tin = await Db.bai_viets.FirstOrDefaultAsync(x => x.ma_bai_viet == id && x.ma_nguoi_dung == ma);
        if (tin == null)
        {
            TempData["ThongBao"] = "Không tìm thấy tin cần gỡ.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DangTin));
        }

        Db.bai_viets.Remove(tin);
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã gỡ tin {HienThi.MaBaiViet(tin.ma_bai_viet)} — “{tin.tieu_de}”.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DangTin));
    }

    // ---------- Phiếu nhập kho ----------
    public async Task<IActionResult> PhieuNhap(string? tt)
    {
        var q = Db.phieu_nhap_khos
            .Include(p => p.cua_hang)
            .Include(p => p.nha_cung_cap).Include(p => p.nhan_vien_tao).ThenInclude(n => n.nguoi_dung)
            .Include(p => p.nhan_vien_kho).ThenInclude(n => n!.nguoi_dung)
            .Where(p => p.ma_cua_hang == ma_cua_hang);
        if (!string.IsNullOrEmpty(tt)) q = q.Where(p => p.trang_thai == tt);
        ViewBag.Phieus = await q.OrderByDescending(p => p.ngay_tao).ToListAsync();
        ViewBag.Tt = tt;
        return View();
    }

    /// <summary>Xem chi tiết một phiếu nhập của cửa hàng mình.</summary>
    public async Task<IActionResult> XemPhieu(int id)
    {
        var phieu = await Db.phieu_nhap_khos
            .Include(p => p.cua_hang).Include(p => p.nha_cung_cap)
            .Include(p => p.nhan_vien_tao).ThenInclude(n => n.nguoi_dung)
            .Include(p => p.nhan_vien_kho).ThenInclude(n => n!.nguoi_dung)
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(s => s.hinh_anhs)
            .FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_cua_hang == ma_cua_hang);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    /// <summary>Nhân viên kho / cửa hàng trưởng xác nhận đã nhận hàng: điền số thực nhận và cộng tồn kho của cửa hàng.</summary>
    [HttpPost]
    [Authorize(Roles = VaiTroNhapKho)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NhanHang(int id, Dictionary<int, int>? soLuongThucNhan)
    {
        var thuocCuaHang = await Db.phieu_nhap_khos.AsNoTracking()
            .AnyAsync(p => p.ma_phieu_nhap == id && p.ma_cua_hang == ma_cua_hang);
        if (!thuocCuaHang) return NotFound();

        // Form gửi số thực nhận theo từng sản phẩm (soLuongThucNhan[ma_san_pham]); thiếu dòng nào sẽ báo lỗi ở service.
        var loi = await PhieuNhapService.KhoXacNhanNhap(
            Db, id, User.MaNguoiDung()!.Value,
            soLuongThucNhan ?? new Dictionary<int, int>(), ma_cua_hang);
        TempData["ThongBao"] = loi.Length == 0 ? $"Đã nhập kho theo phiếu {HienThi.MaPhieuNhap(id)}. Tồn kho đã được cộng thêm." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(XemPhieu), new { id });
    }

    [HttpGet]
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> TaoPhieuNhap()
    {
        NapDuLieuTaoPhieu();
        return View();
    }

    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoPhieuNhap(int maNhaCungCap, DateTime? ngayNhanDuKien, string? ghiChu,
        List<DongNhapHang>? dongNhap)
    {
        // Ngày nhận dự kiến phải sau ngày hiện tại ít nhất 1 ngày (từ ngày mai trở đi).
        if (!ngayNhanDuKien.HasValue || ngayNhanDuKien.Value.Date < DateTime.Today.AddDays(1))
        {
            TempData["ThongBao"] = "Ngày nhận dự kiến phải từ ngày mai trở đi (sau ngày hiện tại ít nhất 1 ngày).";
            TempData["Loai"] = "danger";
            NapDuLieuTaoPhieu();
            return View();
        }

        var items = new List<(int, int, decimal)>();
        var thieuDonGia = 0;
        foreach (var d in dongNhap ?? new())
        {
            if (d.ma_san_pham <= 0 || d.so_luong <= 0) continue;
            if (d.don_gia <= 0) thieuDonGia++;
            else items.Add((d.ma_san_pham, d.so_luong, d.don_gia));
        }

        if (maNhaCungCap <= 0 || (items.Count == 0 && thieuDonGia == 0))
        {
            TempData["ThongBao"] = "Vui lòng chọn nhà cung cấp và nhập số lượng, đơn giá nhập cho ít nhất một sản phẩm.";
            TempData["Loai"] = "danger";
            NapDuLieuTaoPhieu();
            return View();
        }
        if (thieuDonGia > 0)
        {
            TempData["ThongBao"] = $"Có {thieuDonGia} sản phẩm đã nhập số lượng nhưng chưa nhập đơn giá nhập.";
            TempData["Loai"] = "danger";
            NapDuLieuTaoPhieu();
            return View();
        }

        // Nhà cung cấp phải tồn tại và đang hợp tác (dropdown chỉ là gợi ý, vẫn phải kiểm tra khi POST trực tiếp)
        var ncc = await Db.nha_cung_caps
            .Where(n => n.ma_nha_cung_cap == maNhaCungCap)
            .Select(n => new { n.trang_thai, n.loai_nha_cung_cap })
            .FirstOrDefaultAsync();
        if (ncc == null || ncc.trang_thai != TrangThaiNhaCungCap.DangHopTac)
        {
            TempData["ThongBao"] = "Nhà cung cấp không tồn tại hoặc đã tạm ngừng hợp tác.";
            TempData["Loai"] = "danger";
            NapDuLieuTaoPhieu();
            return View();
        }

        // Sản phẩm phải tồn tại và không được trùng dòng
        var maSanPhamNhap = items.Select(x => x.Item1).ToList();
        if (maSanPhamNhap.Count != maSanPhamNhap.Distinct().Count())
        {
            TempData["ThongBao"] = "Một sản phẩm chỉ được nhập ở một dòng trong phiếu.";
            TempData["Loai"] = "danger";
            NapDuLieuTaoPhieu();
            return View();
        }
        var soSanPhamHopLe = await Db.san_phams.CountAsync(p => maSanPhamNhap.Contains(p.ma_san_pham));
        if (soSanPhamHopLe != maSanPhamNhap.Distinct().Count())
        {
            TempData["ThongBao"] = "Có sản phẩm không tồn tại trong hệ thống.";
            TempData["Loai"] = "danger";
            NapDuLieuTaoPhieu();
            return View();
        }

        // Chỉ cho nhập sản phẩm thuộc nhóm hàng của loại hình NCC (NCC chưa xác định loại thì bỏ qua kiểm tra)
        var loaiNcc = ncc.loai_nha_cung_cap;
        var danhMucCuaNcc = LoaiNhaCungCap.DanhMucIds(loaiNcc).ToList();
        if (danhMucCuaNcc.Count > 0)
        {
            var sanPhamNgoaiLoai = await Db.san_phams
                .Where(p => maSanPhamNhap.Contains(p.ma_san_pham) && !danhMucCuaNcc.Contains(p.ma_danh_muc))
                .Select(p => new { p.ma_san_pham, p.ten_san_pham })
                .ToListAsync();
            if (sanPhamNgoaiLoai.Count > 0)
            {
                TempData["ThongBao"] = $"Nhà cung cấp {HienThi.MaNhaCungCap(maNhaCungCap)} không cung cấp các sản phẩm: "
                    + string.Join(", ", sanPhamNgoaiLoai.Select(p => $"{HienThi.MaSanPham(p.ma_san_pham)} {p.ten_san_pham}")) + ".";
                TempData["Loai"] = "danger";
                NapDuLieuTaoPhieu();
                return View();
            }
        }

        var phieu = await PhieuNhapService.TaoPhieu(Db, ma_cua_hang, maNhaCungCap, User.MaNguoiDung()!.Value,
            ngayNhanDuKien, ghiChu, items);
        TempData["ThongBao"] = $"Đã tạo phiếu nhập {HienThi.MaPhieuNhap(phieu.ma_phieu_nhap)} và gửi cho nhà cung cấp duyệt.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(PhieuNhap));
    }

    private void NapDuLieuTaoPhieu()
    {
        var nhaCungCaps = Db.nha_cung_caps.Where(n => n.trang_thai == TrangThaiNhaCungCap.DangHopTac)
            .OrderBy(n => n.ten_nha_cung_cap).ToList();
        ViewBag.NhaCungCaps = nhaCungCaps;
        ViewBag.NccDanhMuc = nhaCungCaps.ToDictionary(
            n => n.ma_nha_cung_cap,
            n => LoaiNhaCungCap.DanhMucIds(n.loai_nha_cung_cap));

        // Đơn giá nhập điền tự động: lấy theo lần nhập gần nhất của sản phẩm,
        // sản phẩm chưa từng nhập thì lấy theo giá bán
        var daNhap = Db.chi_tiet_phieu_nhaps
            .Where(c => c.phieu_nhap.trang_thai != TrangThaiPhieuNhap.DaHuy && c.phieu_nhap.trang_thai != TrangThaiPhieuNhap.BiTuChoi)
            .Select(c => new { c.ma_phieu_nhap, c.ma_san_pham, c.don_gia_nhap })
            .ToList();
        ViewBag.SanPhams = Db.san_phams.Include(p => p.danh_muc).Include(p => p.hinh_anhs).OrderBy(p => p.ten_san_pham).ToList()
            .Select(p => new
            {
                p.ma_san_pham, p.ten_san_pham, p.don_vi_tinh, p.ma_danh_muc, p.hinh_chinh,
                ten_danh_muc = p.danh_muc.ten_danh_muc,
                don_gia_nhap = daNhap.Where(c => c.ma_san_pham == p.ma_san_pham)
                    .OrderByDescending(c => c.ma_phieu_nhap)
                    .Select(c => (decimal?)c.don_gia_nhap)
                    .FirstOrDefault() ?? p.gia_ban
            })
            .ToList();
    }

    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyPhieu(int id)
    {
        var phieu = await Db.phieu_nhap_khos.AsNoTracking().FirstOrDefaultAsync(p => p.ma_phieu_nhap == id && p.ma_cua_hang == ma_cua_hang);
        if (phieu == null) return NotFound();
        var loi = await PhieuNhapService.Huy(Db, id, User.MaNguoiDung()!.Value);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã hủy phiếu nhập." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(PhieuNhap));
    }

    // ---------- Xem sản phẩm (nhân viên bán hàng) ----------
    /// <summary>Danh sách sản phẩm kèm tồn kho tại cửa hàng của nhân viên.</summary>
    [Authorize]
    public async Task<IActionResult> SanPham(string? q, int? dm)
    {
        var query = Db.san_phams
            .Include(p => p.danh_muc)
            .Include(p => p.hinh_anhs)
            .Include(p => p.ton_khos.Where(t => t.ma_cua_hang == ma_cua_hang))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.ten_san_pham.Contains(q.Trim()));
        if (dm.HasValue && dm.Value > 0)
            query = query.Where(p => p.ma_danh_muc == dm.Value);

        ViewBag.SanPhams = await query.OrderBy(p => p.ten_san_pham).ToListAsync();
        ViewBag.DanhMucs = await Db.danh_muc_san_phams.OrderBy(d => d.ten_danh_muc).ToListAsync();
        ViewBag.TuKhoa = q;
        ViewBag.Dm = dm;
        return View();
    }

    /// <summary>Chi tiết một sản phẩm: thông tin, tồn kho tại cửa hàng và đánh giá của khách.</summary>
    [Authorize]
    public async Task<IActionResult> SanPhamChiTiet(int id)
    {
        var sp = await Db.san_phams
            .Include(p => p.danh_muc)
            .Include(p => p.hinh_anhs)
            .Include(p => p.ton_khos.Where(t => t.ma_cua_hang == ma_cua_hang))
            .Include(p => p.danh_gias).ThenInclude(g => g.nguoi_dung)
            .FirstOrDefaultAsync(p => p.ma_san_pham == id);
        if (sp == null) return NotFound();

        ViewBag.TonKho = sp.ton_khos.FirstOrDefault()?.so_luong_ton ?? 0;
        ViewBag.DanhGias = sp.danh_gias.OrderByDescending(g => g.ngay_danh_gia).Take(20).ToList();
        return View(sp);
    }

    // ---------- Đánh giá sản phẩm ----------
    [Authorize(Roles = VaiTroXuLyDon)]
    public async Task<IActionResult> DanhGia()
    {
        var maCh = ma_cua_hang;
        // Các cặp (khách, sản phẩm) đã nhận hàng tại cửa hàng này.
        var capDaNhan = await Db.chi_tiet_don_hangs
            .Where(c => c.don_hang.ma_cua_hang == maCh && c.don_hang.trang_thai == TrangThaiDonHang.DaGiao)
            .Select(c => new { c.don_hang.ma_nguoi_dung, c.ma_san_pham })
            .Distinct()
            .ToListAsync();
        var tapDaNhan = capDaNhan.Select(x => (x.ma_nguoi_dung, x.ma_san_pham)).ToHashSet();

        var dsDanhGia = await Db.danh_gia_san_phams
            .Include(g => g.nguoi_dung).Include(g => g.san_pham).ThenInclude(p => p.hinh_anhs)
            .OrderByDescending(g => g.ngay_danh_gia).ToListAsync();
        ViewBag.DanhGias = dsDanhGia
            .Where(g => tapDaNhan.Contains((g.ma_nguoi_dung, g.ma_san_pham)))
            .Take(100)
            .ToList();
        return View();
    }

    [HttpPost]
    [Authorize(Roles = VaiTroXuLyDon)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TraLoiDanhGia(int id, string phanHoi)
    {
        var dg = await Db.danh_gia_san_phams.AsNoTracking()
            .Where(g => g.ma_danh_gia == id)
            .Select(g => new { g.ma_nguoi_dung, g.ma_san_pham })
            .FirstOrDefaultAsync();
        if (dg == null)
        {
            TempData["ThongBao"] = "Không tìm thấy đánh giá.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DanhGia));
        }

        // Chỉ được xem / phản hồi đánh giá gắn với đơn đã giao tại cửa hàng mình.
        var thuocCuaHang = await Db.don_hangs.AnyAsync(d => d.ma_cua_hang == ma_cua_hang
            && d.ma_nguoi_dung == dg.ma_nguoi_dung
            && d.trang_thai == TrangThaiDonHang.DaGiao
            && d.chi_tiets.Any(c => c.ma_san_pham == dg.ma_san_pham));
        if (!thuocCuaHang)
        {
            TempData["ThongBao"] = "Bạn chỉ được phản hồi đánh giá của khách đã nhận hàng tại cửa hàng mình.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DanhGia));
        }

        var loi = await DanhGiaService.TraLoi(Db, id, User.MaNguoiDung()!.Value, phanHoi);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã gửi phản hồi." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DanhGia));
    }
}
