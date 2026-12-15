using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>
/// Khu quản trị viên: quản lý người dùng, cửa hàng, nhân viên, nhà cung cấp, danh mục,
/// sản phẩm, đơn hàng, thanh toán, phiếu nhập và đánh giá của toàn chuỗi.
/// </summary>
[Authorize(Roles = VaiTroNguoiDung.Admin)]
public class AdminController : BaseController
{
    private readonly MatKhauService _matKhau;

    public AdminController(AppDbContext db, MatKhauService matKhau) : base(db)
    {
        _matKhau = matKhau;
    }

    /// <summary>Khu quản trị: bắt buộc tài khoản Admin hoặc nhân viên.</summary>
    protected override bool KhuVucNoiBo => true;

    // ================= Dashboard =================
    // Gõ thẳng /Admin cũng vào được trang tổng quan (route mặc định gọi action Index)
    public IActionResult Index() => RedirectToAction(nameof(TrangChu));

    public async Task<IActionResult> TrangChu()
    {
        ViewBag.SoNguoiDung = await Db.NguoiDungs.CountAsync();
        ViewBag.SoChoDuyet = await Db.NguoiDungs.CountAsync(x => x.TrangThai == TrangThaiTaiKhoan.ChoDuyet);
        ViewBag.SoCuaHang = await Db.CuaHangs.CountAsync();
        ViewBag.SoSanPham = await Db.SanPhams.CountAsync();
        ViewBag.SoDonHang = await Db.DonHangs.CountAsync();
        ViewBag.SoDonCho = await Db.DonHangs.CountAsync(d => d.TrangThai == TrangThaiDonHang.ChoXuLy);
        ViewBag.DoanhThu = await Db.ThanhToans.Where(t => t.TrangThai == TrangThaiThanhToan.ThanhCong)
            .Join(Db.DonHangs.Where(d => d.TrangThai != TrangThaiDonHang.DaHuy), t => t.MaDonHang, d => d.MaDonHang,
                (t, d) => d.TongTien).SumAsync(x => (decimal?)x) ?? 0;
        ViewBag.DoanhThuThang = await Db.ThanhToans.Where(t => t.TrangThai == TrangThaiThanhToan.ThanhCong)
            .Join(Db.DonHangs.Where(d => d.TrangThai != TrangThaiDonHang.DaHuy && d.NgayDat >= DateTime.Today.AddDays(-30)),
                t => t.MaDonHang, d => d.MaDonHang, (t, d) => d.TongTien)
            .SumAsync(x => (decimal?)x) ?? 0;
        // Chỉ tính sản phẩm trong đơn không bị hủy
        ViewBag.TopBanChay = await Db.ChiTietDonHangs
            .Where(c => c.DonHang.TrangThai != TrangThaiDonHang.DaHuy)
            .GroupBy(c => c.MaSanPham)
            .Select(g => new { MaSanPham = g.Key, SoLuong = g.Sum(x => x.SoLuong), TenSanPham = g.First().SanPham.TenSanPham })
            .OrderByDescending(x => x.SoLuong).Take(8).ToListAsync();
        ViewBag.DonMoi = await Db.DonHangs.Include(d => d.NguoiDung).Include(d => d.CuaHang)
            .OrderByDescending(d => d.NgayDat).Take(8).ToListAsync();
        return View();
    }

