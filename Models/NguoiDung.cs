namespace Organic.Models;

/// <summary>nguoi_dung — tài khoản của MỌI tác nhân: khách hàng, nhân viên, nhà cung cấp, admin.</summary>
public class NguoiDung
{
    public int MaNguoiDung { get; set; }
    public string HoTen { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MatKhau { get; set; } = string.Empty;
    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? AnhDaiDien { get; set; }
    public string VaiTro { get; set; } = VaiTroNguoiDung.KhachHang;
    public string TrangThai { get; set; } = TrangThaiTaiKhoan.HoatDong;
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }

    public NhanVien? NhanVien { get; set; }
    public NhaCungCap? NhaCungCap { get; set; }
}

/// <summary>nhan_vien — nhân viên của cửa hàng (1 - 1 với nguoi_dung).</summary>
public class NhanVien
{
    public int MaNhanVien { get; set; }
    public int MaCuaHang { get; set; }
    public string? ChucVu { get; set; }
    public string? Cccd { get; set; }
    public DateTime? NgayVaoLam { get; set; }
    public string? TrangThai { get; set; } = TrangThaiNhanVien.DangLam;

    public NguoiDung NguoiDung { get; set; } = null!;
    public CuaHang CuaHang { get; set; } = null!;
}

/// <summary>nha_cung_cap — nhà cung cấp (1 - 1 với nguoi_dung).</summary>
public class NhaCungCap
{
    public int MaNhaCungCap { get; set; }
    public string TenNhaCungCap { get; set; } = string.Empty;
    public string? XuatXu { get; set; }
    public string LoaiNhaCungCap { get; set; } = Organic.Models.LoaiNhaCungCap.NongTrai;
    public string TrangThai { get; set; } = TrangThaiNhaCungCap.DangHopTac;

    public NguoiDung NguoiDung { get; set; } = null!;
    public ICollection<TonKhoNhaCungCap> TonKhos { get; set; } = new List<TonKhoNhaCungCap>();
}
