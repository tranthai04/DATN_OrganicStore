namespace Organic.Models;

/// <summary>cua_hang — một cửa hàng (chi nhánh) trong chuỗi.</summary>
public class CuaHang
{
    public int MaCuaHang { get; set; }
    public string TenCuaHang { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string TrangThai { get; set; } = TrangThaiCuaHang.HoatDong;

    public ICollection<NhanVien> NhanViens { get; set; } = new List<NhanVien>();
    public ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
    public ICollection<TonKho> TonKhos { get; set; } = new List<TonKho>();
    public ICollection<PhieuNhapKho> PhieuNhaps { get; set; } = new List<PhieuNhapKho>();
}

/// <summary>ton_kho — số lượng tồn của một sản phẩm TẠI MỘT cửa hàng.</summary>
public class TonKho
{
    public int MaCuaHang { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuongTon { get; set; }
    public DateTime NgayCapNhat { get; set; } = DateTime.Now;

    public CuaHang CuaHang { get; set; } = null!;
    public SanPham SanPham { get; set; } = null!;
}

/// <summary>
/// phieu_nhap_kho — phiếu nhập hàng của cửa hàng từ nhà cung cấp.
/// Quy trình: tạo (cho_duyet) → nhà cung cấp xác nhận xuất (da_xac_nhan)
///            → nhân viên kho xác nhận nhập (hoan_thanh) → tồn kho tăng.
/// </summary>
public class PhieuNhapKho
{
    public int MaPhieuNhap { get; set; }
    public int MaCuaHang { get; set; }
    public int MaNhaCungCap { get; set; }
    public int MaNhanVienTao { get; set; }
    public int? MaNhanVienKho { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayNhanDuKien { get; set; }
    public DateTime? NgayXacNhanXuat { get; set; }
    public DateTime? NgayXacNhanNhap { get; set; }
    public decimal? TongTien { get; set; }
    public string TrangThai { get; set; } = TrangThaiPhieuNhap.ChoDuyet;
    public string? GhiChu { get; set; }

    public CuaHang CuaHang { get; set; } = null!;
    public NhaCungCap NhaCungCap { get; set; } = null!;
    public NhanVien NhanVienTao { get; set; } = null!;
    public NhanVien? NhanVienKho { get; set; }
    public ICollection<ChiTietPhieuNhap> ChiTiets { get; set; } = new List<ChiTietPhieuNhap>();
}

/// <summary>chi_tiet_phieu_nhap — sản phẩm trong phiếu nhập.</summary>
public class ChiTietPhieuNhap
{
    public int MaPhieuNhap { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuongYeuCau { get; set; }
    public int? SoLuongXuat { get; set; }
    public int? SoLuongThucNhan { get; set; }
    public decimal DonGiaNhap { get; set; }

    public PhieuNhapKho PhieuNhap { get; set; } = null!;
    public SanPham SanPham { get; set; } = null!;
}
