using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Organic.Controllers;

/// <summary>
/// Nhận ảnh do người dùng chọn từ máy (Admin / nhân viên / nhà cung cấp),
/// lưu vào wwwroot/images/uploads và trả về đường dẫn để chèn vào sản phẩm.
/// </summary>
[Authorize]
public class TaiAnhController : Controller
{
    private const long KichThuocToiDa = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] DuoiChoPhep = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

    private readonly IWebHostEnvironment _moiTruong;

    public TaiAnhController(IWebHostEnvironment moiTruong) => _moiTruong = moiTruong;

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TaiLen(IFormFile? tep)
    {
        if (tep == null || tep.Length == 0)
            return Json(new { ok = false, loi = "Chưa chọn tệp ảnh." });

        if (tep.Length > KichThuocToiDa)
            return Json(new { ok = false, loi = "Ảnh quá lớn, vui lòng chọn ảnh dưới 5 MB." });

        var duoi = Path.GetExtension(tep.FileName).ToLowerInvariant();
        if (!DuoiChoPhep.Contains(duoi))
            return Json(new { ok = false, loi = "Chỉ nhận ảnh JPG, PNG, WEBP hoặc GIF." });

        // Kiểm tra nội dung thật sự là ảnh (không tin vào phần mở rộng tệp)
        if (!LaAnhThatSu(tep, duoi))
            return Json(new { ok = false, loi = "Tệp đã chọn không phải là ảnh hợp lệ." });

        var goc = string.IsNullOrEmpty(_moiTruong.WebRootPath)
            ? Path.Combine(_moiTruong.ContentRootPath, "wwwroot")
            : _moiTruong.WebRootPath;
        var thuMuc = Path.Combine(goc, "images", "uploads");
        Directory.CreateDirectory(thuMuc);

        var tenTep = "sp-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-"
                     + Guid.NewGuid().ToString("N")[..6] + duoi;

        await using (var luu = System.IO.File.Create(Path.Combine(thuMuc, tenTep)))
        {
            await tep.CopyToAsync(luu);
        }

        return Json(new { ok = true, url = "/images/uploads/" + tenTep });
    }

    /// <summary>Đọc vài byte đầu tệp để chắc chắn đúng định dạng ảnh.</summary>
    private static bool LaAnhThatSu(IFormFile tep, string duoi)
    {
        Span<byte> dau = stackalloc byte[12];
        using var s = tep.OpenReadStream();
        var doc = s.Read(dau);
        if (doc < 12) return false;

        return duoi switch
        {
            ".jpg" or ".jpeg" => dau[0] == 0xFF && dau[1] == 0xD8 && dau[2] == 0xFF,
            ".png" => dau[0] == 0x89 && dau[1] == 0x50 && dau[2] == 0x4E && dau[3] == 0x47,
            ".gif" => dau[0] == 0x47 && dau[1] == 0x49 && dau[2] == 0x46 && dau[3] == 0x38,
            ".webp" => dau[0] == 0x52 && dau[1] == 0x49 && dau[2] == 0x46 && dau[3] == 0x46
                       && dau[8] == 0x57 && dau[9] == 0x45 && dau[10] == 0x42 && dau[11] == 0x50,
            _ => false
        };
    }
}
