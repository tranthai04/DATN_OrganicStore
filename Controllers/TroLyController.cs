using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Organic.Data;
using Organic.Services;

namespace Organic.Controllers;

/// <summary>
/// Trợ lý ảo dạng chat nổi ở góc màn hình. Chỉ dành cho tài khoản đã đăng nhập
/// (khách vãng lai không thấy và không gọi được). Câu trả lời thay đổi theo vai trò,
/// chạy offline bằng dữ liệu nội bộ và dùng AI bên ngoài nếu phiên đang bật.
/// </summary>
[Authorize]
public class TroLyController : BaseController
{
    private const int ToiDaKyTuCauHoi = 500;
    private const int ToiDaLuotLichSu = 8;

    private readonly TroLyAiService _troLy;
    private readonly IConfiguration _cauHinh;

    public TroLyController(AppDbContext db, TroLyAiService troLy, IConfiguration cauHinh) : base(db)
    {
        _troLy = troLy;
        _cauHinh = cauHinh;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Hoi(string? tinNhan, string? lichSu)
    {
        var cauHoi = (tinNhan ?? string.Empty).Trim();
        if (cauHoi.Length > ToiDaKyTuCauHoi) cauHoi = cauHoi[..ToiDaKyTuCauHoi];

        var maCuaHang = User.MaCuaHang() ?? GioHang.CuaHangDangChon();
        var dungAi = TroLyPhien.AiKhaDung(_cauHinh) && TroLyPhien.DangBat(HttpContext.Session);

        var ketQua = await _troLy.HoiAsync(
            cauHoi,
            User.MaNguoiDung(),
            User.HoTen(),
            User.VaiTro(),
            maCuaHang,
            dungAi,
            DocLichSu(lichSu));

        return Json(new
        {
            traLoi = ketQua.TraLoi,
            goiY = ketQua.GoiY,
            sanPhams = ketQua.SanPhams,
            nguon = ketQua.DungAiNgoai ? "ai" : "noi-bo",
            aiLoi = ketQua.AiLoi
        });
    }

    /// <summary>Bật/tắt AI cho riêng phiên đang đăng nhập (lưu trong Session).</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult DoiAi()
    {
        if (!TroLyPhien.AiKhaDung(_cauHinh))
            return Json(new { bat = false, khaDung = false });

        var bat = TroLyPhien.Dao(HttpContext.Session);
        return Json(new { bat, khaDung = true });
    }

    /// <summary>Đọc lịch sử hội thoại do trình duyệt gửi lên; dữ liệu không hợp lệ thì bỏ qua.</summary>
    private static List<LuotTroLy> DocLichSu(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return new();

        try
        {
            var ds = JsonSerializer.Deserialize<List<LuotTroLy>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            return ds?.Where(x => !string.IsNullOrWhiteSpace(x.Content))
                .TakeLast(ToiDaLuotLichSu)
                .ToList() ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }
}
