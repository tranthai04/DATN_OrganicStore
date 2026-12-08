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
    public int MaNguoiDung { get; set; }
    public int MaSanPham { get; set; }
    public string LoaiTuongTac { get; set; } = TuongTac.YeuThich;
    public int? SoLuong { get; set; }
    public DateTime NgayTao { get; set; } = DateTime.Now;

    public NguoiDung NguoiDung { get; set; } = null!;
    public SanPham SanPham { get; set; } = null!;
}
