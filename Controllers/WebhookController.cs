using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organic.Data;
using Organic.Helpers;
using Organic.Models;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>
/// Nhận webhook biến động số dư từ SePay / Casso để tự xác nhận đơn chuyển khoản.
/// Không dùng cookie đăng nhập; xác thực bằng API key / secure token cấu hình trong appsettings.json.
/// </summary>
[AllowAnonymous]
[Route("webhook")]
public class WebhookController : Controller
{
    private static readonly Regex MaDonRegex = new(@"DH[\s._-]*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly IConfiguration _cauHinh;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(AppDbContext db, IConfiguration cauHinh, ILogger<WebhookController> logger)
    {
        _db = db;
        _cauHinh = cauHinh;
        _logger = logger;
    }

    // ---------- SePay ----------
    /// <summary>
    /// SePay gọi khi tài khoản MB Bank có giao dịch mới.
    /// Xác thực API Key: header Authorization: Apikey {SePayApiKey} (chấp nhận thêm Bearer).
    /// </summary>
    [HttpPost("sepay")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> SePay([FromBody] SePayWebhookModel? model)
    {
        var apiKey = _cauHinh["ThanhToan:Webhook:SePayApiKey"]?.Trim();
        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Webhook SePay bị gọi nhưng chưa cấu hình ThanhToan:Webhook:SePayApiKey.");
            return StatusCode(503, new { success = false, message = "Chưa cấu hình SePayApiKey." });
        }

        var header = Request.Headers.Authorization.ToString().Trim();
        var token = header;
        foreach (var prefix in new[] { "Apikey ", "Bearer " })
        {
            if (header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                token = header[prefix.Length..].Trim();
                break;
            }
        }
        if (!TokenHopLe(token, apiKey))
            return Unauthorized(new { success = false, message = "API key không hợp lệ." });

        if (model == null)
            return BadRequest(new { success = false, message = "Dữ liệu webhook không hợp lệ." });

        // Chỉ xử lý tiền vào; các giao dịch khác vẫn trả success để SePay không báo lỗi webhook
        if (!string.Equals(model.transfer_type, "in", StringComparison.OrdinalIgnoreCase))
            return Ok(new { success = true, confirmed = false, message = "Bỏ qua giao dịch không phải tiền vào." });

        var maDon = TachMaDon(model.content)
                    ?? TachMaDon(model.description)
                    ?? TachMaDon(model.code)
                    ?? TachSoDon(model.code);
        if (maDon == null)
        {
            _logger.LogInformation("Webhook SePay: không tìm thấy mã đơn trong nội dung '{NoiDung}'.", model.content);
            return Ok(new { success = true, confirmed = false, message = "Không tìm thấy mã đơn (dạng DH0001) trong nội dung chuyển khoản." });
        }

        var maGiaoDich = "SePay:" + (string.IsNullOrWhiteSpace(model.reference_code) ? model.id.ToString() : model.reference_code!.Trim());
        if (maGiaoDich.Length > 100) maGiaoDich = maGiaoDich[..100];

        var (ok, thongBao) = await ThanhToanWebhookService.XacNhanChuyenKhoan(
            _db, maDon.Value, model.transfer_amount, maGiaoDich, "SePay");

        _logger.LogInformation("Webhook SePay đơn {MaDon}: {ThongBao}", HienThi.MaDonHang(maDon.Value), thongBao);
        return Ok(new { success = true, confirmed = ok, message = thongBao });
    }

    // ---------- Casso ----------
    /// <summary>Casso gọi khi tài khoản MB Bank có giao dịch mới. Header: Secure-Token (hoặc Authorization: Apikey {token}).</summary>
    [HttpPost("casso")]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> Casso([FromBody] CassoWebhookModel? model)
    {
        var secureToken = _cauHinh["ThanhToan:Webhook:CassoSecureToken"]?.Trim();
        if (string.IsNullOrEmpty(secureToken))
        {
            _logger.LogWarning("Webhook Casso bị gọi nhưng chưa cấu hình ThanhToan:Webhook:CassoSecureToken.");
            return StatusCode(503, new { error = 1, message = "Chưa cấu hình CassoSecureToken." });
        }

        var token = Request.Headers["Secure-Token"].ToString().Trim();
        if (string.IsNullOrEmpty(token))
            token = Request.Headers["X-Casso-Token"].ToString().Trim();
        if (string.IsNullOrEmpty(token))
        {
            var auth = Request.Headers.Authorization.ToString().Trim();
            if (auth.StartsWith("Apikey ", StringComparison.OrdinalIgnoreCase))
                token = auth["Apikey ".Length..].Trim();
            else if (auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                token = auth["Bearer ".Length..].Trim();
        }
        if (!TokenHopLe(token, secureToken))
            return Unauthorized(new { error = 1, message = "Secure token không hợp lệ." });

        if (model?.data == null || model.data.Count == 0)
            return Ok(new { error = 0, message = "Không có giao dịch." });

        foreach (var gd in model.data)
        {
            if (gd.amount <= 0) continue;

            var maDon = TachMaDon(gd.description);
            if (maDon == null)
            {
                _logger.LogInformation("Webhook Casso: không tìm thấy mã đơn trong nội dung '{NoiDung}'.", gd.description);
                continue;
            }

            var maGiaoDich = "Casso:" + (string.IsNullOrWhiteSpace(gd.tid) ? gd.id.ToString() : gd.tid!.Trim());
            if (maGiaoDich.Length > 100) maGiaoDich = maGiaoDich[..100];

            var (_, thongBao) = await ThanhToanWebhookService.XacNhanChuyenKhoan(
                _db, maDon.Value, gd.amount, maGiaoDich, "Casso");
            _logger.LogInformation("Webhook Casso đơn {MaDon}: {ThongBao}", HienThi.MaDonHang(maDon.Value), thongBao);
        }

        return Ok(new { error = 0 });
    }

    /// <summary>So sánh token theo thời gian cố định (băm trước để không lộ độ dài token).</summary>
    private static bool TokenHopLe(string? token, string mongDoi)
    {
        if (string.IsNullOrEmpty(token)) return false;
        var a = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        var b = SHA256.HashData(Encoding.UTF8.GetBytes(mongDoi));
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    /// <summary>Tìm mã đơn dạng DH123 (chấp nhận khoảng trắng / dấu chấm / gạch giữa DH và số).</summary>
    private static int? TachMaDon(string? noiDung)
    {
        if (string.IsNullOrWhiteSpace(noiDung)) return null;
        var m = MaDonRegex.Match(noiDung);
        if (!m.Success) return null;
        return int.TryParse(m.Groups[1].Value, out var id) ? id : null;
    }

    /// <summary>Một số cổng chỉ trả về phần số của mã trong trường Code.</summary>
    private static int? TachSoDon(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return null;
        var s = code.Trim();
        return s.All(char.IsDigit) && int.TryParse(s, out var id) ? id : null;
    }
}
