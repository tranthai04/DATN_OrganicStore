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
    private readonly XoaHoSoService _xoaHoSo;

    public AdminController(AppDbContext db, MatKhauService matKhau, XoaHoSoService xoaHoSo) : base(db)
    {
        _matKhau = matKhau;
        _xoaHoSo = xoaHoSo;
    }

    /// <summary>Khu quản trị: bắt buộc tài khoản Admin hoặc nhân viên.</summary>
    protected override bool khu_vuc_noi_bo => true;

    // ================= Dashboard =================
    // Gõ thẳng /Admin cũng vào được trang tổng quan (route mặc định gọi action Index)
    public IActionResult Index() => RedirectToAction(nameof(TrangChu));

    public async Task<IActionResult> TrangChu()
    {
        ViewBag.SoNguoiDung = await Db.nguoi_dungs.CountAsync();
        ViewBag.SoChoDuyet = await Db.nguoi_dungs.CountAsync(x => x.trang_thai == TrangThaiTaiKhoan.ChoDuyet);
        ViewBag.SoCuaHang = await Db.cua_hangs.CountAsync();
        ViewBag.SoSanPham = await Db.san_phams.CountAsync();
        ViewBag.SoDonHang = await Db.don_hangs.CountAsync();
        ViewBag.SoDonCho = await Db.don_hangs.CountAsync(d => d.trang_thai == TrangThaiDonHang.ChoXuLy);
        ViewBag.DoanhThu = await Db.thanh_toans.Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(Db.don_hangs.Where(d => d.trang_thai != TrangThaiDonHang.DaHuy), t => t.ma_don_hang, d => d.ma_don_hang,
                (t, d) => d.tong_tien).SumAsync(x => (decimal?)x) ?? 0;
        ViewBag.DoanhThuThang = await Db.thanh_toans.Where(t => t.trang_thai == TrangThaiThanhToan.ThanhCong)
            .Join(Db.don_hangs.Where(d => d.trang_thai != TrangThaiDonHang.DaHuy && d.ngay_dat >= DateTime.Today.AddDays(-30)),
                t => t.ma_don_hang, d => d.ma_don_hang, (t, d) => d.tong_tien)
            .SumAsync(x => (decimal?)x) ?? 0;
        ViewBag.Tuan = await Db.don_hangs.DoanhThuTuan();
        ViewBag.TheoCuaHang = await Db.don_hangs
            .Where(d => d.trang_thai != TrangThaiDonHang.DaHuy && d.thanh_toan != null
                && d.thanh_toan.trang_thai == TrangThaiThanhToan.ThanhCong && d.ngay_dat >= DateTime.Today.AddDays(-30))
            .GroupBy(d => new { d.ma_cua_hang, d.cua_hang.ten_cua_hang })
            .Select(g => new { ten = g.Key.ten_cua_hang, tien = g.Sum(d => d.tong_tien) })
            .OrderByDescending(x => x.tien).ToListAsync();
        // Chỉ tính sản phẩm trong đơn không bị hủy
        ViewBag.TopBanChay = await Db.chi_tiet_don_hangs
            .Where(c => c.don_hang.trang_thai != TrangThaiDonHang.DaHuy)
            .GroupBy(c => c.ma_san_pham)
            .Select(g => new { ma_san_pham = g.Key, so_luong = g.Sum(x => x.so_luong), ten_san_pham = g.First().san_pham.ten_san_pham })
            .OrderByDescending(x => x.so_luong).Take(8).ToListAsync();
        ViewBag.DonMoi = await Db.don_hangs.Include(d => d.nguoi_dung).Include(d => d.cua_hang)
            .OrderByDescending(d => d.ngay_dat).Take(8).ToListAsync();
        return View();
    }

    // ================= Người dùng =================
    public async Task<IActionResult> NguoiDung(string? vt, string? q)
    {
        var query = Db.nguoi_dungs
            .Include(x => x.nhan_vien).ThenInclude(n => n!.cua_hang)
            .Include(x => x.nha_cung_cap)
            .AsQueryable();
        if (!string.IsNullOrEmpty(vt)) query = query.Where(x => x.vai_tro == vt);
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.ho_ten.Contains(q.Trim()) || x.email.Contains(q.Trim()));
        ViewBag.NguoiDungs = await query.OrderBy(x => x.ma_nguoi_dung).ToListAsync();
        ViewBag.ChoDuyet = await Db.nguoi_dungs
            .Include(x => x.nhan_vien).ThenInclude(n => n!.cua_hang)
            .Include(x => x.nha_cung_cap)
            .Where(x => x.trang_thai == TrangThaiTaiKhoan.ChoDuyet)
            .OrderBy(x => x.ngay_tao)
            .ToListAsync();
        ViewBag.Vt = vt; ViewBag.TuKhoa = q;
        ViewBag.CuaHangs = await Db.cua_hangs.Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong).ToListAsync();
        return View();
    }

    /// <summary>Duyệt tài khoản nhà cung cấp / cửa hàng trưởng tự đăng ký.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DuyetTaiKhoan(int id)
    {
        var nd = await Db.nguoi_dungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (nd.trang_thai != TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = $"Tài khoản {HienThi.MaNguoiDung(nd.ma_nguoi_dung)} — '{nd.ho_ten}' không ở trạng thái chờ duyệt.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }

        nd.trang_thai = TrangThaiTaiKhoan.HoatDong;
        nd.ngay_cap_nhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã duyệt tài khoản {HienThi.MaNguoiDung(nd.ma_nguoi_dung)} — '{nd.ho_ten}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>Từ chối đăng ký: xóa tài khoản và dữ liệu liên quan (nhà cung cấp / nhân viên).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TuChoiTaiKhoan(int id)
    {
        var nd = await Db.nguoi_dungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (nd.trang_thai != TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = $"Chỉ có thể từ chối tài khoản đang chờ duyệt.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }

        Db.nguoi_dungs.Remove(nd);
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã từ chối và xóa đăng ký {HienThi.MaNguoiDung(nd.ma_nguoi_dung)} của '{nd.ho_ten}'.";
        TempData["Loai"] = "info";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>
    /// Xóa hồ sơ của một tác nhân (trừ admin): ẩn thông tin cá nhân, khóa tài khoản
    /// nhưng giữ dòng dữ liệu để đơn hàng / phiếu nhập / đánh giá không bị lỗi.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaHoSo(int id)
    {
        var ketQua = await _xoaHoSo.XoaAsync(id);
        if (ketQua == KetQuaXoaHoSo.KhongTimThay) return NotFound();

        TempData["ThongBao"] = ketQua switch
        {
            KetQuaXoaHoSo.ThanhCong => $"Đã xóa hồ sơ người dùng {HienThi.MaNguoiDung(id)}. Thông tin cá nhân đã được ẩn và tài khoản đã bị khóa.",
            KetQuaXoaHoSo.DaXoaTruocDo => $"Hồ sơ người dùng {HienThi.MaNguoiDung(id)} đã được xóa trước đó.",
            KetQuaXoaHoSo.LaAdmin => "Không thể xóa hồ sơ của quản trị viên.",
            _ => "Không thể xóa hồ sơ."
        };
        TempData["Loai"] = ketQua switch
        {
            KetQuaXoaHoSo.ThanhCong => "success",
            KetQuaXoaHoSo.DaXoaTruocDo => "info",
            _ => "danger"
        };
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiKhoa(int id)
    {
        var nd = await Db.nguoi_dungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (nd.vai_tro == VaiTroNguoiDung.Admin)
        {
            TempData["ThongBao"] = "Không thể khóa tài khoản quản trị viên.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NguoiDung));
        }
        if (XoaHoSoService.LaDaXoa(nd))
        {
            TempData["ThongBao"] = "Hồ sơ này đã bị xóa, không thể khóa/mở khóa.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }
        if (nd.trang_thai == TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = "Tài khoản đang chờ duyệt — hãy dùng nút Duyệt hoặc Từ chối.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }
        nd.trang_thai = nd.trang_thai == TrangThaiTaiKhoan.HoatDong ? TrangThaiTaiKhoan.BiKhoa : TrangThaiTaiKhoan.HoatDong;
        nd.ngay_cap_nhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = nd.trang_thai == TrangThaiTaiKhoan.BiKhoa
            ? $"Đã khóa tài khoản {HienThi.MaNguoiDung(nd.ma_nguoi_dung)} — '{nd.ho_ten}'."
            : $"Đã mở khóa tài khoản {HienThi.MaNguoiDung(nd.ma_nguoi_dung)} — '{nd.ho_ten}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DatLaiMatKhau(int id)
    {
        var nd = await Db.nguoi_dungs.FindAsync(id);
        if (nd == null) return NotFound();
        if (XoaHoSoService.LaDaXoa(nd))
        {
            TempData["ThongBao"] = "Hồ sơ này đã bị xóa, không thể đặt lại mật khẩu.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NguoiDung));
        }
        nd.mat_khau = _matKhau.Bam("123456");
        nd.ngay_cap_nhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã đặt lại mật khẩu tài khoản {HienThi.MaNguoiDung(nd.ma_nguoi_dung)} — '{nd.ho_ten}' thành '123456'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>Tạo tài khoản nhân viên (gán vào một cửa hàng).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoNhanVien(string hoTen, string email, string matKhau, int maCuaHang,
        string vaiTro, string? soDienThoai, string? cccd, DateOnly? ngayVaoLam)
    {
        hoTen = hoTen?.Trim() ?? ""; email = email?.Trim().ToLower() ?? ""; matKhau ??= "";
        if (string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(email) || matKhau.Length < 6)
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
        if (await Db.nguoi_dungs.AnyAsync(x => x.email == email))
        {
            TempData["ThongBao"] = "Email đã tồn tại.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NguoiDung));
        }

        var nd = new NguoiDung
        {
            ho_ten = hoTen, email = email, mat_khau = _matKhau.Bam(matKhau),
            so_dien_thoai = soDienThoai?.Trim(), vai_tro = vaiTro,
            trang_thai = TrangThaiTaiKhoan.HoatDong, ngay_tao = DateTime.Now
        };
        Db.nguoi_dungs.Add(nd);
        await Db.SaveChangesAsync();

        Db.nhan_viens.Add(new NhanVien
        {
            ma_nhan_vien = nd.ma_nguoi_dung,
            ma_cua_hang = maCuaHang,
            chuc_vu = vaiTro,
            cccd = cccd?.Trim(),
            ngay_vao_lam = ngayVaoLam.HasValue ? ngayVaoLam.Value.ToDateTime(TimeOnly.MinValue) : DateTime.Today,
            trang_thai = TrangThaiNhanVien.DangLam
        });
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã tạo nhân viên {HienThi.MaNhanVien(nd.ma_nguoi_dung)} — '{nd.ho_ten}' cho cửa hàng {HienThi.MaCuaHang(maCuaHang)}.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NguoiDung));
    }

    /// <summary>Tạo tài khoản nhà cung cấp.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaoNhaCungCap(string hoTen, string email, string matKhau, string tenNhaCungCap,
        string? xuatXu, string? soDienThoai, string? loaiNhaCungCap)
    {
        hoTen = hoTen?.Trim() ?? ""; email = email?.Trim().ToLower() ?? ""; matKhau ??= "";
        if (string.IsNullOrEmpty(hoTen) || string.IsNullOrEmpty(email) || matKhau.Length < 6 || string.IsNullOrEmpty(tenNhaCungCap))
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
        if (await Db.nguoi_dungs.AnyAsync(x => x.email == email))
        {
            TempData["ThongBao"] = "Email đã tồn tại.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(NhaCungCap));
        }

        var nd = new NguoiDung
        {
            ho_ten = hoTen, email = email, mat_khau = _matKhau.Bam(matKhau),
            so_dien_thoai = soDienThoai?.Trim(), vai_tro = VaiTroNguoiDung.NhaCungCap,
            trang_thai = TrangThaiTaiKhoan.HoatDong, ngay_tao = DateTime.Now
        };
        Db.nguoi_dungs.Add(nd);
        await Db.SaveChangesAsync();

        Db.nha_cung_caps.Add(new NhaCungCap
        {
            ma_nha_cung_cap = nd.ma_nguoi_dung,
            ten_nha_cung_cap = tenNhaCungCap.Trim(),
            xuat_xu = xuatXu?.Trim(),
            loai_nha_cung_cap = loaiNhaCungCap!,
            trang_thai = TrangThaiNhaCungCap.DangHopTac
        });
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = $"Đã tạo nhà cung cấp {HienThi.MaNhaCungCap(nd.ma_nguoi_dung)} — '{tenNhaCungCap}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NhaCungCap));
    }

    // ================= Nhà cung cấp =================
    public async Task<IActionResult> NhaCungCap()
    {
        ViewBag.NhaCungCaps = await Db.nha_cung_caps
            .Include(n => n.nguoi_dung)
            .OrderBy(n => n.ma_nha_cung_cap)
            .ToListAsync();
        return View();
    }

    /// <summary>Chuyển trạng thái hợp tác của nhà cung cấp: đang hợp tác ↔ tạm ngừng.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiNhaCungCap(int id)
    {
        var ncc = await Db.nha_cung_caps
            .Include(n => n.nguoi_dung)
            .FirstOrDefaultAsync(n => n.ma_nha_cung_cap == id);
        if (ncc == null) return NotFound();

        if (XoaHoSoService.LaDaXoa(ncc.nguoi_dung))
        {
            TempData["ThongBao"] = "Hồ sơ nhà cung cấp này đã bị xóa, không thể thay đổi trạng thái hợp tác.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NhaCungCap));
        }

        if (ncc.nguoi_dung?.trang_thai == TrangThaiTaiKhoan.ChoDuyet)
        {
            TempData["ThongBao"] = "Nhà cung cấp đang chờ duyệt tài khoản — hãy duyệt hoặc từ chối ở mục Người dùng.";
            TempData["Loai"] = "warning";
            return RedirectToAction(nameof(NhaCungCap));
        }

        ncc.trang_thai = ncc.trang_thai == TrangThaiNhaCungCap.DangHopTac
            ? TrangThaiNhaCungCap.TamNgung
            : TrangThaiNhaCungCap.DangHopTac;
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = ncc.trang_thai == TrangThaiNhaCungCap.TamNgung
            ? $"Đã ngừng hợp tác với nhà cung cấp {HienThi.MaNhaCungCap(ncc.ma_nha_cung_cap)} — '{ncc.ten_nha_cung_cap}'."
            : $"Đã hợp tác lại với nhà cung cấp {HienThi.MaNhaCungCap(ncc.ma_nha_cung_cap)} — '{ncc.ten_nha_cung_cap}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(NhaCungCap));
    }

    // ================= Cửa hàng =================
    public async Task<IActionResult> CuaHang()
    {
        ViewBag.CuaHangs = await Db.cua_hangs
            .Select(c => new { c.ma_cua_hang, c.ten_cua_hang, c.dia_chi, c.so_dien_thoai, c.trang_thai, so_nv = c.nhan_viens.Count })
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
        var chMoi = new CuaHang { ten_cua_hang = tenCuaHang.Trim(), dia_chi = diaChi.Trim(), so_dien_thoai = soDienThoai?.Trim() };
        Db.cua_hangs.Add(chMoi);
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã thêm cửa hàng {HienThi.MaCuaHang(chMoi.ma_cua_hang)} — '{chMoi.ten_cua_hang}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(CuaHang));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiCuaHang(int id)
    {
        var ch = await Db.cua_hangs.FindAsync(id);
        if (ch == null) return NotFound();
        ch.trang_thai = ch.trang_thai == TrangThaiCuaHang.HoatDong ? TrangThaiCuaHang.TamNgung : TrangThaiCuaHang.HoatDong;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = ch.trang_thai == TrangThaiCuaHang.HoatDong
            ? $"Đã mở lại cửa hàng {HienThi.MaCuaHang(ch.ma_cua_hang)} — '{ch.ten_cua_hang}'."
            : $"Đã tạm ngừng cửa hàng {HienThi.MaCuaHang(ch.ma_cua_hang)} — '{ch.ten_cua_hang}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(CuaHang));
    }

    // ================= Danh mục =================
    public async Task<IActionResult> DanhMuc()
    {
        ViewBag.DanhMucs = await Db.danh_muc_san_phams
            .Select(d => new { d.ma_danh_muc, d.ten_danh_muc, d.mo_ta, so_sp = d.san_phams.Count }).ToListAsync();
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
        DanhMucSanPham dmLuu;
        if (maDanhMuc.HasValue && maDanhMuc.Value > 0)
        {
            var dm = await Db.danh_muc_san_phams.FindAsync(maDanhMuc.Value);
            if (dm == null) return NotFound();
            dm.ten_danh_muc = tenDanhMuc.Trim();
            dm.mo_ta = moTa;
            dmLuu = dm;
        }
        else
        {
            dmLuu = new DanhMucSanPham { ten_danh_muc = tenDanhMuc.Trim(), mo_ta = moTa };
            Db.danh_muc_san_phams.Add(dmLuu);
        }
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã lưu danh mục {HienThi.MaDanhMuc(dmLuu.ma_danh_muc)} — '{dmLuu.ten_danh_muc}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DanhMuc));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaDanhMuc(int id)
    {
        var dm = await Db.danh_muc_san_phams.Include(d => d.san_phams).FirstOrDefaultAsync(d => d.ma_danh_muc == id);
        if (dm == null) return NotFound();
        if (dm.san_phams.Count > 0)
        {
            TempData["ThongBao"] = $"Không thể xóa danh mục {HienThi.MaDanhMuc(dm.ma_danh_muc)} — '{dm.ten_danh_muc}': còn {dm.san_phams.Count} sản phẩm.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(DanhMuc));
        }
        Db.danh_muc_san_phams.Remove(dm);
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = $"Đã xóa danh mục {HienThi.MaDanhMuc(dm.ma_danh_muc)} — '{dm.ten_danh_muc}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DanhMuc));
    }

    // ================= Sản phẩm =================
    public async Task<IActionResult> SanPham(string? q, int? dm, string? tt)
    {
        var query = Db.san_phams.Include(p => p.danh_muc)
            .Include(p => p.hinh_anhs).Include(p => p.ton_khos).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.ten_san_pham.Contains(q.Trim()));
        if (dm.HasValue) query = query.Where(p => p.ma_danh_muc == dm);
        if (!string.IsNullOrEmpty(tt)) query = query.Where(p => p.trang_thai == tt);
        ViewBag.SanPhams = await query.OrderBy(p => p.ma_san_pham).ToListAsync();
        ViewBag.DanhMucs = await Db.danh_muc_san_phams.ToListAsync();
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
        var phieu = await Db.phieu_nhap_khos.Include(p => p.cua_hang)
            .Where(p => p.trang_thai == TrangThaiPhieuNhap.HoanThanh && p.ngay_xac_nhan_nhap != null
                        && p.chi_tiets.Any(c => c.ma_san_pham == maSanPham && c.so_luong_thuc_nhan > 0))
            .OrderByDescending(p => p.ngay_xac_nhan_nhap)
            .FirstOrDefaultAsync();
        return (phieu?.ngay_xac_nhan_nhap, phieu?.ma_phieu_nhap, phieu?.cua_hang?.ten_cua_hang);
    }

    [HttpGet]
    public async Task<IActionResult> SanPhamForm(int? id)
    {
        ViewBag.DanhMucs = await Db.danh_muc_san_phams.ToListAsync();
        if (id.HasValue)
        {
            var sp = await Db.san_phams.Include(p => p.hinh_anhs).FirstOrDefaultAsync(p => p.ma_san_pham == id);
            if (sp == null) return NotFound();
            var (ngayNhapKho, maPhieu, cuaHang) = await NgayNhapThucTe(sp.ma_san_pham);
            ViewBag.NgayNhapKho = ngayNhapKho;
            ViewBag.PhieuNhapNguon = maPhieu;
            ViewBag.CuaHangNhap = cuaHang;
            return View(sp);
        }
        ViewBag.NgayNhapKho = (DateTime?)DateTime.Today;
        ViewBag.PhieuNhapNguon = null;
        ViewBag.CuaHangNhap = null;
        return View(new SanPham { trang_thai = TrangThaiSanPham.DangBan, don_vi_tinh = "kg", gia_ban = 0 });
    }

    // Xem trước sản phẩm trước khi lưu (không ghi gì vào CSDL)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XemTruocSanPham(int? maSanPham, int maDanhMuc, string? tenSanPham, string? moTa,
        string? cachBaoQuan, string? donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        bool laHuuCo, string? trangThai, string? danhSachHinh)
    {
        var laSua = maSanPham.HasValue && maSanPham.Value > 0;
        SanPham? spCu = null;
        if (laSua)
        {
            spCu = await Db.san_phams.AsNoTracking().FirstOrDefaultAsync(p => p.ma_san_pham == maSanPham!.Value);
            if (spCu == null) return NotFound();
        }
        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0 trước khi xem trước.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var hanSuDungVal = ParseDate(hanSuDung);

        // Ngày nhập luôn lấy theo lần nhân viên kho / cửa hàng trưởng xác nhận nhận hàng gần nhất
        var (ngayNhapKho, _, _) = await NgayNhapThucTe(laSua ? maSanPham!.Value : 0);
        DateTime? ngayNhapHienThi = ngayNhapKho;
        if (!ngayNhapHienThi.HasValue && laSua) ngayNhapHienThi = spCu!.ngay_nhap;
        if (!ngayNhapHienThi.HasValue) ngayNhapHienThi = DateTime.Today;

        var trangThaiMoi = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        var loiNgay = HanSuDung.KiemTraNgay(ngayNhapHienThi, hanSuDungVal, ngayNhapHienThi, spCu?.han_su_dung);
        if (loiNgay != null)
        {
            TempData["ThongBao"] = loiNgay;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }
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
            ngay_nhap = ngayNhapHienThi,
            han_su_dung = hanSuDungVal,
            la_huu_co = laHuuCo,
            trang_thai = trangThaiMoi
        };

        ViewBag.HinhAnhs = DanhSachHinh.Tach(danhSachHinh);
        ViewBag.TenDanhMuc = danhMuc?.ten_danh_muc ?? "—";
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
        var laSua = maSanPham.HasValue && maSanPham.Value > 0;
        if (string.IsNullOrWhiteSpace(tenSanPham) || giaBan <= 0 || string.IsNullOrWhiteSpace(donViTinh))
        {
            TempData["ThongBao"] = "Vui lòng nhập tên sản phẩm, đơn vị tính và giá bán > 0.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        DateTime? ParseDate(string? s) => DateOnly.TryParse(s, out var d) ? d.ToDateTime(TimeOnly.MinValue) : null;

        var hanSuDungVal = ParseDate(hanSuDung);

        SanPham? spCu = null;
        if (laSua)
        {
            spCu = await Db.san_phams.Include(p => p.hinh_anhs)
                .FirstOrDefaultAsync(p => p.ma_san_pham == maSanPham!.Value);
            if (spCu == null) return NotFound();
        }

        // Ngày nhập không cho nhập tay: lấy theo lần nhân viên kho / cửa hàng trưởng xác nhận nhận hàng gần nhất
        var (ngayNhapKho, _, _) = await NgayNhapThucTe(laSua ? maSanPham!.Value : 0);
        var ngayNhapHieuLuc = ngayNhapKho ?? spCu?.ngay_nhap ?? DateTime.Today;

        var trangThaiMoi = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        var loiNgay = HanSuDung.KiemTraNgay(ngayNhapHieuLuc, hanSuDungVal, ngayNhapHieuLuc, spCu?.han_su_dung);
        if (loiNgay != null)
        {
            TempData["ThongBao"] = loiNgay;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }
        var loiHsd = HanSuDung.KiemTraLuuSanPham(hanSuDungVal, spCu?.han_su_dung, trangThaiMoi);
        if (loiHsd != null)
        {
            TempData["ThongBao"] = loiHsd;
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPhamForm), laSua ? new { id = maSanPham } : null);
        }

        SanPham sp;
        if (spCu != null)
        {
            sp = spCu;
            sp.ngay_cap_nhat = DateTime.Now;
        }
        else
        {
            sp = new SanPham { ngay_tao = DateTime.Now };
            Db.san_phams.Add(sp);
        }

        sp.ma_danh_muc = maDanhMuc;
        sp.ten_san_pham = tenSanPham.Trim();
        sp.mo_ta = moTa;
        sp.cach_bao_quan = cachBaoQuan;
        sp.don_vi_tinh = donViTinh.Trim();
        sp.gia_ban = giaBan;
        sp.ngay_nhap = ngayNhapHieuLuc;
        sp.han_su_dung = hanSuDungVal;
        sp.la_huu_co = laHuuCo;
        sp.trang_thai = trangThaiMoi;
        await Db.SaveChangesAsync();

        // Cập nhật danh sách hình (mỗi dòng 1 đường dẫn, ảnh đầu tiên là ảnh chính)
        if (danhSachHinh != null)
        {
            var duongDans = DanhSachHinh.Tach(danhSachHinh);
            var cu = sp.hinh_anhs.OrderBy(h => h.ma_hinh_anh).ToList();
            // Chỉ xóa/thêm lại khi danh sách hoặc thứ tự ảnh thay đổi (để nút "Đặt ảnh chính" có tác dụng)
            if (!cu.Select(h => h.duong_dan_hinh_anh).SequenceEqual(duongDans))
            {
                Db.hinh_anh_san_phams.RemoveRange(cu);
                sp.hinh_anhs.Clear();
                foreach (var dd in duongDans)
                    sp.hinh_anhs.Add(new HinhAnhSanPham { duong_dan_hinh_anh = dd });
                await Db.SaveChangesAsync();
            }
        }

        TempData["ThongBao"] = $"Đã lưu sản phẩm {HienThi.MaSanPham(sp.ma_san_pham)} — '{sp.ten_san_pham}'.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(SanPham));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DoiTrangThaiSanPham(int id)
    {
        var sp = await Db.san_phams.FindAsync(id);
        if (sp == null) return NotFound();
        var trangThaiMoi = sp.trang_thai == TrangThaiSanPham.DangBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;
        if (trangThaiMoi == TrangThaiSanPham.DangBan && sp.da_het_han)
        {
            TempData["ThongBao"] = $"Sản phẩm {HienThi.MaSanPham(sp.ma_san_pham)} — '{sp.ten_san_pham}' đã hết hạn sử dụng. "
                + "Vui lòng cập nhật hạn sử dụng mới trước khi bật bán lại.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPham));
        }
        sp.trang_thai = trangThaiMoi;
        sp.ngay_cap_nhat = DateTime.Now;
        await Db.SaveChangesAsync();
        TempData["ThongBao"] = sp.trang_thai == TrangThaiSanPham.DangBan ? $"Đã bật bán lại sản phẩm {HienThi.MaSanPham(sp.ma_san_pham)}." : $"Đã ngừng bán sản phẩm {HienThi.MaSanPham(sp.ma_san_pham)}.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(SanPham));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaSanPham(int id)
    {
        var sp = await Db.san_phams
            .Include(p => p.hinh_anhs)
            .FirstOrDefaultAsync(p => p.ma_san_pham == id);
        if (sp == null) return NotFound();

        // Giữ lịch sử đơn hàng / phiếu nhập: sản phẩm đã phát sinh giao dịch thì chỉ ngưng bán.
        var daBan = await Db.chi_tiet_don_hangs.AnyAsync(c => c.ma_san_pham == id);
        var daNhap = await Db.chi_tiet_phieu_nhaps.AnyAsync(c => c.ma_san_pham == id);
        if (daBan || daNhap)
        {
            TempData["ThongBao"] = $"Không thể xóa {HienThi.MaSanPham(sp.ma_san_pham)} — '{sp.ten_san_pham}' vì sản phẩm đã có trong "
                + (daBan ? "đơn hàng" : "phiếu nhập") + ". Hãy dùng nút Ngưng bán.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(SanPham));
        }

        try
        {
            Db.san_phams.Remove(sp);
            await Db.SaveChangesAsync();
            TempData["ThongBao"] = $"Đã xóa sản phẩm {HienThi.MaSanPham(sp.ma_san_pham)} — '{sp.ten_san_pham}'.";
            TempData["Loai"] = "success";
        }
        catch (DbUpdateException)
        {
            TempData["ThongBao"] = $"Không thể xóa {HienThi.MaSanPham(sp.ma_san_pham)} — '{sp.ten_san_pham}' vì sản phẩm đang được dữ liệu khác sử dụng. Hãy dùng nút Ngưng bán.";
            TempData["Loai"] = "danger";
        }
        return RedirectToAction(nameof(SanPham));
    }

    // ================= Đơn hàng / thanh toán =================
    public async Task<IActionResult> DonHang(int? ch, string? tt, int trang = 1, string? tim = null, DateTime? ngay = null)
    {
        const int SO_DONG = 15;
        var q = Db.don_hangs.Include(d => d.nguoi_dung).Include(d => d.cua_hang).Include(d => d.thanh_toan).AsQueryable();
        if (ch.HasValue) q = q.Where(d => d.ma_cua_hang == ch);
        q = q.LocDon(tim, ngay);
        ViewBag.DemDon = await q.DemTrangThai();
        if (!string.IsNullOrEmpty(tt)) q = q.Where(d => d.trang_thai == tt);
        var soTrang = Math.Max(1, (int)Math.Ceiling(await q.CountAsync() / (double)SO_DONG));
        trang = Math.Clamp(trang, 1, soTrang);
        ViewBag.Dons = await q.OrderByDescending(d => d.ngay_dat).Skip((trang - 1) * SO_DONG).Take(SO_DONG).ToListAsync();
        ViewBag.CuaHangs = await Db.cua_hangs.ToListAsync();
        ViewBag.Ch = ch; ViewBag.Tt = tt; ViewBag.Trang = trang; ViewBag.SoTrang = soTrang;
        return View();
    }

    public async Task<IActionResult> DonHangChiTiet(int id)
    {
        var don = await Db.don_hangs
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(p => p.hinh_anhs)
            .Include(d => d.dia_chi).Include(d => d.thanh_toan).ThenInclude(t => t!.nguoi_xac_nhan)
            .Include(d => d.nguoi_dung).Include(d => d.cua_hang)
            .FirstOrDefaultAsync(d => d.ma_don_hang == id);
        if (don == null) return NotFound();
        return View(don);
    }

    // Admin chỉ giám sát đơn hàng: xem danh sách và chi tiết, không đổi trạng thái / xác nhận thanh toán
    // (các thao tác đó thuộc cửa hàng trưởng và nhân viên bán hàng ở khu NhanVien)

    public async Task<IActionResult> ThanhToan(string? tt, string? pt)
    {
        var q = Db.thanh_toans.Include(t => t.don_hang).ThenInclude(d => d!.cua_hang).AsQueryable();
        if (!string.IsNullOrEmpty(tt)) q = q.Where(t => t.trang_thai == tt);
        if (!string.IsNullOrEmpty(pt)) q = q.Where(t => t.phuong_thuc == pt);
        ViewBag.ThanhToans = await q.OrderByDescending(t => t.ngay_thanh_toan).ToListAsync();
        ViewBag.Tt = tt; ViewBag.Pt = pt;
        return View();
    }

    // ================= Phiếu nhập =================
    public async Task<IActionResult> PhieuNhap(string? tt)
    {
        var q = Db.phieu_nhap_khos
            .Include(p => p.cua_hang).Include(p => p.nha_cung_cap)
            .Include(p => p.nhan_vien_tao).ThenInclude(n => n.nguoi_dung)
            .Include(p => p.nhan_vien_kho).ThenInclude(n => n!.nguoi_dung).AsQueryable();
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
            .Include(p => p.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(sp => sp.hinh_anhs)
            .FirstOrDefaultAsync(p => p.ma_phieu_nhap == id);
        if (phieu == null) return NotFound();
        return View(phieu);
    }

    // ================= Đánh giá =================
    public async Task<IActionResult> DanhGia()
    {
        ViewBag.DanhGias = await Db.danh_gia_san_phams
            .Include(g => g.nguoi_dung).Include(g => g.san_pham).ThenInclude(p => p.hinh_anhs)
            .OrderByDescending(g => g.ngay_danh_gia).ToListAsync();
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
