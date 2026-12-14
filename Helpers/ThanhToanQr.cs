using System.Globalization;

namespace Organic.Helpers;

/// <summary>Tạo đường dẫn ảnh QR VietQR cho thanh toán chuyển khoản ngân hàng (kèm số tiền + nội dung).</summary>
public static class ThanhToanQr
{
    public static string NganHang(string maBin, string soTaiKhoan, string chuTaiKhoan, decimal soTien, string noiDung)
    {
        var tien = ((long)Math.Round(soTien)).ToString(CultureInfo.InvariantCulture);
        return "https://img.vietqr.io/image/"
             + Uri.EscapeDataString(maBin) + "-" + Uri.EscapeDataString(soTaiKhoan) + "-compact2.png"
             + "?amount=" + tien
             + "&addInfo=" + Uri.EscapeDataString(noiDung)
             + "&accountName=" + Uri.EscapeDataString(chuTaiKhoan);
    }
}
