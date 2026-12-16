namespace Organic.Models;

/// <summary>
/// ton_kho_nha_cung_cap — số lượng mặt hàng hiện có của từng nhà cung cấp.
/// Nhà cung cấp tự khai báo và cập nhật số lượng cho các sản phẩm thuộc nhóm hàng của mình.
/// </summary>
public class TonKhoNhaCungCap
{
    public int ma_nha_cung_cap { get; set; }
    public int ma_san_pham { get; set; }
    public int so_luong { get; set; }
    public DateTime? ngay_cap_nhat { get; set; }

    public NhaCungCap nha_cung_cap { get; set; } = null!;
    public SanPham san_pham { get; set; } = null!;
}
