using Organic.Helpers;

namespace Organic.Services;

/// <summary>
/// Mã giảm giá khai báo ngay trong mã nguồn (không thêm bảng để giữ nguyên ERD 17 bảng).
/// Số tiền giảm được trừ vào don_hang.tong_tien; mã + số tiền được ghi vào ghi chú đơn hàng.
/// </summary>
public static class MaGiamGiaService
{
    public sealed record KhuyenMai(
        string ma,
        string mo_ta,
        decimal don_toi_thieu,
        int phan_tram,
        decimal giam_toi_da,
        bool mien_phi_ship);

    private static readonly List<KhuyenMai> DanhSach = new()
    {
        new("WELCOME10", "Giảm 10% tiền hàng, tối đa 50.000₫", 100000m, 10, 50000m, false),
        new("FREESHIP", "Miễn phí giao hàng, tối đa 30.000₫", 100000m, 0, 0m, true),
        new("ORGANIC20", "Giảm 20.000₫", 200000m, 0, 20000m, false)
    };

    /// <summary>Kiểm tra mã và tính số tiền giảm cho giỏ hàng hiện tại.</summary>
    public static (bool Ok, string ThongBao, decimal Giam) ApDung(string? ma, TongTienGioHang tong)
    {
        var maChuan = (ma ?? string.Empty).Trim().ToUpperInvariant();
        if (maChuan.Length == 0)
            return (false, "Bạn chưa nhập mã giảm giá.", 0);

        var km = DanhSach.FirstOrDefault(x => x.ma == maChuan);
        if (km == null)
            return (false, $"Mã '{maChuan}' không tồn tại hoặc đã hết hiệu lực.", 0);

        if (tong.tong_tien_hang < km.don_toi_thieu)
            return (false, $"Mã {km.ma} chỉ áp dụng cho đơn từ {HienThi.Tien(km.don_toi_thieu)}.", 0);

        decimal giam = km.mien_phi_ship
            ? Math.Min(tong.phi_giao_hang, 30000m)
            : tong.tong_tien_hang * km.phan_tram / 100m;

        if (!km.mien_phi_ship && km.giam_toi_da > 0 && giam > km.giam_toi_da)
            giam = km.giam_toi_da;

        // Làm tròn về nghìn đồng cho dễ đọc
        giam = Math.Round(giam / 1000m, MidpointRounding.AwayFromZero) * 1000m;

        if (giam <= 0)
            return (false, $"Mã {km.ma} không giảm thêm cho đơn này (đơn đã được miễn phí giao hàng).", 0);

        return (true, $"Đã áp dụng mã {km.ma}: giảm {HienThi.Tien(giam)}.", giam);
    }

    /// <summary>Chuỗi mô tả để ghi vào ghi chú đơn hàng, ví dụ "WELCOME10 (-23.000 ₫)".</summary>
    public static string GhiChu(string ma, decimal soTienGiam)
        => $"{ma.Trim().ToUpperInvariant()} (-{HienThi.Tien(soTienGiam)})";
}
