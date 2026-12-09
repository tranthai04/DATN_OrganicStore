namespace Organic.Models;

/// <summary>
/// danh_gia_san_pham — đánh giá sản phẩm của khách hàng + phản hồi của cửa hàng.
/// phan_hoi / ma_nguoi_phan_hoi / ngay_phan_hoi do cửa hàng trưởng hoặc admin điền.
/// phan_hoi_khach / ngay_phan_hoi_khach là phản hồi lại của chính khách đã viết đánh giá.
/// </summary>
public class DanhGiaSanPham
{
    public int MaDanhGia { get; set; }
    public int MaNguoiDung { get; set; }
    public int MaSanPham { get; set; }
    public int SoSao { get; set; }
    public string NoiDung { get; set; } = string.Empty;
    public DateTime NgayDanhGia { get; set; } = DateTime.Now;
    public string? PhanHoi { get; set; }
    public int? MaNguoiPhanHoi { get; set; }
    public DateTime? NgayPhanHoi { get; set; }
    public string? PhanHoiKhach { get; set; }
    public DateTime? NgayPhanHoiKhach { get; set; }
    public string TrangThai { get; set; } = TrangThaiDanhGia.HienThi;

    public NguoiDung NguoiDung { get; set; } = null!;
    public SanPham SanPham { get; set; } = null!;
    public NguoiDung? NguoiPhanHoi { get; set; }
}