    // ================= Người dùng =================
    public async Task<IActionResult> NguoiDung(string? vt, string? q)
    {
        var query = Db.NguoiDungs
            .Include(x => x.NhanVien).ThenInclude(n => n.CuaHang)
            .Include(x => x.NhaCungCap)
            .AsQueryable();
        if (!string.IsNullOrEmpty(vt)) query = query.Where(x => x.VaiTro == vt);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.HoTen.Contains(q.Trim()) || x.Email.Contains(q.Trim()));
        ViewBag.NguoiDungs = await query.OrderBy(x => x.MaNguoiDung).ToListAsync();
        ViewBag.ChoDuyet = await Db.NguoiDungs
            .Include(x => x.NhanVien).ThenInclude(n => n.CuaHang)
            .Include(x => x.NhaCungCap)
            .Where(x => x.TrangThai == TrangThaiTaiKhoan.ChoDuyet)
            .OrderBy(x => x.NgayTao)
            .ToListAsync();
        ViewBag.Vt = vt; ViewBag.TuKhoa = q;
        ViewBag.CuaHangs = await Db.CuaHangs.Where(c => c.TrangThai == TrangThaiCuaHang.HoatDong).ToListAsync();
        return View();
    }

    /// <summary>Duyệt tài khoản nhà cung cấp / cửa hàng trưởng tự đăng ký.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DuyetTaiKhoan(int id)
    {
        var nd = await Db.NguoiDungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (nd.TrangThai != TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = $"Tài khoản '{nd.HoTen}' không ở trạng thái chờ duyệt.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }

        nd.TrangThai = TrangThaiTaiKhoan.HoatDong;
        nd.NgayCapNhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã duyệt tài khoản '{nd.HoTen}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>Từ chối đăng ký: xóa tài khoản và dữ liệu liên quan (nhà cung cấp / nhân viên).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoiTaiKhoan(int id)
    {
        var nd = await Db.NguoiDungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (nd.TrangThai != TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = $"Chỉ có thể từ chối tài khoản đang chờ duyệt.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }

        Db.NguoiDungs.Remove(nd);
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã từ chối và xóa đăng ký của '{nd.HoTen}'.";
        TempData["Loai"] = "info";
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiKhoa(int id)
    {
        var nd = await Db.NguoiDungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (nd.VaiTro == VaiTroNguoiDung.Admin)
        {
            TempData["ThongBao"] = "Không thể khóa tài khoản quản trị viên.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NguoiDung));
        }
        if (nd.TrangThai == TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = "Tài khoản đang chờ duyệt — hãy dùng nút Duyệt hoặc Từ chối.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }
        nd.TrangThai = nd.TrangThai == TrangThaiTaiKhoan.HoatDong ? TrangThaiTaiKhoan.BiKhoa : TrangThaiTaiKhoan.HoatDong;
        nd.NgayCapNhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = nd.TrangThai == TrangThaiTaiKhoan.BiKhoa ? $"Đã khóa tài khoản '{nd.HoTen}'." : $"Đã mở khóa '{nd.HoTen}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLaiMatKhau(int id)
    {
        var nd = await Db.NguoiDungs.FindAsync(id);
        if (nd == null) return NotFound();
        nd.MatKhau = _matKhau.Bam("123456");
        nd.NgayCapNhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã đặt lại mật khẩu của '{nd.HoTen}' thành '123456'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>Tạo tài khoản nhân viên (gán vào một cửa hàng).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoNhanVien(string hoTen, string email, string matKhau, int maCuaHang,
        string vaiTro, string? soDienThoai, string? cccd, DateOnly? ngayVaoLam)
    {
        hoTen = hoTen?.Trim() ?? ""; email = email?.Trim().ToLower() ?? "";
        if (string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(email) || (matKhau?.Length ?? 0) < 6)
        {
            TempData["ThongBao"] = "Vui lòng nhập đủ họ tên, email và mật khẩu (tối thiểu 6 ký tự).";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NguoiDung));
        }
        if (!VaiTroNguoiDung.LaNhanVien(vaiTro))
        {
            TempData["ThongBao"] = "Vai trò không hợp lệ cho nhân viên.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NguoiDung));
        }
        if (await Db.NguoiDungs.AnyAsync(x => x.Email == email))
        {
            TempData["ThongBao"] = "Email đã tồn tại.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NguoiDung));
        }

        var nd = new NguoiDung
        {
            HoTen = hoTen, Email = email, MatKhau = _matKhau.Bam(matKhau),
            SoDienThoai = soDienThoai?.Trim(), VaiTro = vaiTro,
            TrangThai = TrangThaiTaiKhoan.HoatDong, NgayTao = DateTime.Now
        };
        Db.NguoiDungs.Add(nd);
        await Db.SaveChangesAsync();

        Db.NhanViens.Add(new NhanVien
        {
            MaNhanVien = nd.MaNguoiDung,
            MaCuaHang = maCuaHang,
            ChucVu = vaiTro,
            Cccd = cccd?.Trim(),
            NgayVaoLam = ngayVaoLam.HasValue ? ngayVaoLam.Value.ToDateTime(TimeOnly.MinValue) : DateTime.Today,
            TrangThai = TrangThaiNhanVien.DangLam
        });
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã tạo nhân viên '{nd.HoTen}' cho cửa hàng #{maCuaHang}.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>Tạo tài khoản nhà cung cấp.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoNhaCungCap(string hoTen, string email, string matKhau, string tenNhaCungCap,
        string? xuatXu, string? soDienThoai, string? loaiNhaCungCap)
    {
        hoTen = hoTen?.Trim() ?? ""; email = email?.Trim().ToLower() ?? "";
        if (string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(email) || (matKhau?.Length ?? 0) < 6 || string.IsNullOrEmpty(tenNhaCungCap))
        {
            TempData["ThongBao"] = "Vui lòng nhập đủ thông tin (mật khẩu tối thiểu 6 ký tự).";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NhaCungCap));
        }
        if (!LoaiNhaCungCap.HopLe(loaiNhaCungCap))
        {
            TempData["ThongBao"] = "Vui lòng chọn loại hình nhà cung cấp.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NhaCungCap));
        }
        if (await Db.NguoiDungs.AnyAsync(x => x.Email == email))
        {
            TempData["ThongBao"] = "Email đã tồn tại.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NhaCungCap));
        }

        var nd = new NguoiDung
        {
            HoTen = hoTen, Email = email, MatKhau = _matKhau.Bam(matKhau),
            SoDienThoai = soDienThoai?.Trim(), VaiTro = VaiTroNguoiDung.NhaCungCap,
            TrangThai = TrangThaiTaiKhoan.HoatDong, NgayTao = DateTime.Now
        };
        Db.NguoiDungs.Add(nd);
        await Db.SaveChangesAsync();

        Db.NhaCungCaps.Add(new NhaCungCap
        {
            MaNhaCungCap = nd.MaNguoiDung,
            TenNhaCungCap = tenNhaCungCap.Trim(),
            XuatXu = xuatXu?.Trim(),
            LoaiNhaCungCap = loaiNhaCungCap!,
            TrangThai = TrangThaiNhaCungCap.DangHopTac
        });
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã tạo nhà cung cấp '{tenNhaCungCap}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NhaCungCap));
    }

    // ================= Nhà cung cấp =================
    public async Task<IActionResult> NhaCungCap()
    {
        ViewBag.NhaCungCaps = await Db.NhaCungCaps
            .Include(n => n.NguoiDung)
            .OrderBy(n => n.MaNhaCungCap)
            .ToListAsync();
        return View();
    }

    // ================= Cửa hàng =================
    public async Task<IActionResult> CuaHang()
    {
        ViewBag.CuaHangs = await Db.CuaHangs
            .Select(c => new { c.MaCuaHang, c.TenCuaHang, c.DiaChi, c.SoDienThoai, c.TrangThai, SoNv = c.NhanViens.Count })
            .ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoCuaHang(string tenCuaHang, string diaChi, string? soDienThoai)
    {
        if (string.IsNullOrWhiteSpace(tenCuaHang) || string.IsNullOrWhiteSpace(diaChi))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên và địa chỉ cửa hàng.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(CuaHang));
        }
        Db.CuaHangs.Add(new CuaHang { TenCuaHang = tenCuaHang.Trim(), DiaChi = diaChi.Trim(), SoDienThoai = soDienThoai?.Trim() });
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã thêm cửa hàng mới.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(CuaHang));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiCuaHang(int id)
    {
        var ch = await Db.CuaHangs.FindAsync(id);
        if (ch == null) return NotFound();
        ch.TrangThai = ch.TrangThai == TrangThaiCuaHang.HoatDong ? TrangThaiCuaHang.TamNgung : TrangThaiCuaHang.HoatDong;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = ch.TrangThai == TrangThaiCuaHang.HoatDong ? "Đã mở lại cửa hàng." : "Đã tạm ngừng cửa hàng.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(CuaHang));
    }

    // ================= Danh mục =================
    public async Task<IActionResult> DanhMuc()
    {
        ViewBag.DanhMucs = await Db.DanhMucSanPhams
            .Select(d => new { d.MaDanhMuc, d.TenDanhMuc, d.MoTa, SoSp = d.SanPhams.Count }).ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuDanhMuc(int? maDanhMuc, string tenDanhMuc, string? moTa)
    {
        if (string.IsNullOrWhiteSpace(tenDanhMuc))
        {
            TempData["ThongBao"] = "Tên danh mục không được trống.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DanhMuc));
        }
        if (maDanhMuc.HasValue && maDanhMuc.Value > 0)
        {
            var dm = await Db.DanhMucSanPhams.FindAsync(maDanhMuc.Value);
            if (dm == null) return NotFound();
            dm.TenDanhMuc = tenDanhMuc.Trim();
            dm.MoTa = moTa;
        }
        else
        {
            Db.DanhMucSanPhams.Add(new DanhMucSanPham { TenDanhMuc = tenDanhMuc.Trim(), MoTa = moTa });
        }
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã lưu danh mục.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DanhMuc));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaDanhMuc(int id)
    {
        var dm = await Db.DanhMucSanPhams.Include(d => d.SanPhams).FirstOrDefaultAsync(d => d.MaDanhMuc == id);
        if (dm == null) return NotFound();
        if (dm.SanPhams.Count > 0)
        {
            TempData["ThongBao"] = $"Không thể xóa: danh mục '{dm.TenDanhMuc}' còn {dm.SanPhams.Count} sản phẩm.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DanhMuc));
        }
        Db.DanhMucSanPhams.Remove(dm);
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã xóa danh mục.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DanhMuc));
    }

    // ================= Sản phẩm =================
    public async Task<IActionResult> SanPham(string? q, int? dm, string? tt)
    {
        var query = Db.SanPhams.Include(p => p.DanhMuc)
            .Include(p => p.HinhAnhs).Include(p => p.TonKhos).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.TenSanPham.Contains(q.Trim()));
        if (dm.HasValue) query = query.Where(p => p.MaDanhMuc == dm);
        if (!string.IsNullOrEmpty(tt)) query = query.Where(p => p.TrangThai == tt);
        ViewBag.SanPhams = await query.OrderBy(p => p.MaSanPham).ToListAsync();
        ViewBag.DanhMucs = await Db.DanhMucSanPhams.ToListAsync();
        ViewBag.TuKhoa = q; ViewBag.Dm = dm; ViewBag.Tt = tt;
        return View();
    }

    /// <summary>
    /// Ngày nhập thực tế của sản phẩm = thời điểm nhân viên kho / cửa hàng trưởng
    /// xác nhận nhận hàng ở phiếu nhập đã hoàn thành gần nhất (không cho nhập tay).
    /// </summary>
    private async Task<(DateTime? Ngay, int? MaPhieu, string? CuaHang)> NgayNhapThucTe(int maSanPham)
    {
        if (maSanPham <= 0) return (null, null, null);
        var phieu = await Db.PhieuNhapKhos.Include(p => p.CuaHang)
            .Where(p => p.TrangThai == TrangThaiPhieuNhap.HoanThanh && p.NgayXacNhanNhap != null
                        && p.ChiTiets.Any(c => c.MaSanPham == maSanPham && c.SoLuongThucNhan > 0))
            .OrderByDescending(p => p.NgayXacNhanNhap)
            .FirstOrDefaultAsync();
        return (phieu?.NgayXacNhanNhap, phieu?.MaPhieuNhap, phieu?.CuaHang?.TenCuaHang);
    }

    [HttpGet]
    public async Task<IActionResult> SanPhamForm(int? id)
    {
        ViewBag.DanhMucs = await Db.DanhMucSanPhams.ToListAsync();
        if (id.HasValue)
        {
            var sp = await Db.SanPhams.Include(p => p.HinhAnhs).FirstOrDefaultAsync(p => p.MaSanPham == id);
            if (sp == null) return NotFound();
            var (ngayNhapKho, maPhieu, cuaHang) = await NgayNhapThucTe(sp.MaSanPham);
            ViewBag.NgayNhapKho = ngayNhapKho;
            ViewBag.PhieuNhapNguon = maPhieu;
            ViewBag.CuaHangNhap = cuaHang;
            return View(sp);
        }
        ViewBag.NgayNhapKho = (DateTime?)DateTime.Today;
        ViewBag.PhieuNhapNguon = null;
        ViewBag.CuaHangNhap = null;
        return View(new SanPham { TrangThai = TrangThaiSanPham.DangBan, DonViTinh = "kg", GiaBan = 0 });
    }

    // Xem trước sản phẩm trước khi lưu (không ghi gì vào CSDL)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XemTruocSanPham(int? maSanPham, int maDanhMuc, string? tenSanPham, string? moTa,
        string? cachBaoQuan, string? donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        bool laHuuCo, string? trangThai, string? danhSachHinh)
    {
        var laSua = maSanPham.HasValue && maSanPham.Value > 0;
        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0 trước khi xem trước.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var hanSuDungVal = ParseDate(hanSuDung);
        if (hanSuDungVal.HasValue && hanSuDungVal.Value.Date < DateTime.Today)
        {
            TempData["ThongBao"] = "Hạn sử dụng không được chọn ngày trong quá khứ.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        // Ngày nhập luôn lấy theo lần nhân viên kho / cửa hàng trưởng xác nhận nhận hàng gần nhất
        var (ngayNhapKho, _, _) = await NgayNhapThucTe(laSua ? maSanPham!.Value : 0);
        DateTime? ngayNhapHienThi = ngayNhapKho;
        if (!ngayNhapHienThi.HasValue && laSua)
            ngayNhapHienThi = await Db.SanPhams.Where(p => p.MaSanPham == maSanPham!.Value)
                .Select(p => p.NgayNhap).FirstOrDefaultAsync();
        if (!ngayNhapHienThi.HasValue) ngayNhapHienThi = DateTime.Today;
        if (hanSuDungVal.HasValue && hanSuDungVal.Value.Date < ngayNhapHienThi.Value.Date)
        {
            TempData["ThongBao"] = "Hạn sử dụng phải sau ngày nhập hàng.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        var danhMuc = await Db.DanhMucSanPhams.FirstOrDefaultAsync(d => d.MaDanhMuc == maDanhMuc);
        var sp = new SanPham
        {
            MaSanPham = laSua ? maSanPham!.Value : 0,
            MaDanhMuc = maDanhMuc,
            TenSanPham = tenSanPham.Trim(),
            MoTa = moTa,
            CachBaoQuan = cachBaoQuan,
            DonViTinh = donViTinh.Trim(),
            GiaBan = giaBan,
            NgayNhap = ngayNhapHienThi,
            HanSuDung = hanSuDungVal,
            LaHuuCo = laHuuCo,
            TrangThai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan
        };

        ViewBag.HinhAnhs = DanhSachHinh.Tach(danhSachHinh);
        ViewBag.TenDanhMuc = danhMuc?.TenDanhMuc ?? "—";
        ViewBag.LuuController = "Admin";
        ViewBag.LuuAction = nameof(LuuSanPham);
        ViewBag.LaHuuCoValue = laHuuCo ? "true" : "false";
        ViewBag.QuayLaiUrl = Url.Action(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        ViewBag.TieuDe = laSua ? "Xem trước cập nhật sản phẩm" : "Xem trước sản phẩm trước khi đăng";
        return View("~/Views/Shared/XemTruocSanPham.cshtml", sp);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LuuSanPham(int? maSanPham, int maDanhMuc, string tenSanPham, string? moTa,
        string? cachBaoQuan, string donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        bool laHuuCo, string trangThai, string? danhSachHinh)
    {
        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var hanSuDungVal = ParseDate(hanSuDung);
        if (hanSuDungVal.HasValue && hanSuDungVal.Value.Date < DateTime.Today)
        {
            TempData["ThongBao"] = "Hạn sử dụng không được chọn ngày trong quá khứ.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue && maSanPham.Value > 0 ? new { id = maSanPham } : null);
        }

        SanPham sp;
        if (maSanPham.HasValue && maSanPham.Value > 0)
        {
            sp = await Db.SanPhams.Include(p => p.HinhAnhs).FirstAsync(p => p.MaSanPham == maSanPham.Value);
            sp.NgayCapNhat = DateTime.Now;
        }
        else
        {
            sp = new SanPham { NgayTao = DateTime.Now, NgayNhap = DateTime.Today };
            Db.SanPhams.Add(sp);
        }

        // Ngày nhập không cho nhập tay: lấy theo lần nhân viên kho / cửa hàng trưởng xác nhận nhận hàng gần nhất
        var (ngayNhapKho, _, _) = await NgayNhapThucTe(sp.MaSanPham);
        if (ngayNhapKho.HasValue) sp.NgayNhap = ngayNhapKho;

        if (hanSuDungVal.HasValue && sp.NgayNhap.HasValue && hanSuDungVal.Value.Date < sp.NgayNhap.Value.Date)
        {
            TempData["ThongBao"] = "Hạn sử dụng phải sau ngày nhập hàng.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), maSanPham.HasValue && maSanPham.Value > 0 ? new { id = maSanPham } : null);
        }

        sp.MaDanhMuc = maDanhMuc;
        sp.TenSanPham = tenSanPham.Trim();
        sp.MoTa = moTa;
        sp.CachBaoQuan = cachBaoQuan;
        sp.DonViTinh = donViTinh.Trim();
        sp.GiaBan = giaBan;
        sp.HanSuDung = hanSuDungVal;
        sp.LaHuuCo = laHuuCo;
        sp.TrangThai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        await Db.SaveChangesAsync();

        // Cập nhật danh sách hình (mỗi dòng 1 đường dẫn, ảnh đầu tiên là ảnh chính)
        if (danhSachHinh != null)
        {
            var duongDans = DanhSachHinh.Tach(danhSachHinh);
            var cu = sp.HinhAnhs.OrderBy(h => h.MaHinhAnh).ToList();
            // Chỉ xóa/thêm lại khi danh sách hoặc thứ tự ảnh thay đổi (để nút "Đặt ảnh chính" có tác dụng)
            if (!cu.Select(h => h.DuongDanHinhAnh).SequenceEqual(duongDans))
            {
                Db.HinhAnhSanPhams.RemoveRange(cu);
                sp.HinhAnhs.Clear();
                foreach (var dd in duongDans)
                    sp.HinhAnhs.Add(new HinhAnhSanPham { DuongDanHinhAnh = dd });
                await Db.SaveChangesAsync();
            }
        }

        TempData["ThongBao"] = $"Đã lưu sản phẩm '{sp.TenSanPham}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(SanPham));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiSanPham(int id)
    {
        var sp = await Db.SanPhams.FindAsync(id);
        if (sp == null) return NotFound();
        sp.TrangThai = sp.TrangThai == TrangThaiSanPham.DangBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        sp.NgayCapNhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = sp.TrangThai == TrangThaiSanPham.DangBan ? "Đã bật bán lại sản phẩm." : "Đã ngừng bán sản phẩm.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(SanPham));
    }

    // ================= Đơn hàng / thanh toán =================
    public async Task<IActionResult> DonHang(int? ch, string? tt, int trang = 1)
    {
        const int SO_DONG = 15;
        var q = Db.DonHangs.Include(d => d.NguoiDung).Include(d => d.CuaHang).Include(d => d.ThanhToan).AsQueryable();
        if (ch.HasValue) q = q.Where(d => d.MaCuaHang == ch);
        if (!string.IsNullOrEmpty(tt)) q = q.Where(d => d.TrangThai == tt);
        var soTrang = Math.Max(1, (int)Math.Ceiling(await q.CountAsync() / (double)SO_DONG));
        trang = Math.Clamp(trang, 1, soTrang);
        ViewBag.Dons = await q.OrderByDescending(d => d.NgayDat).Skip((trang - 1) * SO_DONG).Take(SO_DONG).ToListAsync();
        ViewBag.CuaHangs = await Db.CuaHangs.ToListAsync();
        ViewBag.Ch = ch; ViewBag.Tt = tt; ViewBag.Trang = trang; ViewBag.SoTrang = soTrang;
        return View();
    }

    public async Task<IActionResult> DonHangChiTiet(int id)
    {
        var don = await Db.DonHangs
            .Include(d => d.ChiTiets).ThenInclude(c => c.SanPham).ThenInclude(p => p.HinhAnhs)
            .Include(d => d.DiaChi).Include(d => d.ThanhToan).ThenInclude(t => t!.NguoiXacNhan)
            .Include(d => d.NguoiDung).Include(d => d.CuaHang)
            .FirstOrDefaultAsync(d => d.MaDonHang == id);
        if (don == null) return NotFound();
        return View(don);
    }

    // Admin chỉ giám sát đơn hàng: xem danh sách và chi tiết, không đổi trạng thái / xác nhận thanh toán
    // (các thao tác đó thuộc cửa hàng trưởng và nhân viên bán hàng ở khu NhanVien)

    public async Task<IActionResult> ThanhToan(string? tt, string? pt)
    {
        var q = Db.ThanhToans.Include(t => t.DonHang).ThenInclude(d => d!.CuaHang).AsQueryable();
        if (!string.IsNullOrEmpty(tt)) q = q.Where(t => t.TrangThai == tt);
        if (!string.IsNullOrEmpty(pt)) q = q.Where(t => t.PhuongThuc == pt);
        ViewBag.ThanhToans = await q.OrderByDescending(t => t.NgayThanhToan).ToListAsync();
        ViewBag.Tt = tt; ViewBag.Pt = pt;
        return View();
    }

    // ================= Phiếu nhập =================
    public async Task<IActionResult> PhieuNhap(string? tt)
    {
        var q = Db.PhieuNhapKhos
            .Include(p => p.CuaHang).Include(p => p.NhaCungCap)
            .Include(p => p.NhanVienTao).ThenInclude(n => n.NguoiDung)
            .Include(p => p.NhanVienKho).ThenInclude(n => n!.NguoiDung).AsQueryable();
        if (!string.IsNullOrEmpty(tt)) q = q.Where(p => p.TrangThai == tt);
        ViewBag.Phieus = await q.OrderByDescending(p => p.NgayTao).ToListAsync();
        ViewBag.Tt = tt;
        return View();
    }

    public async Task<IActionResult> XemPhieu(int id)
    {
        var phieu = await Db.PhieuNhapKhos
            .Include(p => p.CuaHang).Include(p => p.NhaCungCap)
            .Include(p => p.NhanVienTao).ThenInclude(n => n.NguoiDung)
            .Include(p => p.NhanVienKho).ThenInclude(n => n!.NguoiDung)
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham).ThenInclude(sp => sp.HinhAnhs)
            .FirstOrDefaultAsync(p => p.MaPhieuNhap == id);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    // ================= Đánh giá =================
    public async Task<IActionResult> DanhGia()
    {
        ViewBag.DanhGias = await Db.DanhGiaSanPhams
            .Include(g => g.NguoiDung).Include(g => g.SanPham).ThenInclude(p => p.HinhAnhs)
            .OrderByDescending(g => g.NgayDanhGia).ToListAsync();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TraLoiDanhGia(int id, string phanHoi)
    {
        var loi = await DanhGiaService.TraLoi(Db, id, User.MaNguoiDung()!.Value, phanHoi);
        TempData["ThongBao"] = loi.Length == 0 ? "Đã gửi phản hồi." : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(DanhGia));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiHienThiDanhGia(int id)
    {
        await DanhGiaService.DoiTrangThai(Db, id);
        return RedirectToAction(nameof(DanhGia));
    }
}
