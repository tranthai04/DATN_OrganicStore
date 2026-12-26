using Organic.Helpers;

namespace Organic.Models;

/// <summary>danh_muc_san_pham — danh mục sản phẩm.</summary>
public class DanhMucSanPham
{
    public int ma_danh_muc { get; set; }
    public string ten_danh_muc { get; set; } = string.Empty;
    public string? mo_ta { get; set; }

    public ICollection<SanPham> san_phams { get; set; } = new List<SanPham>();
}

/// <summary>san_pham — sản phẩm dùng chung cho toàn chuỗi. Giá bán là chung, tồn kho tính theo từng cửa hàng (ton_kho).</summary>
public class SanPham
{
    public int ma_san_pham { get; set; }
    public int ma_danh_muc { get; set; }
    public string ten_san_pham { get; set; } = string.Empty;
    public string? mo_ta { get; set; }
    public string? cach_bao_quan { get; set; }
    public string don_vi_tinh { get; set; } = string.Empty;
    public decimal gia_ban { get; set; }
    public int so_luong { get; set; }
    public DateTime? ngay_nhap { get; set; }
    public DateTime? han_su_dung { get; set; }
    public bool? la_huu_co { get; set; }
    public string trang_thai { get; set; } = TrangThaiSanPham.DangBan;
    public DateTime ngay_tao { get; set; } = DateTime.Now;
    public DateTime? ngay_cap_nhat { get; set; }

    public DanhMucSanPham danh_muc { get; set; } = null!;
    public ICollection<HinhAnhSanPham> hinh_anhs { get; set; } = new List<HinhAnhSanPham>();
    public ICollection<TonKho> ton_khos { get; set; } = new List<TonKho>();
    public ICollection<DanhGiaSanPham> danh_gias { get; set; } = new List<DanhGiaSanPham>();

    /// <summary>Đường dẫn hình đầu tiên (hình chính) của sản phẩm.</summary>
    public string hinh_chinh => hinh_anhs.OrderBy(h => h.ma_hinh_anh).Select(h => h.duong_dan_hinh_anh).FirstOrDefault()
                                 ?? "/images/sample-image.jpg";

    /// <summary>Đã quá hạn sử dụng (han_su_dung &lt; hôm nay) — sản phẩm bị khóa bán nhưng vẫn hiện ở kho quản lý.</summary>
    public bool da_het_han => HanSuDung.DaHetHan(han_su_dung);
}

/// <summary>hinh_anh_san_pham — hình ảnh sản phẩm (1 sản phẩm có nhiều hình).</summary>
public class HinhAnhSanPham
{
    public int ma_hinh_anh { get; set; }
    public int ma_san_pham { get; set; }
    public string duong_dan_hinh_anh { get; set; } = string.Empty;

    public SanPham san_pham { get; set; } = null!;
}
