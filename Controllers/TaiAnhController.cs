using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organic.Helpers;
using Organic.Models;

namespace Organic.Controllers;

/// <summary>
/// Nhận ảnh do người dùng chọn từ máy (Admin / nhân viên bán hàng, cửa hàng trưởng / nhà cung cấp),
/// lưu vào wwwroot/images/uploads và trả về đường dẫn để chèn vào sản phẩm / bài viết.
/// </summary>
[Authorize(Roles = VaiTroNguoiDung.Admin + "," + VaiTroNguoiDung.CuaHangTruong + ","
    + VaiTroNguoiDung.NhanVienBanHang + "," + VaiTroNguoiDung.NhaCungCap)]
public class TaiAnhController : Controller
{
    private const long KichThuocToiDa = 5 * 1024 * 1024; // 5 MB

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
        if (!AnhDinhDang.DuoiChoPhep.Contains(duoi))
            return Json(new { ok = false, loi = "Chỉ nhận ảnh JPG, PNG, WEBP hoặc GIF." });

        // Kiểm tra nội dung thật sự là ảnh (không tin vào phần mở rộng tệp)
        if (!AnhDinhDang.LaAnhThatSu(tep, duoi))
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
}
