namespace Organic.Models;

/// <summary>nguoi_dung — tài khoản của MỌI tác nhân: khách hàng, nhân viên, nhà cung cấp, admin.</summary>
public class NguoiDung
{
    public int ma_nguoi_dung { get; set; }
    public string ho_ten { get; set; } = string.Empty;
    public string email { get; set; } = string.Empty;
    public string mat_khau { get; set; } = string.Empty;
    public string? so_dien_thoai { get; set; }
    public string? dia_chi { get; set; }
    public DateTime? ngay_sinh { get; set; }
    public string? anh_dai_dien { get; set; }
    public string vai_tro { get; set; } = VaiTroNguoiDung.KhachHang;
    public string trang_thai { get; set; } = TrangThaiTaiKhoan.HoatDong;
    public DateTime ngay_tao { get; set; } = DateTime.Now;
    public DateTime? ngay_cap_nhat { get; set; }

    public NhanVien? nhan_vien { get; set; }
    public NhaCungCap? nha_cung_cap { get; set; }
}

/// <summary>nhan_vien — nhân viên của cửa hàng (1 - 1 với nguoi_dung).</summary>
public class NhanVien
{
    public int ma_nhan_vien { get; set; }
    public int ma_cua_hang { get; set; }
    public string? chuc_vu { get; set; }
    public string? cccd { get; set; }
    public DateTime? ngay_vao_lam { get; set; }
    public string? trang_thai { get; set; } = TrangThaiNhanVien.DangLam;

    public NguoiDung nguoi_dung { get; set; } = null!;
    public CuaHang cua_hang { get; set; } = null!;
}

/// <summary>nha_cung_cap — nhà cung cấp (1 - 1 với nguoi_dung).</summary>
public class NhaCungCap
{
    public int ma_nha_cung_cap { get; set; }
    public string ten_nha_cung_cap { get; set; } = string.Empty;
    public string? xuat_xu { get; set; }
    public string loai_nha_cung_cap { get; set; } = Organic.Models.LoaiNhaCungCap.NongTrai;
    public string trang_thai { get; set; } = TrangThaiNhaCungCap.DangHopTac;

    public NguoiDung nguoi_dung { get; set; } = null!;
    public ICollection<TonKhoNhaCungCap> ton_khos { get; set; } = new List<TonKhoNhaCungCap>();
}
