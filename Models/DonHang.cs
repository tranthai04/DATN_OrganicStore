using System.ComponentModel.DataAnnotations.Schema;
using Organic.Services;

namespace Organic.Models;

/// <summary>
/// don_hang — đơn hàng. ma_nguoi_dung = NULL khi khách vãng lai mua tại quầy.
/// tong_tien = tổng tiền hàng + phí giao hàng (nếu có).
/// </summary>
public class DonHang
{
    public int MaDonHang { get; set; }
    public int? MaNguoiDung { get; set; }
    public int MaCuaHang { get; set; }
    public DateTime NgayDat { get; set; } = DateTime.Now;
    public decimal TongTien { get; set; }
    public string TrangThai { get; set; } = TrangThaiDonHang.ChoXuLy;
    public string? GhiChu { get; set; }

    public NguoiDung? NguoiDung { get; set; }
    public CuaHang CuaHang { get; set; } = null!;
    public ICollection<ChiTietDonHang> ChiTiets { get; set; } = new List<ChiTietDonHang>();
    public DiaChiNguoiNhan? DiaChi { get; set; }
    public ThanhToan? ThanhToan { get; set; }

    /// <summary>Tổng tiền hàng (chưa gồm phí giao hàng, chưa trừ giảm giá). Chỉ đúng khi đã nạp ChiTiets.</summary>
    [NotMapped]
    public decimal TongTienHang => ChiTiets.Sum(c => c.ThanhTien);

    /// <summary>Đơn bán trực tiếp tại quầy (không giao hàng, không phí ship).</summary>
    [NotMapped]
    public bool LaBanTaiQuay => (GhiChu ?? string.Empty).StartsWith("Bán tại quầy");

    /// <summary>
    /// Phí giao hàng theo quy định: 0 khi bán tại quầy hoặc đơn từ 300.000₫, ngược lại 25.000₫.
    /// (TongTien đã trừ giảm giá nên không thể suy ra phí ship bằng phép trừ.)
    /// </summary>
    [NotMapped]
    public decimal PhiGiaoHang => LaBanTaiQuay || TongTienHang >= GioHangService.MIEN_PHI_TU
        ? 0
        : GioHangService.PHI_GIAO_HANG;

    /// <summary>Số tiền được giảm giá = tiền hàng + phí ship chuẩn − tổng khách phải trả.</summary>
    [NotMapped]
    public decimal GiamGia => Math.Max(0, TongTienHang + PhiGiaoHang - TongTien);
}

/// <summary>chi_tiet_don_hang — sản phẩm trong đơn hàng; don_gia là giá tại thời điểm mua.</summary>
public class ChiTietDonHang
{
    public int MaDonHang { get; set; }
    public int MaSanPham { get; set; }
    public int SoLuong { get; set; }
    public decimal DonGia { get; set; }

    public DonHang DonHang { get; set; } = null!;
    public SanPham SanPham { get; set; } = null!;

    [NotMapped]
    public decimal ThanhTien => SoLuong * DonGia;
}

/// <summary>dia_chi_nguoi_nhan — thông tin người nhận của đơn hàng (1 - 1 với don_hang).</summary>
public class DiaChiNguoiNhan
{
    public int MaDonHang { get; set; }
    public string TenNguoiNhan { get; set; } = string.Empty;
    public string SoDienThoai { get; set; } = string.Empty;
    public string DiaChi { get; set; } = string.Empty;

    public DonHang DonHang { get; set; } = null!;
}

/// <summary>
/// thanh_toan — thanh toán của đơn hàng (1 - 1 với don_hang).
/// ma_nguoi_xac_nhan là nhân viên đã xác nhận nhận tiền (COD); NULL với thanh toán online.
/// </summary>
public class ThanhToan
{
    public int MaDonHang { get; set; }
    public int? MaNguoiXacNhan { get; set; }
    public string PhuongThuc { get; set; } = PhuongThucThanhToan.Cod;
    public string MaGiaoDich { get; set; } = string.Empty;
    public string TrangThai { get; set; } = TrangThaiThanhToan.ChoXacNhan;
    public DateTime NgayThanhToan { get; set; } = DateTime.Now;
    public DateTime? NgayXacNhan { get; set; }
    public string? GhiChu { get; set; }

    public DonHang DonHang { get; set; } = null!;
    public NguoiDung? NguoiXacNhan { get; set; }
}
