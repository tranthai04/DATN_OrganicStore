namespace Organic.Models;

/// <summary>
/// ton_kho_nha_cung_cap — số lượng mặt hàng hiện có của từng nhà cung cấp.
/// Nhà cung cấp tự khai báo và cập nhật số lượng cho các sản phẩm thuộc nhóm hàng của mình.
/// </summary>
public class TonKhoNhaCungCap
{
    public int MaNhaCungCap { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    public DateTime? NgayCapNhat { get; set; }

    public NhaCungCap NhaCungCap { get; set; } = null!;
    public SanPham SanPham { get; set; } = null!;
}
