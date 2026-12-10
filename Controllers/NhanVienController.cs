using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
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
    protected override bool KhuVucNoiBo => true;

    private int MaCuaHang => User.MaCuaHang() ?? 0;

    private async Task<NhanVien?> NhanVienCuaToi()
        => await Db.NhanViens.Include(n => n.NguoiDung).Include(n => n.CuaHang)
            .FirstOrDefaultAsync(n => n.MaNhanVien == User.MaNguoiDung());

    // ---------- Dashboard ----------
    // Gõ thẳng /NhanVien cũng vào được trang tổng quan (route mặc định gọi action Index)
    [Authorize] // Chỉ yêu cầu đăng nhập, không kiểm tra role cụ thể (vì hệ thống role đang được điều chỉnh)
    public IActionResult Index() => RedirectToAction(nameof(TrangChu));

    public async Task<IActionResult> TrangChu()
    {
        var nv = await NhanVienCuaToi();
        if (nv == null) return NotFound();

        var homNay = DateTime.Today;
        var dons = Db.DonHangs.Where(d => d.MaCuaHang == MaCuaHang);
        ViewBag.CuaHang = nv.CuaHang;
        ViewBag.SoDonCho = await dons.CountAsync(d => d.TrangThai == TrangThaiDonHang.ChoXuLy);
        ViewBag.SoDonDangGiao = await dons.CountAsync(d => d.TrangThai == TrangThaiDonHang.DangGiao);
        ViewBag.DonHomNay = await dons.CountAsync(d => d.NgayDat >= homNay);
        ViewBag.DoanhThuHomNay = await dons.Where(d => d.NgayDat >= homNay && d.TrangThai != TrangThaiDonHang.DaHuy)
                                           .SumAsync(d => (decimal?)d.TongTien) ?? 0;
        ViewBag.ThanhToanCho = await Db.ThanhToans.Include(t => t.DonHang)
            .Where(t => t.DonHang!.MaCuaHang == MaCuaHang && t.TrangThai == TrangThaiThanhToan.ChoXacNhan).CountAsync();
        ViewBag.PhieuNhapChoNhan = await Db.PhieuNhapKhos
            .Where(p => p.MaCuaHang == MaCuaHang && p.TrangThai == TrangThaiPhieuNhap.DaXacNhan).CountAsync();
        // Gồm cả sản phẩm đã hết hàng (tồn = 0) để nhân viên biết cần nhập thêm
        ViewBag.SapHetHang = await Db.TonKhos.Include(t => t.SanPham)
            .Where(t => t.MaCuaHang == MaCuaHang && t.SoLuongTon <= 5)
            .OrderBy(t => t.SoLuongTon).ThenBy(t => t.SanPham.TenSanPham)
            .Take(10).ToListAsync();
        ViewBag.DonMoi = await dons.OrderByDescending(d => d.NgayDat).Take(6)
            .Include(d => d.NguoiDung).Include(d => d.ThanhToan).ToListAsync();
        return View(nv);
    }

    // ---------- Quản lý đơn hàng ----------
    [Authorize]
    public async Task<IActionResult> DonHang(string? tt, int trang = 1)
    {
        const int SO_DONG = 10;
        var q = Db.DonHangs.Include(d => d.NguoiDung).Include(d => d.ThanhToan).Include(d => d.ChiTiets)
            .Where(d => d.MaCuaHang == MaCuaHang);
        if (!string.IsNullOrEmpty(tt)) q = q.Where(d => d.TrangThai == tt);
        var soTrang = Math.Max(1, (int)Math.Ceiling(await q.CountAsync() / (double)SO_DONG));
        trang = Math.Clamp(trang, 1, soTrang);
        ViewBag.Dons = await q.OrderByDescending(d => d.NgayDat).Skip((trang - 1) * SO_DONG).Take(SO_DONG).ToListAsync();
        ViewBag.Trang = trang; ViewBag.SoTrang = soTrang; ViewBag.Tt = tt;
        return View();
    }

    [Authorize]
    public async Task<IActionResult> DonHangChiTiet(int id)
    {
        var don = await Db.DonHangs
            .Include(d => d.ChiTiets).ThenInclude(c => c.SanPham)
            .Include(d => d.DiaChi).Include(d => d.ThanhToan).ThenInclude(t => t!.NguoiXacNhan)
            .Include(d => d.NguoiDung).Include(d => d.CuaHang)
            .FirstOrDefaultAsync(d => d.MaDonHang == id && d.MaCuaHang == MaCuaHang);
        if (don == null) return NotFound();
        return View(don);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThai(int id, string trangThaiMoi)
    {
        var loi = await DonHangService.DoiTrangThai(Db, id, trangThaiMoi);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã cập nhật trạng thái đơn hàng." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DonHangChiTiet), new { id });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanThanhToan(int id)
    {
        var loi = await DonHangService.XacNhanThanhToan(Db, id, User.MaNguoiDung()!.Value);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã xác nhận thanh toán." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DonHangChiTiet), new { id });
    }

    // ---------- Bán tại quầy (khách vãng lai) ----------
    [Authorize]
    public async Task<IActionResult> BanTaiQuay()
    {
        // Lấy cả sản phẩm hết hàng (tồn = 0) để hiển thị mờ, không cho chọn
        ViewBag.TonKhos = await Db.TonKhos.Include(t => t.SanPham)
            .Where(t => t.MaCuaHang == MaCuaHang && t.SanPham.TrangThai == TrangThaiSanPham.DangBan)
            .OrderBy(t => t.SoLuongTon <= 0).ThenBy(t => t.SanPham.TenSanPham).ToListAsync();
        ViewBag.CuaHang = await Db.CuaHangs.FindAsync(MaCuaHang);
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> BanTaiQuay(int[]? maSanPham, int[]? soLuong)
    {
        var mons = new List<(int, int)>();
        if (maSanPham != null && soLuong != null)
            for (int i = 0; i < maSanPham.Length && i < soLuong.Length; i++)
                if (maSanPham[i] > 0 && soLuong[i] > 0) mons.Add((maSanPham[i], soLuong[i]));

        var (don, loi) = await DonHangService.BanTaiQuay(Db, MaCuaHang, mons, User.MaNguoiDung()!.Value);
        if (don == null)
        {
            TempData["ThongBao"] = loi;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(BanTaiQuay));
        }
        TempData["ThongBao"] = $"Đã bán xong — đơn #{don.MaDonHang}, tổng {don.TongTien:N0}₫.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DonHangChiTiet), new { id = don.MaDonHang });
    }

    // ---------- Tồn kho ----------
    public async Task<IActionResult> TonKho(string? q)
    {
        var query = Db.TonKhos.Include(t => t.SanPham).Where(t => t.MaCuaHang == MaCuaHang);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(t => t.SanPham.TenSanPham.Contains(q.Trim()));
        ViewBag.TonKhos = await query.OrderBy(t => t.SanPham.TenSanPham).ToListAsync();
        ViewBag.TuKhoa = q;
        return View();
    }

    // ---------- Quản lý nhân viên (cửa hàng trưởng) ----------
    /// <summary>Cửa hàng trưởng xem danh sách nhân viên thuộc cửa hàng mình phụ trách.</summary>
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> DanhSachNhanVien(string? q)
    {
        var query = Db.NhanViens
            .Include(n => n.NguoiDung)
            .Where(n => n.MaCuaHang == MaCuaHang);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var tuKhoa = q.Trim();
            query = query.Where(n => n.NguoiDung.HoTen.Contains(tuKhoa)
                                  || n.NguoiDung.Email.Contains(tuKhoa));
        }

        ViewBag.TuKhoa = q;
        return View(await query.OrderBy(n => n.NguoiDung.HoTen).ToListAsync());
    }

    /// <summary>Cửa hàng trưởng mở form cập nhật thông tin một nhân viên thuộc cửa hàng mình.</summary>
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> SuaNhanVien(int id)
    {
        var nv = await Db.NhanViens.Include(n => n.NguoiDung).Include(n => n.CuaHang)
            .FirstOrDefaultAsync(n => n.MaNhanVien == id && n.MaCuaHang == MaCuaHang);
        if (nv == null) return NotFound();
        return View(nv);
    }

    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatNhanVien(int id, string hoTen, string? soDienThoai, string? diaChi,
        DateTime? ngaySinh, string? chucVu, string? cccd, string? trangThai)
    {
        var nv = await Db.NhanViens.Include(n => n.NguoiDung)
            .FirstOrDefaultAsync(n => n.MaNhanVien == id && n.MaCuaHang == MaCuaHang);
        if (nv == null) return NotFound();

        if (string.IsNullOrWhiteSpace(hoTen))
        {
            TempData["ThongBao"] = "Vui lòng nhập họ tên nhân viên.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SuaNhanVien), new { id });
        }

        nv.NguoiDung.HoTen = hoTen.Trim();
        nv.NguoiDung.SoDienThoai = string.IsNullOrWhiteSpace(soDienThoai) ? null : soDienThoai.Trim();
        nv.NguoiDung.DiaChi = string.IsNullOrWhiteSpace(diaChi) ? null : diaChi.Trim();
        nv.NguoiDung.NgaySinh = ngaySinh;
        nv.NguoiDung.NgayCapNhat = DateTime.Now;

        nv.ChucVu = string.IsNullOrWhiteSpace(chucVu) ? null : chucVu.Trim();
        nv.Cccd = string.IsNullOrWhiteSpace(cccd) ? null : cccd.Trim();
        nv.TrangThai = trangThai == TrangThaiNhanVien.NghieViec
            ? TrangThaiNhanVien.NghieViec
            : TrangThaiNhanVien.DangLam;

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã cập nhật thông tin nhân viên {nv.NguoiDung.HoTen}.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DanhSachNhanVien));
    }

    // ---------- Báo cáo doanh thu của cửa hàng (cửa hàng trưởng) ----------
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    public async Task<IActionResult> BaoCaoDoanhThu(DateTime? tuNgay, DateTime? denNgay)
    {
        var den = (denNgay ?? DateTime.Today).Date;
        var tu = (tuNgay ?? den.AddDays(-29)).Date;
        if (tu > den) (tu, den) = (den, tu);
        var denSau = den.AddDays(1);

        var donTrongKy = Db.DonHangs
            .Where(d => d.MaCuaHang == MaCuaHang && d.NgayDat >= tu && d.NgayDat < denSau);

        ViewBag.TuNgay = tu;
        ViewBag.DenNgay = den;
        ViewBag.TenCuaHang = await Db.CuaHangs.Where(c => c.MaCuaHang == MaCuaHang)
            .Select(c => c.TenCuaHang).FirstOrDefaultAsync();
        ViewBag.TongDon = await donTrongKy.CountAsync();
        ViewBag.DonHuy = await donTrongKy.CountAsync(d => d.TrangThai == TrangThaiDonHang.DaHuy);
        ViewBag.DonHoanThanh = await donTrongKy.CountAsync(d => d.TrangThai == TrangThaiDonHang.DaGiao);

        // Doanh thu chỉ tính đơn không bị hủy.
        var donHople = donTrongKy.Where(d => d.TrangThai != TrangThaiDonHang.DaHuy);
        ViewBag.SoDonHople = await donHople.CountAsync();
        ViewBag.TongDoanhThu = await donHople.SumAsync(d => (decimal?)d.TongTien) ?? 0;

        var dsDon = await donHople
            .Select(d => new { d.NgayDat, d.TongTien })
            .ToListAsync();
        ViewBag.TheoNgay = dsDon
            .GroupBy(d => d.NgayDat.Date)
            .Select(g => new { Ngay = g.Key, SoDon = g.Count(), DoanhThu = g.Sum(x => x.TongTien) })
            .OrderByDescending(x => x.Ngay)
            .ToList();

        var dsChiTiet = await Db.ChiTietDonHangs
            .Where(c => c.DonHang.MaCuaHang == MaCuaHang
                     && c.DonHang.TrangThai != TrangThaiDonHang.DaHuy
                     && c.DonHang.NgayDat >= tu && c.DonHang.NgayDat < denSau)
            .Select(c => new { c.MaSanPham, c.SanPham.TenSanPham, c.SanPham.DonViTinh, c.SoLuong, c.DonGia })
            .ToListAsync();
        ViewBag.TopSanPham = dsChiTiet
            .GroupBy(c => new { c.MaSanPham, c.TenSanPham, c.DonViTinh })
            .Select(g => new
            {
                g.Key.MaSanPham,
                g.Key.TenSanPham,
                g.Key.DonViTinh,
                SoLuong = g.Sum(x => x.SoLuong),
                DoanhThu = g.Sum(x => x.SoLuong * x.DonGia)
            })
            .OrderByDescending(x => x.SoLuong)
            .Take(10)
            .ToList();

        return View();
    }

    // ---------- Đăng tin (nhân viên bán hàng / cửa hàng trưởng) ----------
    /// <summary>Form đăng tin và danh sách tin nhân viên này đã đăng.</summary>
    [Authorize]
    public async Task<IActionResult> DangTin()
    {
        await NapTinCuaToi();
        return View();
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangTin(string tieuDe, string? chuyenMuc, string? hinhAnh, string? moTa, string noiDung)
    {
        if (string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
        {
            TempData["ThongBao"] = "Vui lòng nhập tiêu đề và nội dung tin.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DangTin));
        }

        Db.BaiViets.Add(new BaiViet
        {
            MaNguoiDung = User.MaNguoiDung() ?? 0,
            TieuDe = tieuDe.Trim(),
            ChuyenMuc = string.IsNullOrWhiteSpace(chuyenMuc) ? "Tin tức" : chuyenMuc.Trim(),
            HinhAnh = string.IsNullOrWhiteSpace(hinhAnh) ? "/images/post-thumbnail-1.jpg" : hinhAnh.Trim(),
            MoTa = string.IsNullOrWhiteSpace(moTa) ? null : moTa.Trim(),
            NoiDung = noiDung.Trim(),
            TrangThai = TrangThaiBaiViet.HienThi,
            NgayTao = DateTime.Now
        });
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = "Đã đăng tin thành công.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DangTin));
    }

    private async Task NapTinCuaToi()
    {
        var ma = User.MaNguoiDung() ?? 0;
        ViewBag.TinCuaToi = await Db.BaiViets
            .Where(x => x.MaNguoiDung == ma)
            .OrderByDescending(x => x.NgayTao)
            .Take(20)
            .ToListAsync();
    }

    /// <summary>Gỡ tin — chỉ gỡ được tin do chính nhân viên này đăng.</summary>
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaTin(int id)
    {
        var ma = User.MaNguoiDung() ?? 0;
        var tin = await Db.BaiViets.FirstOrDefaultAsync(x => x.MaBaiViet == id && x.MaNguoiDung == ma);
        if (tin == null)
        {
            TempData["ThongBao"] = "Không tìm thấy tin cần gỡ.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DangTin));
        }

        Db.BaiViets.Remove(tin);
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã gỡ tin “{tin.TieuDe}”.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DangTin));
    }

    // ---------- Phiếu nhập kho ----------
    public async Task<IActionResult> PhieuNhap(string? tt)
    {
        var q = Db.PhieuNhapKhos
            .Include(p => p.CuaHang)
            .Include(p => p.NhaCungCap).Include(p => p.NhanVienTao).ThenInclude(n => n.NguoiDung)
            .Include(p => p.NhanVienKho).ThenInclude(n => n!.NguoiDung)
            .Where(p => p.MaCuaHang == MaCuaHang);
        if (!string.IsNullOrEmpty(tt)) q = q.Where(p => p.TrangThai == tt);
        ViewBag.Phieus = await q.OrderByDescending(p => p.NgayTao).ToListAsync();
        ViewBag.Tt = tt;
        return View();
    }

    /// <summary>Xem chi tiết một phiếu nhập của cửa hàng mình.</summary>
    public async Task<IActionResult> XemPhieu(int id)
    {
        var phieu = await Db.PhieuNhapKhos
            .Include(p => p.CuaHang).Include(p => p.NhaCungCap)
            .Include(p => p.NhanVienTao).ThenInclude(n => n.NguoiDung)
            .Include(p => p.NhanVienKho).ThenInclude(n => n!.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham)
            .FirstOrDefaultAsync(p => p.MaPhieuNhap == id && p.MaCuaHang == MaCuaHang);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    /// <summary>Nhân viên kho xác nhận đã nhận hàng: điền số thực nhận và cộng tồn kho của cửa hàng.</summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NhanHang(int id, int[]? soLuongThucNhan)
    {
        var phieu = await Db.PhieuNhapKhos.Include(p => p.ChiTiets)
            .FirstOrDefaultAsync(p => p.MaPhieuNhap == id && p.MaCuaHang == MaCuaHang);
        if (phieu == null) return NotFound();

        // Các ô "số thực nhận" xếp theo thứ tự mã sản phẩm, giống hệt bảng trong trang XemPhieu
        var ids = phieu.ChiTiets.Select(c => c.MaSanPham).OrderBy(x => x).ToList();
        var soLuong = new Dictionary<int, int>();
        if (soLuongThucNhan != null && soLuongThucNhan.Length == ids.Count)
            for (int i = 0; i < ids.Count; i++) soLuong[ids[i]] = soLuongThucNhan[i];

        var loi = await PhieuNhapService.KhoXacNhanNhap(Db, id, User.MaNguoiDung()!.Value, soLuong);
        TempData["ThongBao"] = loi.Length == 0 ? $"Đã nhập kho theo phiếu #{id}. Tồn kho đã được cộng thêm." : loi;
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
            if (d.MaSanPham <= 0 || d.SoLuong <= 0) continue;
            if (d.DonGia <= 0) thieuDonGia++;
            else items.Add((d.MaSanPham, d.SoLuong, d.DonGia));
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

        // Chỉ cho nhập sản phẩm thuộc nhóm hàng của loại hình NCC (NCC chưa xác định loại thì bỏ qua kiểm tra)
        var loaiNcc = await Db.NhaCungCaps
            .Where(n => n.MaNhaCungCap == maNhaCungCap)
            .Select(n => n.LoaiNhaCungCap)
            .FirstOrDefaultAsync();
        var danhMucCuaNcc = LoaiNhaCungCap.DanhMucIds(loaiNcc).ToList();
        if (danhMucCuaNcc.Count > 0)
        {
            var maSanPhams = items.Select(x => x.Item1).Distinct().ToList();
            var sanPhamNgoaiLoai = await Db.SanPhams
                .Where(p => maSanPhams.Contains(p.MaSanPham) && !danhMucCuaNcc.Contains(p.MaDanhMuc))
                .Select(p => p.TenSanPham)
                .ToListAsync();
            if (sanPhamNgoaiLoai.Count > 0)
            {
                TempData["ThongBao"] = "Nhà cung cấp này không cung cấp các sản phẩm: " + string.Join(", ", sanPhamNgoaiLoai) + ".";
                TempData["Loai"] = "danger";
                NapDuLieuTaoPhieu();
                return View();
            }
        }

        var phieu = await PhieuNhapService.TaoPhieu(Db, MaCuaHang, maNhaCungCap, User.MaNguoiDung()!.Value,
            ngayNhanDuKien, ghiChu, items);
        TempData["ThongBao"] = $"Đã tạo phiếu nhập #{phieu.MaPhieuNhap} và gửi cho nhà cung cấp duyệt.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(PhieuNhap));
    }

    private void NapDuLieuTaoPhieu()
    {
        var nhaCungCaps = Db.NhaCungCaps.Where(n => n.TrangThai == TrangThaiNhaCungCap.DangHopTac)
            .OrderBy(n => n.TenNhaCungCap).ToList();
        ViewBag.NhaCungCaps = nhaCungCaps;
        ViewBag.NccDanhMuc = nhaCungCaps.ToDictionary(
            n => n.MaNhaCungCap,
            n => LoaiNhaCungCap.DanhMucIds(n.LoaiNhaCungCap));

        // Đơn giá nhập điền tự động: lấy theo lần nhập gần nhất của sản phẩm,
        // sản phẩm chưa từng nhập thì lấy theo giá bán
        var daNhap = Db.ChiTietPhieuNhaps
            .Where(c => c.PhieuNhap.TrangThai != TrangThaiPhieuNhap.DaHuy && c.PhieuNhap.TrangThai != TrangThaiPhieuNhap.BiTuChoi)
            .Select(c => new { c.MaPhieuNhap, c.MaSanPham, c.DonGiaNhap })
            .ToList();
        ViewBag.SanPhams = Db.SanPhams.OrderBy(p => p.TenSanPham).ToList()
            .Select(p => new
            {
                p.MaSanPham, p.TenSanPham, p.DonViTinh, p.MaDanhMuc,
                TenDanhMuc = p.DanhMuc.TenDanhMuc,
                DonGiaNhap = daNhap.Where(c => c.MaSanPham == p.MaSanPham)
                    .OrderByDescending(c => c.MaPhieuNhap)
                    .Select(c => (decimal?)c.DonGiaNhap)
                    .FirstOrDefault() ?? p.GiaBan
            })
            .ToList();
    }

    [HttpPost]
    [Authorize(Roles = VaiTroNguoiDung.CuaHangTruong)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyPhieu(int id)
    {
        var phieu = await Db.PhieuNhapKhos.AsNoTracking().FirstOrDefaultAsync(p => p.MaPhieuNhap == id && p.MaCuaHang == MaCuaHang);
        if (phieu == null) return NotFound();
        var loi = await PhieuNhapService.Huy(Db, id, User.MaNguoiDung()!.Value);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã hủy phiếu nhập." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(PhieuNhap));
    }

    // ---------- Đăng tin sản phẩm (nhân viên bán hàng) ----------
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> SanPhamForm(int? id)
    {
        ViewBag.DanhMucs = await Db.DanhMucSanPhams.ToListAsync();
        if (id.HasValue)
        {
            var sp = await Db.SanPhams.Include(p => p.HinhAnhs).FirstOrDefaultAsync(p => p.MaSanPham == id);
            if (sp == null) return NotFound();
            return View(sp);
        }
        return View(new SanPham { TrangThai = TrangThaiSanPham.DangBan, DonViTinh = "kg", GiaBan = 0 });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuSanPham(int? maSanPham, int maDanhMuc, string tenSanPham, string? moTa,
        string? cachBaoQuan, string donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        decimal? nangLuongKcal, decimal? proteinG, decimal? chatBeoG, decimal? carbohydrateG, decimal? chatXoG,
        string? laHuuCo, string? trangThai, string? danhSachHinh)
    {
        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh) || maDanhMuc <= 0)
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, nhóm hàng, đơn vị tính và giá bán > 0.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        SanPham sp;
        if (maSanPham.HasValue && maSanPham.Value > 0)
        {
            sp = await Db.SanPhams.Include(p => p.HinhAnhs).FirstAsync(p => p.MaSanPham == maSanPham.Value);
            sp.NgayCapNhat = DateTime.Now;
            TempData["ThongBao"] = "Đã cập nhật sản phẩm.";
        }
        else
        {
            sp = new SanPham { NgayTao = DateTime.Now, TrangThai = TrangThaiSanPham.DangBan };
            Db.SanPhams.Add(sp);
            TempData["ThongBao"] = "Đã tạo sản phẩm mới.";
        }

        sp.MaDanhMuc = maDanhMuc;
        sp.TenSanPham = tenSanPham.Trim();
        sp.MoTa = moTa;
        sp.CachBaoQuan = cachBaoQuan;
        sp.DonViTinh = donViTinh.Trim();
        sp.GiaBan = giaBan;
        sp.NgayNhap = ParseDate(ngayNhap) ?? sp.NgayNhap;
        sp.HanSuDung = ParseDate(hanSuDung);
        sp.NangLuongKcal = nangLuongKcal;
        sp.ProteinG = proteinG;
        sp.ChatBeoG = chatBeoG;
        sp.CarbohydrateG = carbohydrateG;
        sp.ChatXoG = chatXoG;
        sp.LaHuuCo = string.IsNullOrWhiteSpace(laHuuCo) ? sp.LaHuuCo : laHuuCo == "co";
        sp.TrangThai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;

        // Danh sách hình: mỗi dòng một đường dẫn (nếu có nhập)
        if (!string.IsNullOrWhiteSpace(danhSachHinh))
        {
            var duongDans = danhSachHinh
                .Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct();
            var daCo = sp.HinhAnhs.Select(h => h.DuongDanHinhAnh).ToHashSet();
            foreach (var duongDan in duongDans)
                if (!daCo.Contains(duongDan))
                    sp.HinhAnhs.Add(new HinhAnhSanPham { DuongDanHinhAnh = duongDan });
        }

        await Db.SaveChangesAsync();
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(SanPham));
    }

    // ---------- Xem sản phẩm (nhân viên bán hàng) ----------
    /// <summary>Danh sách sản phẩm kèm tồn kho tại cửa hàng của nhân viên.</summary>
    [Authorize]
    public async Task<IActionResult> SanPham(string? q, int? dm)
    {
        var query = Db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.TonKhos.Where(t => t.MaCuaHang == MaCuaHang))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(p => p.TenSanPham.Contains(q.Trim()));
        if (dm.HasValue && dm.Value > 0)
            query = query.Where(p => p.MaDanhMuc == dm.Value);

        ViewBag.SanPhams = await query.OrderBy(p => p.TenSanPham).ToListAsync();
        ViewBag.DanhMucs = await Db.DanhMucSanPhams.OrderBy(d => d.TenDanhMuc).ToListAsync();
        ViewBag.TuKhoa = q;
        ViewBag.Dm = dm;
        return View();
    }

    /// <summary>Chi tiết một sản phẩm: thông tin, tồn kho tại cửa hàng và đánh giá của khách.</summary>
    [Authorize]
    public async Task<IActionResult> SanPhamChiTiet(int id)
    {
        var sp = await Db.SanPhams
            .Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs)
            .Include(p => p.TonKhos.Where(t => t.MaCuaHang == MaCuaHang))
            .Include(p => p.DanhGias).ThenInclude(g => g.NguoiDung)
            .FirstOrDefaultAsync(p => p.MaSanPham == id);
        if (sp == null) return NotFound();

        ViewBag.TonKho = sp.TonKhos.FirstOrDefault()?.SoLuongTon ?? 0;
        ViewBag.DanhGias = sp.DanhGias.OrderByDescending(g => g.NgayDanhGia).Take(20).ToList();
        return View(sp);
    }

    // ---------- Đánh giá sản phẩm ----------
    [Authorize]
    public async Task<IActionResult> DanhGia()
    {
        ViewBag.DanhGias = await Db.DanhGiaSanPhams
            .Include(g => g.NguoiDung).Include(g => g.SanPham)
            .OrderByDescending(g => g.NgayDanhGia).Take(100).ToListAsync();
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TraLoiDanhGia(int id, string phanHoi)
    {
        var loi = await DanhGiaService.TraLoi(Db, id, User.MaNguoiDung()!.Value, phanHoi);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã gửi phản hồi." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DanhGia));
    }
}