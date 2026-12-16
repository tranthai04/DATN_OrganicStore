namespace Organic.Models;

/// <summary>cua_hang — một cửa hàng (chi nhánh) trong chuỗi.</summary>
public class CuaHang
{
    public int ma_cua_hang { get; set; }
    public string ten_cua_hang { get; set; } = string.Empty;
    public string dia_chi { get; set; } = string.Empty;
    public string? so_dien_thoai { get; set; }
    public string trang_thai { get; set; } = TrangThaiCuaHang.HoatDong;

    public ICollection<NhanVien> nhan_viens { get; set; } = new List<NhanVien>();
    public ICollection<DonHang> don_hangs { get; set; } = new List<DonHang>();
    public ICollection<TonKho> ton_khos { get; set; } = new List<TonKho>();
    public ICollection<PhieuNhapKho> phieu_nhaps { get; set; } = new List<PhieuNhapKho>();
}

/// <summary>ton_kho — số lượng tồn của một sản phẩm TẠI MỘT cửa hàng.</summary>
public class TonKho
{
    public int ma_cua_hang { get; set; }
    public int ma_san_pham { get; set; }
    public int so_luong_ton { get; set; }
    public DateTime ngay_cap_nhat { get; set; } = DateTime.Now;

    public CuaHang cua_hang { get; set; } = null!;
    public SanPham san_pham { get; set; } = null!;
}

/// <summary>
/// phieu_nhap_kho — phiếu nhập hàng của cửa hàng từ nhà cung cấp.
/// Quy trình: tạo (cho_duyet) → nhà cung cấp xác nhận xuất (da_xac_nhan)
///            → nhân viên kho xác nhận nhập (hoan_thanh) → tồn kho tăng.
/// </summary>
public class PhieuNhapKho
{
    public int ma_phieu_nhap { get; set; }
    public int ma_cua_hang { get; set; }
    public int ma_nha_cung_cap { get; set; }
    public int ma_nhan_vien_tao { get; set; }
    public int? ma_nhan_vien_kho { get; set; }
    public DateTime ngay_tao { get; set; } = DateTime.Now;
    public DateTime? ngay_nhan_du_kien { get; set; }
    public DateTime? ngay_xac_nhan_xuat { get; set; }
    public DateTime? ngay_xac_nhan_nhap { get; set; }
    public decimal? tong_tien { get; set; }
    public string trang_thai { get; set; } = TrangThaiPhieuNhap.ChoDuyet;
    public string? ghi_chu { get; set; }

    public CuaHang cua_hang { get; set; } = null!;
    public NhaCungCap nha_cung_cap { get; set; } = null!;
    public NhanVien nhan_vien_tao { get; set; } = null!;
    public NhanVien? nhan_vien_kho { get; set; }
    public ICollection<ChiTietPhieuNhap> chi_tiets { get; set; } = new List<ChiTietPhieuNhap>();
}

/// <summary>chi_tiet_phieu_nhap — sản phẩm trong phiếu nhập.</summary>
public class ChiTietPhieuNhap
{
    public int ma_phieu_nhap { get; set; }
    public int ma_san_pham { get; set; }
    public int so_luong_yeu_cau { get; set; }
    public int? so_luong_xuat { get; set; }
    public int? so_luong_thuc_nhan { get; set; }
    public decimal don_gia_nhap { get; set; }

    public PhieuNhapKho phieu_nhap { get; set; } = null!;
    public SanPham san_pham { get; set; } = null!;
}
