namespace Organic.Models;

/// <summary>
/// danh_gia_san_pham — đánh giá sản phẩm của khách hàng + phản hồi của cửa hàng.
/// phan_hoi / ma_nguoi_phan_hoi / ngay_phan_hoi do cửa hàng trưởng hoặc admin điền.
/// phan_hoi_khach / ngay_phan_hoi_khach là phản hồi lại của chính khách đã viết đánh giá.
/// </summary>
public class DanhGiaSanPham
{
    public int ma_danh_gia { get; set; }
    public int ma_nguoi_dung { get; set; }
    public int ma_san_pham { get; set; }
    public int so_sao { get; set; }
    public string noi_dung { get; set; } = string.Empty;
    public DateTime ngay_danh_gia { get; set; } = DateTime.Now;
    public string? phan_hoi { get; set; }
    public int? ma_nguoi_phan_hoi { get; set; }
    public DateTime? ngay_phan_hoi { get; set; }
    public string? phan_hoi_khach { get; set; }
    public DateTime? ngay_phan_hoi_khach { get; set; }
    public string trang_thai { get; set; } = TrangThaiDanhGia.HienThi;

    public NguoiDung nguoi_dung { get; set; } = null!;
    public SanPham san_pham { get; set; } = null!;
    public NguoiDung? nguoi_phan_hoi { get; set; }
}
