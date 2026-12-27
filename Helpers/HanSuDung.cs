using Organic.Models;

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

    /// <summary>
    /// Kiểm tra ngày nhập / hạn sử dụng khi lưu sản phẩm (dùng chung cho Admin và nhà cung cấp):
    /// không được chọn ngày mới trong quá khứ, hạn sử dụng không được trước ngày nhập.
    /// Khi sửa sản phẩm, giữ nguyên ngày cũ đã lưu (dù đã qua) vẫn hợp lệ.
    /// Trả về null nếu hợp lệ, ngược lại là thông báo lỗi.
    /// </summary>
    public static string? KiemTraNgay(DateTime? ngayNhap, DateTime? hanSuDung,
        DateTime? ngayNhapCu = null, DateTime? hanSuDungCu = null)
    {
        var giuNgayNhapCu = ngayNhap.HasValue && ngayNhapCu.HasValue
                            && ngayNhap.Value.Date == ngayNhapCu.Value.Date;
        if (ngayNhap.HasValue && ngayNhap.Value.Date < DateTime.Today && !giuNgayNhapCu)
            return "Ngày nhập không được chọn ngày trong quá khứ.";

        var giuHanSuDungCu = hanSuDung.HasValue && hanSuDungCu.HasValue
                             && hanSuDung.Value.Date == hanSuDungCu.Value.Date;
        if (hanSuDung.HasValue && hanSuDung.Value.Date < DateTime.Today && !giuHanSuDungCu)
            return "Hạn sử dụng không được chọn ngày trong quá khứ.";

        if (hanSuDung.HasValue && ngayNhap.HasValue && hanSuDung.Value.Date < ngayNhap.Value.Date)
            return "Hạn sử dụng phải sau ngày nhập hàng.";
        return null;
    }

    /// <summary>
    /// Kiểm tra hạn sử dụng + trạng thái bán khi lưu sản phẩm:
    /// không cho xóa hạn sử dụng của sản phẩm đã hết hạn để “hồi sinh” sản phẩm,
    /// và không cho bật đang bán khi sản phẩm vẫn còn hết hạn.
    /// </summary>
    public static string? KiemTraLuuSanPham(DateTime? hanSuDungMoi, DateTime? hanSuDungCu, string trangThaiMoi)
    {
        if (DaHetHan(hanSuDungCu) && !hanSuDungMoi.HasValue)
            return "Sản phẩm đã hết hạn sử dụng nên không được xóa hạn sử dụng. Vui lòng nhập hạn sử dụng mới trong tương lai.";
        if (trangThaiMoi == TrangThaiSanPham.DangBan && DaHetHan(hanSuDungMoi))
            return "Sản phẩm đã hết hạn sử dụng nên không thể ở trạng thái Đang bán. Vui lòng nhập hạn sử dụng mới hoặc chọn Ngừng bán.";
        return null;
    }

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
