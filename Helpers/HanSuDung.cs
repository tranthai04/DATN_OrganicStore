namespace Organic.Helpers;

/// <summary>
/// Quy tắc xử lý hạn sử dụng sản phẩm dùng chung toàn hệ thống:
/// sản phẩm hết hạn khi han_su_dung nhỏ hơn ngày hôm nay (không có hạn = không hết hạn).
/// </summary>
public static class HanSuDung
{
    /// <summary>Sản phẩm đã quá hạn sử dụng (han_su_dung &lt; hôm nay).</summary>
    public static bool DaHetHan(DateTime? hanSuDung)
        => hanSuDung.HasValue && hanSuDung.Value.Date < DateTime.Today;

    /// <summary>Sản phẩm còn hạn sử dụng (hoặc không đặt hạn).</summary>
    public static bool ConHan(DateTime? hanSuDung) => !DaHetHan(hanSuDung);

    /// <summary>Nhãn cảnh báo hạn sử dụng: “Hết hạn” (đỏ) hoặc “Còn N ngày” (vàng) khi còn ≤ 3 ngày.</summary>
    public static string Nhan(DateTime? hanSuDung)
    {
        if (!hanSuDung.HasValue) return "";
        var conLai = (hanSuDung.Value.Date - DateTime.Today).Days;
        if (conLai < 0) return "<span class=\"badge bg-danger\">Hết hạn</span>";
        if (conLai <= 3) return $"<span class=\"badge bg-warning text-dark\">Còn {conLai} ngày</span>";
        return "";
    }
}
