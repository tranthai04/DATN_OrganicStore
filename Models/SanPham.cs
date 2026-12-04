namespace Organic.Models;

/// <summary>danh_muc_san_pham — danh mục sản phẩm.</summary>
public class DanhMucSanPham
{
    public int MaDanhMuc { get; set; }
    public string TenDanhMuc { get; set; } = string.Empty;
    public string? MoTa { get; set; }

    public ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
}

/// <summary>san_pham — sản phẩm dùng chung cho toàn chuỗi. Giá bán là chung, tồn kho tính theo từng cửa hàng (ton_kho).</summary>
public class SanPham
{
    public int MaSanPham { get; set; }
    public int MaDanhMuc { get; set; }
    public string TenSanPham { get; set; } = string.Empty;
    public string? MoTa { get; set; }
    public string? CachBaoQuan { get; set; }
    public string DonViTinh { get; set; } = string.Empty;
    public decimal GiaBan { get; set; }
    public int SoLuong { get; set; }
    public DateTime? NgayNhap { get; set; }
    public DateTime? HanSuDung { get; set; }
    public decimal? NangLuongKcal { get; set; }
    public decimal? ProteinG { get; set; }
    public decimal? ChatBeoG { get; set; }
    public decimal? CarbohydrateG { get; set; }
    public decimal? ChatXoG { get; set; }
    public bool? LaHuuCo { get; set; }
    public string TrangThai { get; set; } = TrangThaiSanPham.DangBan;
    public DateTime NgayTao { get; set; } = DateTime.Now;
    public DateTime? NgayCapNhat { get; set; }

    public DanhMucSanPham DanhMuc { get; set; } = null!;
    public ICollection<HinhAnhSanPham> HinhAnhs { get; set; } = new List<HinhAnhSanPham>();
    public ICollection<TonKho> TonKhos { get; set; } = new List<TonKho>();
    public ICollection<DanhGiaSanPham> DanhGias { get; set; } = new List<DanhGiaSanPham>();

    /// <summary>Đường dẫn hình đầu tiên (hình chính) của sản phẩm.</summary>
    public string HinhChinh => HinhAnhs.OrderBy(h => h.MaHinhAnh).Select(h => h.DuongDanHinhAnh).FirstOrDefault()
                                 ?? "/images/sample-image.jpg";
}

/// <summary>hinh_anh_san_pham — hình ảnh sản phẩm (1 sản phẩm có nhiều hình).</summary>
public class HinhAnhSanPham
{
    public int MaHinhAnh { get; set; }
    public int MaSanPham { get; set; }
    public string DuongDanHinhAnh { get; set; } = string.Empty;

    public SanPham SanPham { get; set; } = null!;
}
