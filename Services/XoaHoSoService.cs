using Microsoft.EntityFrameworkCore;
using Organic.Data;
using Organic.Models;

namespace Organic.Services;

/// <summary>Kết quả thao tác xóa hồ sơ (ẩn thông tin cá nhân, khóa tài khoản, giữ lịch sử).</summary>
public enum KetQuaXoaHoSo
{
    ThanhCong,
    DaXoaTruocDo,
    KhongTimThay,
    LaAdmin
}

/// <summary>
/// Xóa hồ sơ mềm: ẩn thông tin cá nhân, khóa tài khoản nhưng giữ lại dòng dữ liệu
/// để đơn hàng, phiếu nhập, đánh giá... không bị lỗi khóa ngoại.
/// </summary>
public class XoaHoSoService
{
    public const string TienToEmailDaXoa = "da-xoa-";
    public const string HauToEmailDaXoa = "@organic.invalid";
    public const string TenNguoiDungDaXoa = "Tài khoản đã xóa";
    public const string TenNhaCungCapDaXoa = "Nhà cung cấp đã xóa";
    private const string ThuMucAnhDaiDien = "/images/uploads/avatars/";

    private readonly AppDbContext _db;
    private readonly MatKhauService _matKhau;
    private readonly IWebHostEnvironment _moiTruong;
    private readonly ILogger<XoaHoSoService> _nhatKy;

    public XoaHoSoService(
        AppDbContext db,
        MatKhauService matKhau,
        IWebHostEnvironment moiTruong,
        ILogger<XoaHoSoService> nhatKy)
    {
        _db = db;
        _matKhau = matKhau;
        _moiTruong = moiTruong;
        _nhatKy = nhatKy;
    }

    /// <summary>Kiểm tra tài khoản đã bị xóa hồ sơ hay chưa (dựa vào email đánh dấu đã ẩn).</summary>
    public static bool LaDaXoa(NguoiDung? nd) => LaDaXoa(nd?.email);

    public static bool LaDaXoa(string? email)
    {
        var em = (email ?? "").Trim();
        return em.StartsWith(TienToEmailDaXoa, StringComparison.OrdinalIgnoreCase)
            && em.EndsWith(HauToEmailDaXoa, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Xóa hồ sơ của một tác nhân (không áp dụng cho admin).
    /// Trả về kết quả để controller hiển thị thông báo phù hợp.
    /// </summary>
    public async Task<KetQuaXoaHoSo> XoaAsync(int maNguoiDung)
    {
        var nd = await _db.nguoi_dungs
            .Include(x => x.nhan_vien)
            .Include(x => x.nha_cung_cap)
            .FirstOrDefaultAsync(x => x.ma_nguoi_dung == maNguoiDung);
        if (nd == null) return KetQuaXoaHoSo.KhongTimThay;
        if (nd.vai_tro == VaiTroNguoiDung.Admin) return KetQuaXoaHoSo.LaAdmin;
        if (LaDaXoa(nd)) return KetQuaXoaHoSo.DaXoaTruocDo;

        var anhDaiDienCu = nd.anh_dai_dien;

        // Ẩn toàn bộ thông tin cá nhân; email đổi sang địa chỉ giả để giải phóng email/SĐT/CCCD cũ.
        nd.ho_ten = TenNguoiDungDaXoa;
        nd.email = $"{TienToEmailDaXoa}{nd.ma_nguoi_dung}-{Guid.NewGuid():N}{HauToEmailDaXoa}";
        nd.mat_khau = _matKhau.Bam(Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
        nd.so_dien_thoai = null;
        nd.dia_chi = null;
        nd.ngay_sinh = null;
        nd.anh_dai_dien = null;
        nd.trang_thai = TrangThaiTaiKhoan.BiKhoa;
        nd.ngay_cap_nhat = DateTime.Now;

        if (nd.nhan_vien != null)
        {
            nd.nhan_vien.cccd = null;
            nd.nhan_vien.trang_thai = TrangThaiNhanVien.NghieViec;
        }
        if (nd.nha_cung_cap != null)
        {
            nd.nha_cung_cap.ten_nha_cung_cap = TenNhaCungCapDaXoa;
            nd.nha_cung_cap.xuat_xu = null;
            nd.nha_cung_cap.trang_thai = TrangThaiNhaCungCap.TamNgung;
        }

        // Giỏ hàng / yêu thích là dữ liệu cá nhân, không cần cho lịch sử nên xóa kèm.
        var tuongTacs = await _db.san_pham_nguoi_dungs
            .Where(x => x.ma_nguoi_dung == maNguoiDung)
            .ToListAsync();
        if (tuongTacs.Count > 0) _db.san_pham_nguoi_dungs.RemoveRange(tuongTacs);

        await _db.SaveChangesAsync();
        XoaTepAnhCu(anhDaiDienCu);

        _nhatKy.LogInformation("Đã xóa hồ sơ người dùng {MaNguoiDung} (vai trò {VaiTro})",
            maNguoiDung, nd.vai_tro);
        return KetQuaXoaHoSo.ThanhCong;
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
        catch (Exception ex)
        {
            _nhatKy.LogWarning(ex, "Không xóa được tệp ảnh đại diện {Tep}", tep);
        }
    }
}
