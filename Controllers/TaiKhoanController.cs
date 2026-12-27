using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>Đăng nhập, đăng ký, đăng xuất, hồ sơ, đơn hàng của tôi và lịch sử thanh toán.</summary>
public class TaiKhoanController : BaseController
{
    private const long AnhDaiDienToiDa = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] DuoiAnhDaiDien = { ".jpg", ".jpeg", ".png", ".webp" };
    private const string ThuMucAnhDaiDien = "/images/uploads/avatars/";

    private readonly MatKhauService _matKhau;
    private readonly IWebHostEnvironment _moiTruong;

    public TaiKhoanController(AppDbContext db, MatKhauService matKhau, IWebHostEnvironment moiTruong) : base(db)
    {
        _matKhau = matKhau;
        _moiTruong = moiTruong;
    }

    // ---------- Đăng nhập ----------
    [HttpGet]
    [AllowAnonymous]
    public IActionResult DangNhap(string? troVe)
    {
        if (User.DaDangNhap()) return RedirectToAction("Index", "Home");
        // Cookie middleware chuyển tới đây bằng ?ReturnUrl=... → dùng luôn làm trang quay về sau khi đăng nhập
        if (string.IsNullOrWhiteSpace(troVe)) troVe = Request.Query["ReturnUrl"].ToString();
        ViewBag.TroVe = string.IsNullOrWhiteSpace(troVe) ? null : troVe;
        return View();
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangNhap(FormDangNhap form, string? troVe)
    {
        ViewBag.TroVe = troVe;
        if (!ModelState.IsValid) return View(form);

        var nd = await Db.nguoi_dungs.FirstOrDefaultAsync(x => x.email == form.email.Trim().ToLower());
        if (nd == null || !_matKhau.KiemTra(form.mat_khau, nd.mat_khau))
        {
            ModelState.AddModelError(string.Empty, "Email hoặc mật khẩu không đúng.");
            return View(form);
        }
        if (nd.trang_thai == TrangThaiTaiKhoan.ChoDuyet)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đang chờ quản trị viên duyệt. Vui lòng thử lại sau.");
            return View(form);
        }
        if (nd.trang_thai != TrangThaiTaiKhoan.HoatDong)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
            return View(form);
        }

        // Nhân viên đã nghỉ việc / nhà cung cấp đã tạm ngừng hợp tác không được đăng nhập.
        if (VaiTroNguoiDung.LaNhanVien(nd.vai_tro))
        {
            var nv = await Db.nhan_viens.AsNoTracking()
                .FirstOrDefaultAsync(n => n.ma_nhan_vien == nd.ma_nguoi_dung);
            if (nv == null || nv.trang_thai != TrangThaiNhanVien.DangLam)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản nhân viên đã nghỉ việc hoặc không còn hoạt động. Vui lòng liên hệ cửa hàng.");
                return View(form);
            }
        }
        else if (nd.vai_tro == VaiTroNguoiDung.NhaCungCap)
        {
            var ncc = await Db.nha_cung_caps.AsNoTracking()
                .FirstOrDefaultAsync(n => n.ma_nha_cung_cap == nd.ma_nguoi_dung);
            if (ncc == null || ncc.trang_thai != TrangThaiNhaCungCap.DangHopTac)
            {
                ModelState.AddModelError(string.Empty, "Nhà cung cấp đang tạm ngừng hợp tác. Vui lòng liên hệ quản trị viên.");
                return View(form);
            }
        }

        await DangNhapCookie(nd);
        TempData["ThongBao"] = $"Xin chào, {nd.ho_ten}!";
        TempData["Loai"] = "success";

        // Tác nhân nội bộ → đưa về đúng khu làm việc
        if (!string.IsNullOrEmpty(troVe) && Url.IsLocalUrl(troVe)) return Redirect(troVe);
        return nd.vai_tro switch
        {
            VaiTroNguoiDung.Admin => RedirectToAction("TrangChu", "Admin"),
            VaiTroNguoiDung.CuaHangTruong or VaiTroNguoiDung.NhanVienBanHang or VaiTroNguoiDung.NhanVienKho
                => RedirectToAction("TrangChu", "NhanVien"),
            VaiTroNguoiDung.NhaCungCap => RedirectToAction("TrangChu", "NhaCungCap"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    // ---------- Đăng ký (khách hàng / nhà cung cấp / cửa hàng trưởng) ----------
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> DangKy()
    {
        if (User.DaDangNhap()) return RedirectToAction("Index", "Home");
        await NapDuLieuDangKy();
        return View(new FormDangKy());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangKy(FormDangKy form)
    {
        var email = form.email.Trim().ToLower();
        var sdt = ChuanHoaSoDienThoai(form.so_dien_thoai);
        form.email = email;
        form.so_dien_thoai = sdt;

        if (!ModelState.IsValid) return await TraVeFormDangKy(form);

        if (!SdtHopLe(sdt))
        {
            ModelState.AddModelError(nameof(FormDangKy.so_dien_thoai), "Số điện thoại phải gồm đúng 10 chữ số, bắt đầu bằng 0 (VD: 0912345678).");
            return await TraVeFormDangKy(form);
        }

        if (await Db.nguoi_dungs.AnyAsync(x => x.email == email))
        {
            ModelState.AddModelError(nameof(FormDangKy.email), "Email này đã được đăng ký.");
            return await TraVeFormDangKy(form);
        }

        if (await Db.nguoi_dungs.AnyAsync(x => x.so_dien_thoai == sdt))
        {
            ModelState.AddModelError(nameof(FormDangKy.so_dien_thoai), "Số điện thoại này đã được đăng ký.");
            return await TraVeFormDangKy(form);
        }

        var vaiTro = form.vai_tro_dang_ky;
        if (vaiTro != VaiTroNguoiDung.KhachHang && vaiTro != VaiTroNguoiDung.NhaCungCap && vaiTro != VaiTroNguoiDung.CuaHangTruong)
        {
            ModelState.AddModelError(nameof(FormDangKy.vai_tro_dang_ky), "Vai trò đăng ký không hợp lệ.");
            return await TraVeFormDangKy(form);
        }

        if (vaiTro == VaiTroNguoiDung.NhaCungCap && string.IsNullOrWhiteSpace(form.ten_nha_cung_cap))
        {
            ModelState.AddModelError(nameof(FormDangKy.ten_nha_cung_cap), "Vui lòng nhập tên nhà cung cấp.");
            return await TraVeFormDangKy(form);
        }

        if (vaiTro == VaiTroNguoiDung.NhaCungCap && !LoaiNhaCungCap.HopLe(form.loai_nha_cung_cap))
        {
            ModelState.AddModelError(nameof(FormDangKy.loai_nha_cung_cap), "Vui lòng chọn loại hình nhà cung cấp.");
            return await TraVeFormDangKy(form);
        }

        if (vaiTro == VaiTroNguoiDung.CuaHangTruong)
        {
            if (form.ma_cua_hang is not int maCh || !await Db.cua_hangs.AnyAsync(c => c.ma_cua_hang == maCh && c.trang_thai == TrangThaiCuaHang.HoatDong))
            {
                ModelState.AddModelError(nameof(FormDangKy.ma_cua_hang), "Vui lòng chọn cửa hàng đang hoạt động.");
                return await TraVeFormDangKy(form);
            }
            if (!string.IsNullOrWhiteSpace(form.cccd) && await Db.nhan_viens.AnyAsync(n => n.cccd == form.cccd.Trim()))
            {
                ModelState.AddModelError(nameof(FormDangKy.cccd), "CCCD này đã được dùng cho nhân viên khác.");
                return await TraVeFormDangKy(form);
            }
        }

        await using var tx = await Db.Database.BeginTransactionAsync();

        var laKhachHang = vaiTro == VaiTroNguoiDung.KhachHang;
        var nd = new NguoiDung
        {
            ho_ten = form.ho_ten.Trim(),
            email = email,
            mat_khau = _matKhau.Bam(form.mat_khau),
            so_dien_thoai = sdt,
            vai_tro = vaiTro,
            // Khách hàng dùng được ngay; nhà cung cấp / cửa hàng trưởng phải chờ duyệt.
            trang_thai = laKhachHang ? TrangThaiTaiKhoan.HoatDong : TrangThaiTaiKhoan.ChoDuyet,
            ngay_tao = DateTime.Now
        };
        Db.nguoi_dungs.Add(nd);
        await Db.SaveChangesAsync();

        if (vaiTro == VaiTroNguoiDung.NhaCungCap)
        {
            Db.nha_cung_caps.Add(new NhaCungCap
            {
                ma_nha_cung_cap = nd.ma_nguoi_dung,
                ten_nha_cung_cap = form.ten_nha_cung_cap!.Trim(),
                xuat_xu = form.xuat_xu?.Trim(),
                loai_nha_cung_cap = form.loai_nha_cung_cap!,
                trang_thai = TrangThaiNhaCungCap.DangHopTac
            });
        }
        else if (vaiTro == VaiTroNguoiDung.CuaHangTruong)
        {
            Db.nhan_viens.Add(new NhanVien
            {
                ma_nhan_vien = nd.ma_nguoi_dung,
                ma_cua_hang = form.ma_cua_hang!.Value,
                chuc_vu = "Cửa hàng trưởng",
                cccd = form.cccd?.Trim(),
                ngay_vao_lam = DateTime.Today,
                trang_thai = TrangThaiNhanVien.DangLam
            });
        }

        if (!laKhachHang) await Db.SaveChangesAsync();
        await tx.CommitAsync();

        if (laKhachHang)
        {
            await DangNhapCookie(nd);
            TempData["ThongBao"] = "Đăng ký thành công! Chúc bạn mua sắm vui vẻ.";
            TempData["Loai"] = "success";
            return RedirectToAction("Index", "Home");
        }

        TempData["ThongBao"] = vaiTro == VaiTroNguoiDung.NhaCungCap
            ? "Đăng ký nhà cung cấp thành công! Tài khoản đang chờ quản trị viên duyệt."
            : "Đăng ký cửa hàng trưởng thành công! Tài khoản đang chờ quản trị viên duyệt.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(DangNhap));
    }

    /// <summary>Kiểm tra nhanh email / số điện thoại khi khách đang nhập form đăng ký (gọi bằng AJAX).</summary>
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> KiemTraDangKy(string? email, string? soDienThoai)
    {
        var em = (email ?? "").Trim().ToLower();
        var sdt = ChuanHoaSoDienThoai(soDienThoai);
        var emailHopLe = em.Length > 0 && Regex.IsMatch(em, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        var sdtHopLe = SdtHopLe(sdt);
        var emailDaTonTai = emailHopLe && await Db.nguoi_dungs.AnyAsync(x => x.email == em);
        var sdtDaTonTai = sdtHopLe && await Db.nguoi_dungs.AnyAsync(x => x.so_dien_thoai == sdt);
        return Json(new
        {
            email_hop_le = emailHopLe,
            email_da_ton_tai = emailDaTonTai,
            sdt_hop_le = sdtHopLe,
            sdt_da_ton_tai = sdtDaTonTai
        });
    }

    /// <summary>Bỏ khoảng trắng đầu/cuối; số điện thoại chỉ được gồm đúng 10 chữ số.</summary>
    private static string ChuanHoaSoDienThoai(string? sdt) => (sdt ?? "").Trim();

    private static bool SdtHopLe(string sdt) => Regex.IsMatch(sdt, @"^0\d{9}$");

    /// <summary>Nạp danh sách cửa hàng đang hoạt động cho form đăng ký.</summary>
    private async Task NapDuLieuDangKy()
    {
        ViewBag.CuaHangs = await Db.cua_hangs
            .Where(c => c.trang_thai == TrangThaiCuaHang.HoatDong)
            .OrderBy(c => c.ma_cua_hang)
            .ToListAsync();
    }

    /// <summary>Trả lại form đăng ký kèm dữ liệu chọn khi có lỗi nhập liệu.</summary>
    private async Task<IActionResult> TraVeFormDangKy(FormDangKy form)
    {
        await NapDuLieuDangKy();
        return View(nameof(DangKy), form);
    }

    // ---------- Đăng xuất ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DangXuat()
    {
        // Giỏ hàng + yêu thích đã lưu theo tài khoản trong CSDL nên không bị mất khi đăng xuất.
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["ThongBao"] = "Đã đăng xuất.";
        TempData["Loai"] = "info";
        return RedirectToAction("Index", "Home");
    }

    // ---------- Hồ sơ ----------
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> HoSo()
    {
        var nd = await Db.nguoi_dungs.FindAsync(User.MaNguoiDung());
        if (nd == null) return NotFound();
        await NapThongTinHoSo(nd);
        return View(new FormHoSo
        {
            ho_ten = nd.ho_ten,
            so_dien_thoai = nd.so_dien_thoai,
            dia_chi = nd.dia_chi,
            ngay_sinh = nd.ngay_sinh.HasValue ? DateOnly.FromDateTime(nd.ngay_sinh.Value) : null
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HoSo(FormHoSo form, string? quayVe)
    {
        var nd = await Db.nguoi_dungs.FindAsync(User.MaNguoiDung());
        if (nd == null) return NotFound();
        if (!ModelState.IsValid)
        {
            if (!string.IsNullOrWhiteSpace(quayVe) && Url.IsLocalUrl(quayVe))
            {
                TempData["ThongBao"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                TempData["Loai"] = "danger";
                return Redirect(quayVe);
            }
            await NapThongTinHoSo(nd);
            return View(form);
        }

        nd.ho_ten = form.ho_ten.Trim();
        nd.so_dien_thoai = form.so_dien_thoai?.Trim();
        nd.dia_chi = form.dia_chi?.Trim();
        nd.ngay_sinh = form.ngay_sinh.HasValue ? form.ngay_sinh.Value.ToDateTime(TimeOnly.MinValue) : null;
        nd.ngay_cap_nhat = DateTime.Now;
        await Db.SaveChangesAsync();

        await DangNhapCookie(nd);   // cập nhật lại tên hiển thị
        TempData["ThongBao"] = "Đã cập nhật hồ sơ.";
        TempData["Loai"] = "success";
        return VeHoSo(quayVe);
    }

    /// <summary>Quay về trang hồ sơ đã gửi yêu cầu (khách: /TaiKhoan/HoSo, nhân viên: /NhanVien/HoSo…).</summary>
    private IActionResult VeHoSo(string? quayVe)
        => !string.IsNullOrWhiteSpace(quayVe) && Url.IsLocalUrl(quayVe)
            ? Redirect(quayVe)
            : RedirectToAction(nameof(HoSo));

    /// <summary>Nạp thông tin hiển thị ở đầu trang hồ sơ.</summary>
    private async Task NapThongTinHoSo(NguoiDung nd)
    {
        var maNd = nd.ma_nguoi_dung;
        ViewBag.MaNguoiDung = HienThi.MaNguoiDung(maNd);
        ViewBag.Email = nd.email;
        ViewBag.TenVaiTro = HienThi.NhanVaiTro(nd.vai_tro);
        ViewBag.NgayThamGia = nd.ngay_tao;
        ViewBag.AnhDaiDien = nd.anh_dai_dien;
        ViewBag.SoDonHang = await Db.don_hangs.CountAsync(d => d.ma_nguoi_dung == maNd);
        ViewBag.SoDonDaGiao = await Db.don_hangs.CountAsync(d => d.ma_nguoi_dung == maNd && d.trang_thai == TrangThaiDonHang.DaGiao);
    }

    // ---------- Ảnh đại diện ----------
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CapNhatAnhDaiDien(IFormFile? tep, string? quayVe)
    {
        var nd = await Db.nguoi_dungs.FindAsync(User.MaNguoiDung());
        if (nd == null) return NotFound();

        if (tep == null || tep.Length == 0)
        {
            TempData["ThongBao"] = "Chưa chọn ảnh đại diện.";
            TempData["Loai"] = "warning";
            return VeHoSo(quayVe);
        }
        if (tep.Length > AnhDaiDienToiDa)
        {
            TempData["ThongBao"] = "Ảnh quá lớn, vui lòng chọn ảnh dưới 5 MB.";
            TempData["Loai"] = "danger";
            return VeHoSo(quayVe);
        }

        var duoi = Path.GetExtension(tep.FileName).ToLowerInvariant();
        if (!DuoiAnhDaiDien.Contains(duoi) || !AnhDinhDang.LaAnhThatSu(tep, duoi))
        {
            TempData["ThongBao"] = "Chỉ nhận ảnh đại diện JPG, PNG hoặc WEBP hợp lệ.";
            TempData["Loai"] = "danger";
            return VeHoSo(quayVe);
        }

        var thuMuc = Path.Combine(ThuMucGoc(), "images", "uploads", "avatars");
        Directory.CreateDirectory(thuMuc);
        var tenTep = "av-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-"
                     + Guid.NewGuid().ToString("N")[..6] + duoi;
        await using (var luu = System.IO.File.Create(Path.Combine(thuMuc, tenTep)))
        {
            await tep.CopyToAsync(luu);
        }

        XoaTepAnhCu(nd.anh_dai_dien);
        nd.anh_dai_dien = ThuMucAnhDaiDien + tenTep;
        nd.ngay_cap_nhat = DateTime.Now;
        await Db.SaveChangesAsync();

        TempData["ThongBao"] = "Đã cập nhật ảnh đại diện.";
        TempData["Loai"] = "success";
        return VeHoSo(quayVe);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XoaAnhDaiDien(string? quayVe)
    {
        var nd = await Db.nguoi_dungs.FindAsync(User.MaNguoiDung());
        if (nd == null) return NotFound();

        if (!string.IsNullOrWhiteSpace(nd.anh_dai_dien))
        {
            XoaTepAnhCu(nd.anh_dai_dien);
            nd.anh_dai_dien = null;
            nd.ngay_cap_nhat = DateTime.Now;
            await Db.SaveChangesAsync();
            TempData["ThongBao"] = "Đã xóa ảnh đại diện.";
            TempData["Loai"] = "info";
        }
        else
        {
            TempData["ThongBao"] = "Bạn chưa có ảnh đại diện.";
            TempData["Loai"] = "info";
        }
        return VeHoSo(quayVe);
    }

    private string ThuMucGoc() => string.IsNullOrEmpty(_moiTruong.WebRootPath)
        ? Path.Combine(_moiTruong.ContentRootPath, "wwwroot")
        : _moiTruong.WebRootPath;

    /// <summary>Chỉ xóa tệp ảnh đại diện do hệ thống lưu, không đụng ảnh mẫu/ảnh khác.</summary>
    private void XoaTepAnhCu(string? duongDan)
    {
        if (string.IsNullOrWhiteSpace(duongDan)) return;
        if (!duongDan.StartsWith(ThuMucAnhDaiDien, StringComparison.OrdinalIgnoreCase)) return;
        var ten = Path.GetFileName(duongDan);
        if (string.IsNullOrWhiteSpace(ten)) return;
        var tep = Path.Combine(ThuMucGoc(), "images", "uploads", "avatars", ten);
        try
        {
            if (System.IO.File.Exists(tep)) System.IO.File.Delete(tep);
        }
        catch
        {
            // Không xóa được tệp cũ cũng không làm lỗi thao tác đổi ảnh
        }
    }

    // ---------- Đơn hàng của tôi ----------
    [Authorize]
    public async Task<IActionResult> DonHangCuaToi()
    {
        var dons = await Db.don_hangs
            .Include(d => d.cua_hang)
            .Include(d => d.chi_tiets)
            .Include(d => d.thanh_toan)
            .Where(d => d.ma_nguoi_dung == User.MaNguoiDung())
            .OrderByDescending(d => d.ngay_dat).ToListAsync();
        return View(dons);
    }

    [Authorize]
    public async Task<IActionResult> ChiTietDonHang(int id)
    {
        var don = await Db.don_hangs
            .Include(d => d.chi_tiets).ThenInclude(c => c.san_pham).ThenInclude(p => p.hinh_anhs)
            .Include(d => d.dia_chi)
            .Include(d => d.thanh_toan)
            .Include(d => d.cua_hang)
            .Include(d => d.nguoi_dung)
            .FirstOrDefaultAsync(d => d.ma_don_hang == id && d.ma_nguoi_dung == User.MaNguoiDung());
        if (don == null) return NotFound();

        // Đánh giá của khách cho các sản phẩm trong đơn (nếu đã đánh giá trước đó)
        var maNd = User.MaNguoiDung();
        var maSps = don.chi_tiets.Select(c => c.ma_san_pham).ToList();
        ViewBag.DanhGiaCuaToi = await Db.danh_gia_san_phams
            .Where(g => g.ma_nguoi_dung == maNd && maSps.Contains(g.ma_san_pham))
            .ToDictionaryAsync(g => g.ma_san_pham);
        return View(don);
    }

    /// <summary>Khách tự hủy đơn khi đơn còn chờ xử lý (hoàn tồn kho, hoàn tiền nếu đã thu).</summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HuyDonHang(int id)
    {
        var don = await Db.don_hangs
            .FirstOrDefaultAsync(d => d.ma_don_hang == id && d.ma_nguoi_dung == User.MaNguoiDung());
        if (don == null) return NotFound();

        if (don.trang_thai != TrangThaiDonHang.ChoXuLy)
        {
            TempData["ThongBao"] = "Chỉ có thể hủy đơn khi đơn đang chờ xử lý. Vui lòng liên hệ cửa hàng nếu cần hỗ trợ.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }

        var loi = await DonHangService.DoiTrangThai(Db, id, TrangThaiDonHang.DaHuy);
        TempData["ThongBao"] = string.IsNullOrEmpty(loi) ? $"Đã hủy đơn hàng {HienThi.MaDonHang(id)}." : loi;
        TempData["Loai"] = string.IsNullOrEmpty(loi) ? "success" : "danger";
        return RedirectToAction(nameof(ChiTietDonHang), new { id });
    }

    /// <summary>Khách xác nhận đã nhận được hàng: đơn "Đang giao" → "Đã giao", mở luôn phần đánh giá.</summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XacNhanNhanHang(int id)
    {
        var don = await Db.don_hangs
            .Include(d => d.thanh_toan)
            .FirstOrDefaultAsync(d => d.ma_don_hang == id && d.ma_nguoi_dung == User.MaNguoiDung());
        if (don == null) return NotFound();

        if (don.trang_thai != TrangThaiDonHang.DangGiao)
        {
            TempData["ThongBao"] = don.trang_thai == TrangThaiDonHang.DaGiao
                ? "Đơn hàng này đã được xác nhận nhận hàng trước đó."
                : "Chỉ có thể xác nhận nhận hàng khi đơn đang ở trạng thái “Đang giao”.";
            TempData["Loai"] = don.trang_thai == TrangThaiDonHang.DaGiao ? "info" : "danger";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }

        // Đơn chuyển khoản phải được xác nhận thanh toán trước khi chốt đã nhận hàng
        if (don.thanh_toan != null
            && don.thanh_toan.phuong_thuc == PhuongThucThanhToan.ChuyenKhoan
            && don.thanh_toan.trang_thai != TrangThaiThanhToan.ThanhCong)
        {
            TempData["ThongBao"] = $"Đơn chuyển khoản {HienThi.MaDonHang(id)} chưa được xác nhận thanh toán. Vui lòng chuyển đúng số tiền và nội dung {HienThi.MaDonHang(id)}, hoặc liên hệ cửa hàng để được hỗ trợ.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTietDonHang), new { id });
        }

        var loi = await DonHangService.DoiTrangThai(Db, id, TrangThaiDonHang.DaGiao, User.MaNguoiDung());
        TempData["ThongBao"] = loi.Length == 0
            ? $"Đã xác nhận nhận hàng đơn {HienThi.MaDonHang(id)}. Bạn có thể đánh giá sản phẩm ngay bên dưới."
            : loi;
        TempData["Loai"] = loi.Length == 0 ? "success" : "danger";
        return RedirectToAction(nameof(ChiTietDonHang), null, new { id }, "danh-gia");
    }

    /// <summary>Khách đánh giá / sửa đánh giá sản phẩm ngay từ trang chi tiết đơn hàng.</summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DanhGiaSanPham(FormDanhGia form, int maDonHang)
    {
        var don = await Db.don_hangs
            .Include(d => d.chi_tiets)
            .FirstOrDefaultAsync(d => d.ma_don_hang == maDonHang && d.ma_nguoi_dung == User.MaNguoiDung());
        if (don == null) return NotFound();

        if (don.trang_thai != TrangThaiDonHang.DaGiao)
        {
            TempData["ThongBao"] = don.trang_thai == TrangThaiDonHang.DaHuy
                ? "Đơn hàng đã hủy nên không thể đánh giá sản phẩm."
                : "Chỉ có thể đánh giá sản phẩm sau khi đơn hàng đã được giao.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTietDonHang), new { id = maDonHang });
        }
        if (!don.chi_tiets.Any(c => c.ma_san_pham == form.ma_san_pham))
        {
            TempData["ThongBao"] = "Sản phẩm không thuộc đơn hàng này.";
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTietDonHang), new { id = maDonHang });
        }
        if (!ModelState.IsValid)
        {
            TempData["ThongBao"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            TempData["Loai"] = "danger";
            return RedirectToAction(nameof(ChiTietDonHang), new { id = maDonHang });
        }

        var (ok, tb) = await DanhGiaService.DanhGia(Db, User.MaNguoiDung()!.Value, form.ma_san_pham, form.so_sao, form.noi_dung);
        TempData["ThongBao"] = tb;
        TempData["Loai"] = ok ? "success" : "danger";
        return RedirectToAction(nameof(ChiTietDonHang), null, new { id = maDonHang }, "danh-gia");
    }

    /// <summary>Khách phản hồi lại đánh giá của mình ngay từ trang chi tiết đơn hàng.</summary>
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PhanHoiDanhGia(int maDanhGia, int maDonHang, string? noiDung)
    {
        var (ok, tb) = await DanhGiaService.PhanHoiKhach(Db, maDanhGia, User.MaNguoiDung()!.Value, noiDung ?? "");
        TempData["ThongBao"] = tb;
        TempData["Loai"] = ok ? "success" : "danger";
        return RedirectToAction(nameof(ChiTietDonHang), null, new { id = maDonHang }, "danh-gia");
    }

    // ---------- Lịch sử thanh toán ----------
    [Authorize]
    public async Task<IActionResult> LichSuThanhToan()
    {
        var list = await Db.thanh_toans
            .Include(t => t.don_hang).ThenInclude(d => d!.cua_hang)
            .Where(t => t.don_hang!.ma_nguoi_dung == User.MaNguoiDung())
            .OrderByDescending(t => t.ngay_thanh_toan).ToListAsync();
        return View(list);
    }

    // ---------- Truy cập bị từ chối ----------
    [HttpGet]
    [AllowAnonymous] public IActionResult TruyCapTuChoi() => View();

    // ---------- Cookie ----------
    private async Task DangNhapCookie(NguoiDung nd)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, nd.ma_nguoi_dung.ToString()),
            new(ClaimTypes.Name, nd.ho_ten),
            new(ClaimTypes.Role, nd.vai_tro)
        };
        if (nd.vai_tro == VaiTroNguoiDung.NhaCungCap)
            claims.Add(new Claim("MaNhaCungCap", nd.ma_nguoi_dung.ToString()));
        if (VaiTroNguoiDung.LaNhanVien(nd.vai_tro))
        {
            var nv = await Db.nhan_viens.FindAsync(nd.ma_nguoi_dung);
            claims.Add(new Claim("MaCuaHang", (nv?.ma_cua_hang ?? 0).ToString()));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = true });
    }

}
