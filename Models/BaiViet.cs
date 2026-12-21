namespace Organic.Models;

/// <summary>
/// bai_viet — tin/bài viết do nhân viên bán hàng đăng, hiển thị ở trang Blog của khách.
/// </summary>
public class BaiViet
{
    public int ma_bai_viet { get; set; }
    public int ma_nguoi_dung { get; set; }
    public string tieu_de { get; set; } = string.Empty;
    public string? chuyen_muc { get; set; }
    public string? hinh_anh { get; set; }
    public string? mo_ta { get; set; }
    public string noi_dung { get; set; } = string.Empty;
    public string trang_thai { get; set; } = TrangThaiBaiViet.HienThi;
    public DateTime ngay_tao { get; set; } = DateTime.Now;
    public DateTime? ngay_cap_nhat { get; set; }

    public NguoiDung nguoi_dung { get; set; } = null!;

    /// <summary>Danh sách ảnh của bài viết — cột hinh_anh lưu mỗi dòng một đường dẫn.</summary>
    public string[] danh_sach_hinh_anh =>
        (hinh_anh ?? string.Empty)
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    /// <summary>Ảnh đại diện (ảnh đầu tiên); dùng ảnh mặc định nếu bài viết chưa có ảnh.</summary>
    public string hinh_dai_dien => danh_sach_hinh_anh.FirstOrDefault() ?? "/images/post-thumbnail-1.jpg";
}

/// <summary>Trạng thái hiển thị của bài viết.</summary>
public static class TrangThaiBaiViet
{
    public const string HienThi = "hien_thi";
    public const string An = "an";
}
