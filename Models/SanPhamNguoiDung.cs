namespace Organic.Models;

/// <summary>Các loại tương tác người dùng – sản phẩm lưu trong bảng san_pham_nguoi_dung.</summary>
public static class TuongTac
{
    public const string YeuThich = "yeu_thich";
    public const string GioHang = "gio_hang";
}

/// <summary>
/// san_pham_nguoi_dung — bảng liên kết người dùng ↔ sản phẩm cho CẢ yêu thích và giỏ hàng.
/// loai_tuong_tac = 'yeu_thich' → so_luong NULL; loai_tuong_tac = 'gio_hang' → so_luong &gt; 0.
/// </summary>
public class SanPhamNguoiDung
{
    public int ma_nguoi_dung { get; set; }
    public int ma_san_pham { get; set; }
    public string loai_tuong_tac { get; set; } = TuongTac.YeuThich;
    public int? so_luong { get; set; }
    public DateTime ngay_tao { get; set; } = DateTime.Now;

    public NguoiDung nguoi_dung { get; set; } = null!;
    public SanPham san_pham { get; set; } = null!;
}
