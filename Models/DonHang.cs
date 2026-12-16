using System.ComponentModel.DataAnnotations.Schema;
using Organic.Services;

namespace Organic.Models;

/// <summary>
/// don_hang — đơn hàng. ma_nguoi_dung = NULL khi khách vãng lai mua tại quầy.
/// tong_tien = tổng tiền hàng + phí giao hàng (nếu có).
/// </summary>
public class DonHang
{
    public int ma_don_hang { get; set; }
    public int? ma_nguoi_dung { get; set; }
    public int ma_cua_hang { get; set; }
    public DateTime ngay_dat { get; set; } = DateTime.Now;
    public decimal tong_tien { get; set; }
    public string trang_thai { get; set; } = TrangThaiDonHang.ChoXuLy;
    public string? ghi_chu { get; set; }

    public NguoiDung? nguoi_dung { get; set; }
    public CuaHang cua_hang { get; set; } = null!;
    public ICollection<ChiTietDonHang> chi_tiets { get; set; } = new List<ChiTietDonHang>();
    public DiaChiNguoiNhan? dia_chi { get; set; }
    public ThanhToan? thanh_toan { get; set; }

    /// <summary>Tổng tiền hàng (chưa gồm phí giao hàng, chưa trừ giảm giá). Chỉ đúng khi đã nạp ChiTiets.</summary>
    [NotMapped]
    public decimal tong_tien_hang => chi_tiets.Sum(c => c.thanh_tien);

    /// <summary>Đơn bán trực tiếp tại quầy (không giao hàng, không phí ship).</summary>
    [NotMapped]
    public bool la_ban_tai_quay => (ghi_chu ?? string.Empty).StartsWith("Bán tại quầy");

    /// <summary>
    /// Phí giao hàng theo quy định: 0 khi bán tại quầy hoặc đơn từ 300.000₫, ngược lại 25.000₫.
    /// (TongTien đã trừ giảm giá nên không thể suy ra phí ship bằng phép trừ.)
    /// </summary>
    [NotMapped]
    public decimal phi_giao_hang => la_ban_tai_quay || tong_tien_hang >= GioHangService.MIEN_PHI_TU
        ? 0
        : GioHangService.PHI_GIAO_HANG;

    /// <summary>Số tiền được giảm giá = tiền hàng + phí ship chuẩn − tổng khách phải trả.</summary>
    [NotMapped]
    public decimal giam_gia => Math.Max(0, tong_tien_hang + phi_giao_hang - tong_tien);
}

/// <summary>chi_tiet_don_hang — sản phẩm trong đơn hàng; don_gia là giá tại thời điểm mua.</summary>
public class ChiTietDonHang
{
    public int ma_don_hang { get; set; }
    public int ma_san_pham { get; set; }
    public int so_luong { get; set; }
    public decimal don_gia { get; set; }

    public DonHang don_hang { get; set; } = null!;
    public SanPham san_pham { get; set; } = null!;

    [NotMapped]
    public decimal thanh_tien => so_luong * don_gia;
}

/// <summary>dia_chi_nguoi_nhan — thông tin người nhận của đơn hàng (1 - 1 với don_hang).</summary>
public class DiaChiNguoiNhan
{
    public int ma_don_hang { get; set; }
    public string ten_nguoi_nhan { get; set; } = string.Empty;
    public string so_dien_thoai { get; set; } = string.Empty;
    public string dia_chi { get; set; } = string.Empty;

    public DonHang don_hang { get; set; } = null!;
}

/// <summary>
/// thanh_toan — thanh toán của đơn hàng (1 - 1 với don_hang).
/// ma_nguoi_xac_nhan là nhân viên đã xác nhận nhận tiền (COD); NULL với thanh toán online.
/// </summary>
public class ThanhToan
{
    public int ma_don_hang { get; set; }
    public int? ma_nguoi_xac_nhan { get; set; }
    public string phuong_thuc { get; set; } = PhuongThucThanhToan.Cod;
    public string ma_giao_dich { get; set; } = string.Empty;
    public string trang_thai { get; set; } = TrangThaiThanhToan.ChoXacNhan;
    public DateTime ngay_thanh_toan { get; set; } = DateTime.Now;
    public DateTime? ngay_xac_nhan { get; set; }
    public string? ghi_chu { get; set; }

    public DonHang don_hang { get; set; } = null!;
    public NguoiDung? nguoi_xac_nhan { get; set; }
}
