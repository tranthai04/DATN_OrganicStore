namespace Organic.Models;

/// <summary>
/// bai_viet — tin/bài viết do nhân viên bán hàng đăng, hiển thị ở trang Blog của khách.
/// </summary>
public class BaiViet
{
    public int MaBaiViet { get; set; }
    public int MaNguoiDung { get; set; }
    public string TieuDe { get; set; } = string.Empty;
    public string? ChuyenMuc { get; set; }
    public string? HinhAnh { get; set; }
    public string? MoTa { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public string TrangThai { get; set; } = TrangThaiBaiViet.HienThi;
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }

    public NguoiDung NguoiDung { get; set; } = null!;
}

/// <summary>Trạng thái hiển thị của bài viết.</summary>
public static class TrangThaiBaiViet
{
    public const string HienThi = "hien_thi";
    public const string An = "an";
}
