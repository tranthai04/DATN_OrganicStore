using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organic.Data;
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
        if (!string.Equals(token, apiKey, StringComparison.Ordinal))
            return Unauthorized(new { success = false, message = "API key không hợp lệ." });

        if (model == null)
            return BadRequest(new { success = false, message = "Dữ liệu webhook không hợp lệ." });

        // Chỉ xử lý tiền vào; các giao dịch khác vẫn trả success để SePay không báo lỗi webhook
        if (!string.Equals(model.TransferType, "in", StringComparison.OrdinalIgnoreCase))
            return Ok(new { success = true, confirmed = false, message = "Bỏ qua giao dịch không phải tiền vào." });

        var maDon = TachMaDon(model.Content)
                    ?? TachMaDon(model.Description)
                    ?? TachMaDon(model.Code)
                    ?? TachSoDon(model.Code);
        if (maDon == null)
        {
            _logger.LogInformation("Webhook SePay: không tìm thấy mã đơn trong nội dung '{NoiDung}'.", model.Content);
            return Ok(new { success = true, confirmed = false, message = "Không tìm thấy mã đơn DH{maDon} trong nội dung chuyển khoản." });
        }

        var maGiaoDich = "SePay:" + (string.IsNullOrWhiteSpace(model.ReferenceCode) ? model.Id.ToString() : model.ReferenceCode!.Trim());
        if (maGiaoDich.Length > 100) maGiaoDich = maGiaoDich[..100];

        var (ok, thongBao) = await ThanhToanWebhookService.XacNhanChuyenKhoan(
            _db, maDon.Value, model.TransferAmount, maGiaoDich, "SePay");

        _logger.LogInformation("Webhook SePay đơn #{MaDon}: {ThongBao}", maDon, thongBao);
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
        if (!string.Equals(token, secureToken, StringComparison.Ordinal))
            return Unauthorized(new { error = 1, message = "Secure token không hợp lệ." });

        if (model?.Data == null || model.Data.Count == 0)
            return Ok(new { error = 0, message = "Không có giao dịch." });

        foreach (var gd in model.Data)
        {
            if (gd.Amount <= 0) continue;

            var maDon = TachMaDon(gd.Description);
            if (maDon == null)
            {
                _logger.LogInformation("Webhook Casso: không tìm thấy mã đơn trong nội dung '{NoiDung}'.", gd.Description);
                continue;
            }

            var maGiaoDich = "Casso:" + (string.IsNullOrWhiteSpace(gd.Tid) ? gd.Id.ToString() : gd.Tid!.Trim());
            if (maGiaoDich.Length > 100) maGiaoDich = maGiaoDich[..100];

            var (_, thongBao) = await ThanhToanWebhookService.XacNhanChuyenKhoan(
                _db, maDon.Value, gd.Amount, maGiaoDich, "Casso");
            _logger.LogInformation("Webhook Casso đơn #{MaDon}: {ThongBao}", maDon, thongBao);
        }

        return Ok(new { error = 0 });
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
