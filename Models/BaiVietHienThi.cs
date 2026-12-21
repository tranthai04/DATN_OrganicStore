namespace Organic.Models;

/// <summary>Bài viết blog đã chuẩn hoá để hiển thị ở trang Blog và trang chi tiết bài viết.</summary>
public sealed class BaiVietHienThi
{
    public int ma_bai_viet { get; init; }
    public string tieu_de { get; init; } = string.Empty;
    public string ngay_dang { get; init; } = string.Empty;
    public string chuyen_muc { get; init; } = "Tin tức";
    public List<string> hinh_anh { get; init; } = new();
    public string mo_ta { get; init; } = string.Empty;
    public List<string> noi_dung { get; init; } = new();
    public string tac_gia { get; init; } = "Ban biên tập Organic";

    public string hinh_dai_dien => hinh_anh.FirstOrDefault() ?? "/images/post-thumbnail-1.jpg";
}
