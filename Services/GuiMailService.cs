using System.Net;
using System.Net.Mail;
using System.Text;

namespace Organic.Services;

/// <summary>Gửi mã xác minh qua Gmail SMTP (cấu hình trong mục Email của appsettings.Development.json).</summary>
public class GuiMailService
{
    private readonly IConfiguration _cauHinh;

    public GuiMailService(IConfiguration cauHinh)
    {
        _cauHinh = cauHinh;
    }

    public async Task GuiMaXacMinhAsync(string emailNhan, string hoTen, string maXacMinh, string mucDich, int soPhutHetHan)
    {
        var gmail = (_cauHinh["Email:Gmail"] ?? "").Trim();
        var matKhauUngDung = (_cauHinh["Email:MatKhauUngDung"] ?? "").Trim();
        if (gmail.Length == 0 || matKhauUngDung.Length == 0)
        {
            throw new InvalidOperationException(
                "Chưa cấu hình Email:Gmail hoặc Email:MatKhauUngDung trong appsettings.Development.json để gửi mã xác minh.");
        }

        if (!MailAddress.TryCreate(gmail, out var diaChiGui))
            throw new InvalidOperationException("Email:Gmail trong appsettings.Development.json không đúng định dạng.");

        var tenHienThi = (_cauHinh["Email:TenHienThi"] ?? "").Trim();
        if (tenHienThi.Length == 0) tenHienThi = "Organic - Thực phẩm sạch";

        // Tùy chọn dành cho lúc thử nghiệm: chuyển mọi mã về một Gmail duy nhất
        // (để trống khi dùng thật để mã gửi đúng email của từng tài khoản).
        var nhanThuNghiem = (_cauHinh["Email:NhanThuThuNghiem"] ?? "").Trim();
        var diaChiNhan = nhanThuNghiem.Length > 0 ? nhanThuNghiem : emailNhan.Trim();
        if (!MailAddress.TryCreate(diaChiNhan, out var diaChiNhanHopLe))
            throw new InvalidOperationException("Email:NhanThuThuNghiem trong appsettings.Development.json không đúng định dạng.");

        using var thu = new MailMessage
        {
            From = new MailAddress(diaChiGui!.Address, tenHienThi, Encoding.UTF8),
            Subject = $"[Organic] Mã xác minh {mucDich}: {maXacMinh}",
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true,
            Body = TaoNoiDungHtml(hoTen, maXacMinh, mucDich, soPhutHetHan, emailNhan, diaChiNhanHopLe!.Address)
        };
        thu.To.Add(diaChiNhanHopLe);

        using var smtp = new SmtpClient("smtp.gmail.com", 587)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(gmail, matKhauUngDung),
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 20000
        };
        await smtp.SendMailAsync(thu);
    }

    private static string TaoNoiDungHtml(string hoTen, string maXacMinh, string mucDich, int soPhutHetHan,
        string emailNhan, string diaChiNhan)
    {
        var ten = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(hoTen) ? "bạn" : hoTen.Trim());
        var hanhDong = WebUtility.HtmlEncode(mucDich);
        var ma = WebUtility.HtmlEncode(maXacMinh);
        var ghiChuThuNghiem = string.Equals(emailNhan.Trim(), diaChiNhan.Trim(), StringComparison.OrdinalIgnoreCase)
            ? ""
            : $"<p style=\"margin:0 0 12px;color:#8a5a00;\">Email thử nghiệm: mã này dùng cho tài khoản <strong>{WebUtility.HtmlEncode(emailNhan.Trim())}</strong>.</p>";
        return $$"""
<!DOCTYPE html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <title>Mã xác minh Organic</title>
</head>
<body style="margin:0;padding:24px;background:#f4f7f2;font-family:Arial,Helvetica,sans-serif;color:#243024;">
  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;overflow:hidden;border:1px solid #dfe8dc;">
    <tr>
      <td style="background:#2f6b3b;color:#ffffff;padding:18px 24px;font-size:20px;font-weight:bold;">Organic - Thực phẩm sạch</td>
    </tr>
    <tr>
      <td style="padding:24px;line-height:1.6;font-size:15px;">
        <p style="margin:0 0 12px;">Xin chào {{ten}},</p>
        <p style="margin:0 0 16px;">Bạn vừa yêu cầu mã xác minh để <strong>{{hanhDong}}</strong> tại website Organic. Vui lòng nhập mã sau vào trang xác minh:</p>
        {{ghiChuThuNghiem}}
        <div style="margin:18px 0;padding:16px;text-align:center;background:#f4f7f2;border:1px dashed #2f6b3b;border-radius:10px;font-size:34px;font-weight:bold;letter-spacing:8px;color:#1f4d29;">{{ma}}</div>
        <p style="margin:0 0 12px;">Mã có hiệu lực trong <strong>{{soPhutHetHan}} phút</strong>. Không chia sẻ mã này với bất kỳ ai.</p>
        <p style="margin:0;">Nếu bạn không thực hiện yêu cầu này, hãy bỏ qua email và kiểm tra bảo mật tài khoản của mình.</p>
      </td>
    </tr>
    <tr>
      <td style="padding:14px 24px;background:#f4f7f2;color:#6b7a6e;font-size:12px;">Email tự động từ hệ thống Organic, vui lòng không trả lời trực tiếp email này.</td>
    </tr>
  </table>
</body>
</html>
""";
    }
}
