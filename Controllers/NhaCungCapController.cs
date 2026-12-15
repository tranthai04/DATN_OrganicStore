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

    private int MaNcc => User.MaNhaCungCap() ?? 0;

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
            .Include(p => p.ChiTiets).ThenInclude(c => c.SanPham).ThenInclude(p => p.HinhAnhs)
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
    public async Task<IActionResult> KhoHang(string? q)
    {
        var ncc = await Db.NhaCungCaps.FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.LoaiNhaCungCap).ToList();
        var sanPhamQuery = Db.SanPhams
            .Where(p => danhMucIds.Contains(p.MaDanhMuc));
        if (!string.IsNullOrWhiteSpace(q))
            sanPhamQuery = sanPhamQuery.Where(p => p.TenSanPham.Contains(q.Trim()));

        ViewBag.SanPhams = await sanPhamQuery
            .OrderBy(p => p.MaDanhMuc).ThenBy(p => p.TenSanPham)
            .Select(p => new
            {
                p.MaSanPham,
                p.TenSanPham,
                p.DonViTinh,
                p.MaDanhMuc,
                TenDanhMuc = p.DanhMuc.TenDanhMuc,
                HinhAnh = p.HinhAnhs.OrderBy(h => h.MaHinhAnh)
                    .Select(h => h.DuongDanHinhAnh).FirstOrDefault()
            })
            .ToListAsync();

        var ton = await Db.TonKhoNhaCungCaps
            .Where(t => t.MaNhaCungCap == MaNcc)
            .ToListAsync();
        ViewBag.Ton = ton.ToDictionary(t => t.MaSanPham, t => t.SoLuong);
        ViewBag.NgayCapNhat = ton.Count == 0 ? null : ton.Max(t => t.NgayCapNhat);
        ViewBag.TuKhoa = q;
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

    // ---------- Đăng tin / cập nhật sản phẩm cung cấp ----------
    /// <summary>
    /// Nhà cung cấp chỉ được đăng sản phẩm thuộc nhóm hàng của loại hình mình.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> SanPhamForm(int? id)
    {
        var ncc = await Db.NhaCungCaps.FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.LoaiNhaCungCap).ToList();
        ViewBag.Ncc = ncc;
        ViewBag.DanhMucs = await Db.DanhMucSanPhams
            .Where(d => danhMucIds.Contains(d.MaDanhMuc))
            .OrderBy(d => d.TenDanhMuc)
            .ToListAsync();

        if (id.HasValue)
        {
            var sp = await Db.SanPhams.Include(p => p.HinhAnhs)
                .FirstOrDefaultAsync(p => p.MaSanPham == id && danhMucIds.Contains(p.MaDanhMuc));
            if (sp == null) return NotFound();
            return View(sp);
        }

        return View(new SanPham
        {
            MaDanhMuc = danhMucIds.FirstOrDefault(),
            TrangThai = TrangThaiSanPham.DangBan,
            DonViTinh = "kg",
            GiaBan = 0
        });
    }

    // Xem trước sản phẩm trước khi đăng / lưu (không ghi gì vào CSDL)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> XemTruocSanPham(int? maSanPham, int maDanhMuc, string? tenSanPham, string? moTa,
        string? cachBaoQuan, string? donViTinh, decimal giaBan, string? ngayNhap, string? hanSuDung,
        string? laHuuCo, string? trangThai, string? danhSachHinh)
    {
        var ncc = await Db.NhaCungCaps.FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        var laSua = maSanPham.HasValue && maSanPham.Value > 0;
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.LoaiNhaCungCap).ToList();
        if (!danhMucIds.Contains(maDanhMuc))
        {
            TempData["ThongBao"] = $"Nhà cung cấp loại “{LoaiNhaCungCap.Ten(ncc.LoaiNhaCungCap)}” chỉ được đăng sản phẩm thuộc nhóm: {LoaiNhaCungCap.NhomHang(ncc.LoaiNhaCungCap)}.";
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
            NgayNhap = ngayNhapVal,
            HanSuDung = hanSuDungVal,
            LaHuuCo = laHuuCo == "co",
            TrangThai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan
        };

        ViewBag.HinhAnhs = DanhSachHinh.Tach(danhSachHinh);
        ViewBag.TenDanhMuc = danhMuc?.TenDanhMuc ?? "—";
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
        var ncc = await Db.NhaCungCaps.FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        // Chặn tuyệt đối việc đăng sản phẩm ngoài nhóm hàng được phép của nhà cung cấp.
        var danhMucIds = LoaiNhaCungCap.DanhMucIds(ncc.LoaiNhaCungCap).ToList();
        if (!danhMucIds.Contains(maDanhMuc))
        {
            TempData["ThongBao"] = $"Nhà cung cấp loại “{LoaiNhaCungCap.Ten(ncc.LoaiNhaCungCap)}” chỉ được đăng sản phẩm thuộc nhóm: {LoaiNhaCungCap.NhomHang(ncc.LoaiNhaCungCap)}.";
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
            var spEdit = await Db.SanPhams.Include(p => p.HinhAnhs)
                .FirstOrDefaultAsync(p => p.MaSanPham == maSanPham.Value && danhMucIds.Contains(p.MaDanhMuc));
            if (spEdit == null) return NotFound();
            sp = spEdit;
            sp.NgayCapNhat = DateTime.Now;
            TempData["ThongBao"] = "Đã cập nhật thông tin sản phẩm cung cấp.";
        }
        else
        {
            sp = new SanPham
            {
                NgayTao = DateTime.Now,
                NgayNhap = DateTime.Today,
                TrangThai = TrangThaiSanPham.DangBan
            };
            Db.SanPhams.Add(sp);
            TempData["ThongBao"] = "Đã đăng sản phẩm mới.";
        }

        sp.MaDanhMuc = maDanhMuc;
        sp.TenSanPham = tenSanPham.Trim();
        sp.MoTa = moTa;
        sp.CachBaoQuan = cachBaoQuan;
        sp.DonViTinh = donViTinh.Trim();
        sp.GiaBan = giaBan;
        sp.NgayNhap = ngayNhapVal ?? sp.NgayNhap;
        sp.HanSuDung = hanSuDungVal;
        sp.LaHuuCo = string.IsNullOrWhiteSpace(laHuuCo) ? sp.LaHuuCo : laHuuCo == "co";
        sp.TrangThai = trangThai == TrangThaiSanPham.NgungBan ? TrangThaiSanPham.NgungBan : TrangThaiSanPham.DangBan;

        // Đồng bộ hình ảnh: giữ đúng thứ tự người dùng chọn (ảnh đầu tiên là ảnh chính),
        // ảnh bị bấm xóa sẽ được gỡ khỏi sản phẩm.
        if (danhSachHinh != null)
        {
            var duongDans = DanhSachHinh.Tach(danhSachHinh);
            var cu = sp.HinhAnhs.OrderBy(h => h.MaHinhAnh).ToList();
            if (!cu.Select(h => h.DuongDanHinhAnh).SequenceEqual(duongDans))
            {
                Db.HinhAnhSanPhams.RemoveRange(cu);
                sp.HinhAnhs.Clear();
                foreach (var duongDan in duongDans)
                    sp.HinhAnhs.Add(new HinhAnhSanPham { DuongDanHinhAnh = duongDan });
            }
        }

        await Db.SaveChangesAsync();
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
    public async Task<IActionResult> CapNhatHoSo(string soDienThoai, string diaChi)
    {
        var ncc = await Db.NhaCungCaps.Include(n => n.NguoiDung).FirstOrDefaultAsync(n => n.MaNhaCungCap == MaNcc);
        if (ncc == null) return NotFound();

        // Loại hình cung cấp do quản trị viên thiết lập (mỗi NCC cố định một nhóm hàng),
        // nhà cung cấp chỉ cập nhật thông tin liên hệ.
        ncc.NguoiDung.SoDienThoai = soDienThoai?.Trim();
        ncc.NguoiDung.DiaChi = diaChi?.Trim();
        ncc.NguoiDung.NgayCapNhat = DateTime.Now;

        await Db.SaveChangesAsync();
        TempData["ThongBao"] = "Đã cập nhật thông tin liên hệ.";
        TempData["Loai"] = "success";
        return RedirectToAction(nameof(HoSo));
    }
}
